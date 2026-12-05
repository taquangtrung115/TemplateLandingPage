namespace OnePortal.Tests.Restaurant.Unit.Persistence.Reservations;

using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;
using OnePortal.Persistence;
using OnePortal.Persistence.Repositories.Restaurant;
using Xunit;

public sealed class ReservationInputTests
{
    [Theory]
    [InlineData(1081, 2, "0912345678")]
    [InlineData(1080, 0, "0912345678")]
    [InlineData(1080, 101, "0912345678")]
    [InlineData(1080, 2, "12345678")]
    public async Task InvalidGuestCountSlotOrPhoneDoesNotReachTheDatabase(int startMinute, int guests, string phone)
    {
        await using var database = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().Options);
        var store = new RestaurantStore(database, new RequestActor(), TimeProvider.System);
        var input = new CreateReservationInput(Guid.NewGuid(), new string('a', 64), "Test guest", phone,
            Note: null, new DateOnly(2027, 1, 25), startMinute, guests);

        var result = await store.CreateReservationAsync(input, default);

        Assert.Equal("Restaurant.Invalid", result.Error.Code);
    }
}
