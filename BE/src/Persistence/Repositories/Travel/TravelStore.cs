namespace OnePortal.Persistence.Repositories.Travel;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Domain.Entities.Travel;

public sealed partial class TravelStore(ApplicationDbContext database, ITenantContext scope, ITravelPaymentGateway gateway, TimeProvider time, IRequestActor? actor = null) : ITravelStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const int HoldMinutes = 15;
    private const int PageSize = 30;
    private DateTime Now => time.GetUtcNow().UtcDateTime;

    private static Result<object> Ok(object value) => Result.Success(value);
    private static Result<object> Fail(string code, string message) => Result.Failure<object>(new Error("Travel." + code, message));
    private static Result<object> Invalid(string message = "Dữ liệu chưa hợp lệ.") => Fail("Invalid", message);
    private static Result<object> Missing() => Fail("NotFound", "Không tìm thấy dữ liệu.");
    private static Result<object> Conflict(string message) => Fail("Conflict", message);
    private static bool Fits(string? value, int max) => value is null || value.Length <= max;
    private static bool Required(string? value, int max) => !string.IsNullOrWhiteSpace(value) && Fits(value, max);
    private static bool IsToken(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
    private static bool IsEmail(string? value) => Required(value, 254) && System.Net.Mail.MailAddress.TryCreate(value, out var address) && address.Address == value;
    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    private static string AccessHash(string token) => Hash(token.ToLowerInvariant());
    private static string Code(string prefix) => prefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
    private static string BookingStatus(TravelBooking booking, DateTime now) =>
        booking.Status == TravelStates.Held && booking.ExpiresAtUtc <= now ? TravelStates.Expired : booking.Status;

    private IQueryable<TravelBooking> ActiveBookings(DateTime now) =>
        database.TravelBookings.Where(row => row.Status == TravelStates.Confirmed || (row.Status == TravelStates.Held && row.ExpiresAtUtc > now));

    private Task<Result<object>> WriteAsync(Func<Task<Result<object>>> change, CancellationToken ct) =>
        database.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            database.ChangeTracker.Clear();
            await using var transaction = await database.Database.BeginTransactionAsync(ct);
            // Share the platform provisioning lock so bookings cannot race an uninstall.
            var key = $"{database.CurrentTenantId}:travel";
            await database.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);
            if (!await database.TenantApplications.AsNoTracking().AnyAsync(row => row.AppKey == "travel" && row.IsEnabled && row.ProvisioningStatus == "Ready", ct))
                return Missing();
            var result = await change();
            if (result.IsSuccess)
            {
                await database.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            return result;
        });

    private static bool ValidSlug(string? value) => Required(value, 100) && Regex.IsMatch(value!, "^[a-z0-9]+(?:-[a-z0-9]+)*$");
    private static string SearchPattern(string value) => "%" + value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
    private static bool ValidAccess(string? code, string? token) => Required(code, 32) && IsToken(token);
}
