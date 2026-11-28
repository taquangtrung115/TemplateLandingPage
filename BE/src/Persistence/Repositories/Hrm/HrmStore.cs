namespace OnePortal.Persistence.Repositories.Hrm;

using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Domain.Entities.Hrm;
using OnePortal.Domain.Entities.Tenancy;

public sealed partial class HrmStore(ApplicationDbContext database, IRequestActor actor, TimeProvider clock) : IHrmStore
{
    #region Scope and transaction
    private enum Access { Admin, Employee, Public }
    private const int Rows = 50;
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private DateOnly Today => DateOnly.FromDateTime(Now + VietnamOffset);

    private bool CanAccess(Access access) => database.CurrentTenantId != Guid.Empty && database.CurrentAppKey == TenantDefaults.HrmKey
        && (access == Access.Public || actor.UserId.HasValue && (access == Access.Employee ? actor.Role is "User" or "Admin" : actor.Role == "Admin"));

    private IQueryable<HrmEmployee> SelfEmployees() => database.HrmEmployees.AsNoTracking()
        .Where(row => actor.UserId.HasValue && row.UserId == actor.UserId && !row.IsDemo && row.Status != "Terminated");

    private Task<Guid?> SelfEmployeeIdAsync(CancellationToken ct) =>
        SelfEmployees().Select(row => (Guid?)row.Id).SingleOrDefaultAsync(ct);

    private async Task<Result<T>> WriteAsync<T>(Func<Task<Result<T>>> change, CancellationToken ct, Access access = Access.Admin)
    {
        if (!CanAccess(access)) return Denied<T>();
        try
        {
            return await database.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                database.ChangeTracker.Clear();
                await using var tx = await database.Database.BeginTransactionAsync(ct);
                // Provisioning, deactivation and all HR writes share the tenant/application lock.
                var key = $"{database.CurrentTenantId}:{TenantDefaults.HrmKey}";
                await database.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);
                if (!await database.TenantApplications.AsNoTracking().AnyAsync(row => row.AppKey == TenantDefaults.HrmKey &&
                    row.IsEnabled && row.ProvisioningStatus == "Ready", ct))
                    return Missing<T>("Workspace chưa bật HRM.");

                var result = await change();
                if (result.IsFailure) return result;
                await database.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return result;
            });
        }
        catch (DbUpdateConcurrencyException) { return Stale<T>(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { return Conflict<T>("Dữ liệu đã tồn tại. Vui lòng kiểm tra và tải lại."); }

    }
    #endregion

    #region Common validation and results
    private static string Clean(string? value) => value?.Trim() ?? "";
    private static bool Fits(string? value, int max) => value is null || value.Length <= max;
    private static bool Required(string? value, int max) => !string.IsNullOrWhiteSpace(value) && Fits(value, max);
    private static bool Email(string? value) => Required(value, 254) && MailAddress.TryCreate(Clean(value), out var email)
        && string.Equals(email.Address, Clean(value), StringComparison.OrdinalIgnoreCase);
    private static bool ValidDate(DateOnly date) => date.Year is >= 1900 and <= 2100;
    private static bool Money(decimal value) => value is >= 0 and <= 1_000_000_000_000m && decimal.Round(value, 2) == value;
    private static int Offset(int? page, int size = Rows) => (Math.Clamp(page ?? 1, 1, 10_000) - 1) * size;
    private static bool Coordinates(double latitude, double longitude) => double.IsFinite(latitude) && double.IsFinite(longitude)
        && latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;
    private static Result<T> Invalid<T>(string message) => Result.Failure<T>(new Error("Hrm.Invalid", message));
    private static Result<T> Conflict<T>(string message) => Result.Failure<T>(new Error("Hrm.Conflict", message));
    private static Result<T> Stale<T>() => Conflict<T>("Dữ liệu đã thay đổi. Vui lòng tải lại.");
    private static Result<T> Missing<T>(string message = "Không tìm thấy dữ liệu HRM.") => Result.Failure<T>(new Error("Hrm.NotFound", message));
    private static Result<T> Denied<T>() => Result.Failure<T>(new Error("Hrm.Forbidden", "Bạn chưa có quyền thực hiện thao tác này."));
    #endregion
}
