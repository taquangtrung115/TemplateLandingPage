namespace OnePortal.Persistence.Repositories.Restaurant;

using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Domain.Entities.Restaurant;

public sealed partial class RestaurantStore(ApplicationDbContext database, IRequestActor actor) : IRestaurantStore
{
    #region Write transaction
    private Task<Result<T>> WriteAsync<T>(Func<Task<Result<T>>> change, CancellationToken ct) =>
        database.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            database.ChangeTracker.Clear();
            await using var transaction = await database.Database.BeginTransactionAsync(ct);
            // This is the same lock used while enabling, disabling, or removing the application.
            var lockKey = $"{database.CurrentTenantId}:restaurant";
            await database.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))", ct);
            if (!await database.TenantApplications.AsNoTracking().AnyAsync(row => row.AppKey == "restaurant" &&
                row.IsEnabled && row.ProvisioningStatus == "Ready", ct))
                return Missing<T>();

            var result = await change();
            if (result.IsSuccess)
            {
                await database.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            return result;
        });
    #endregion

    #region Shared validation
    private const int PageSize = 25;
    private const int MaxLines = 100;
    private const decimal MaxQuantity = 1_000_000_000M;
    private static readonly TimeSpan LocalOffset = TimeSpan.FromHours(7);

    private static Result<T> Invalid<T>(string message) => Result.Failure<T>(new Error("Restaurant.Invalid", message));
    private static Result<T> Conflict<T>(string message) => Result.Failure<T>(new Error("Restaurant.Conflict", message));
    private static Result<T> Missing<T>() => Result.Failure<T>(new Error("Restaurant.NotFound", "Không tìm thấy dữ liệu."));
    private static bool Required(string? value, int max) => !string.IsNullOrWhiteSpace(value) && value.Length <= max;
    private static bool Fits(string? value, int max) => value is null || value.Length <= max;
    private static bool IsQuantity(decimal quantity) => quantity >= 0 && quantity <= MaxQuantity && decimal.Round(quantity, 3) == quantity;
    private static bool TryEnum<T>(string? value, out T result) where T : struct, Enum =>
        Enum.TryParse(value, true, out result) && string.Equals(value, result.ToString(), StringComparison.OrdinalIgnoreCase);
    private static DateTime LocalMidnightUtc(DateOnly date) => new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), LocalOffset).UtcDateTime;
    private static DateOnly LocalToday() => DateOnly.FromDateTime(DateTime.UtcNow.Add(LocalOffset));
    #endregion
}
