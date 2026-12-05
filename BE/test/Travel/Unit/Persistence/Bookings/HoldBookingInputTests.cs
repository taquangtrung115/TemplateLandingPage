namespace OnePortal.Tests.Travel.Unit.Persistence.Bookings;

using Microsoft.EntityFrameworkCore;
using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Contract.Services.V1.Travel.Bookings;
using OnePortal.Persistence;
using OnePortal.Persistence.Repositories.Travel;
using Xunit;

public sealed class HoldBookingInputTests
{
    [Theory]
    [InlineData(false, 2, "guest@example.test")]
    [InlineData(true, 0, "guest@example.test")]
    [InlineData(true, 51, "guest@example.test")]
    [InlineData(true, 2, "Guest <guest@example.test>")]
    public async Task InvalidHoldIsRejectedBeforeReservingSeats(bool acceptedPolicy, int guests, string email)
    {
        var scope = TenantContext.For(Guid.NewGuid(), "travel");
        await using var database = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().Options, scope);
        var gateway = new Mock<ITravelPaymentGateway>(MockBehavior.Strict);
        var store = new TravelStore(database, scope, gateway.Object, TimeProvider.System);
        var input = new HoldBookingInput(Guid.NewGuid(), null, guests, 300_000, "Test guest", email,
            "0912345678", new string('a', 64), acceptedPolicy);

        var result = await store.HoldAsync(input, default);

        Assert.Equal("Travel.Invalid", result.Error.Code);
        gateway.VerifyNoOtherCalls();
    }
}
