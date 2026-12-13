namespace OnePortal.Persistence.Repositories.VirtualFit;

using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Domain.Abstractions;

public sealed partial class VirtualFitStore(ApplicationDbContext database, IRequestActor actor, ITenantContext scope, Microsoft.Extensions.Configuration.IConfiguration? configuration = null) : IVirtualFitStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const int MaxStock = 1_000_000;
    private const int MaxLines = 50;
    private static readonly string[] Sizes = ["XS", "S", "M", "L", "XL", "XXL", "FreeSize", "36", "37", "38", "39", "40", "41", "42", "43", "44", "45"];
    private static readonly TimeZoneInfo StoreTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

    #region Scope and writes
    private int HoldMinutes => int.TryParse(configuration?["VirtualFit:HoldMinutes"], out var minutes)
        && minutes is >= 1 and <= 10080 ? minutes : 60;
    private bool IsAdmin => actor.Role == "Admin";

    private Task<Result<T>> WriteAsync<T>(Func<Task<Result<T>>> change, CancellationToken cancellationToken, bool requireAdmin = true)
    {
        if (scope.TenantId is not { } tenantId || scope.AppKey != "virtualfit" || (requireAdmin && !IsAdmin))
            return Task.FromResult(Forbidden<T>());
        return database.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            database.ChangeTracker.Clear();
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            // Match provisioning and uninstall so stock changes cannot race with a tenant purge.
            var lockKey = tenantId.ToString() + ":virtualfit";
            await database.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))", cancellationToken);
            if (!await database.TenantApplications.AsNoTracking().AnyAsync(row => row.IsEnabled && row.ProvisioningStatus == "Ready", cancellationToken))
                return Missing<T>("Workspace chưa bật VirtualFit.");
            var result = await change();
            if (result.IsFailure) return result;
            try
            {
                await database.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException) { return Conflict<T>(); }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            { return Conflict<T>("Mã hoặc tổ hợp đã tồn tại."); }
            return result;
        });
    }

    private T Own<T>(T entity) where T : ITenantEntity
    {
        entity.AssignTenant(database.CurrentTenantId);
        return entity;
    }
    #endregion

    #region Validation and queries
    private static Result<T> Invalid<T>(string message) => Result.Failure<T>(new Error("VirtualFit.Invalid", message));
    private static Result<T> Missing<T>(string message = "Không tìm thấy dữ liệu.") => Result.Failure<T>(new Error("VirtualFit.NotFound", message));
    private static Result<T> Conflict<T>(string message = "Dữ liệu đã thay đổi. Vui lòng tải lại.") => Result.Failure<T>(new Error("VirtualFit.Conflict", message));
    private static Result<T> Forbidden<T>() => Result.Failure<T>(new Error("VirtualFit.Forbidden", "Cần quyền quản trị VirtualFit."));
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool Required(string? value, int max) => Clean(value) is { } clean && clean.Length <= max;
    private static bool Fits(string? value, int max) => value is null || value.Length <= max;
    private static bool Matches(string? value, string pattern) => value is not null && Regex.IsMatch(value, pattern, RegexOptions.CultureInvariant);
    private static bool Price(decimal value) => value is >= 0 and <= 1_000_000_000 && decimal.Truncate(value) == value;
    private static bool Cost(decimal value) => value is >= 0 and <= 1_000_000_000 && decimal.Round(value, 2) == value;
    private static string? Phone(string? value)
    {
        if (!Required(value, 28) || !Matches(value, @"^\+?[0-9 .()-]+$")) return null;
        var digits = new string(value!.Where(char.IsAsciiDigit).ToArray());
        if (digits.StartsWith("84", StringComparison.Ordinal) && digits.Length == 11) digits = "0" + digits[2..];
        return digits.Length is >= 9 and <= 15 ? digits : null;
    }

    private static string Pattern(string text) => "%" + text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
    private static string Code(string prefix, DateTime utc) => $"{prefix}-{TimeZoneInfo.ConvertTimeFromUtc(utc, StoreTimeZone):yyyyMMdd}-{Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(4))}";
    private static string Serialize<T>(T data) => JsonSerializer.Serialize(data, Json);
    private static T[] Read<T>(string data) => JsonSerializer.Deserialize<T[]>(data, Json) ?? [];

    private static async Task<(T[] Rows, int Total, int Page, int Size)> PageAsync<T>(
        IQueryable<T> ordered, int page, int size, CancellationToken cancellationToken)
    {
        page = Math.Clamp(page, 1, 100_000);
        size = Math.Clamp(size, 1, 100);
        var total = await ordered.CountAsync(cancellationToken);
        var rows = await ordered.Skip((page - 1) * size).Take(size).ToArrayAsync(cancellationToken);
        return (rows, total, page, size);
    }

    private static VfitPage<T> Page<T, TRow>((TRow[] Rows, int Total, int Page, int Size) page, Func<TRow, T> map) =>
        new(page.Rows.Select(map).ToArray(), page.Total, page.Page, page.Size);
    #endregion
}
