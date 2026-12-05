namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Commands.Orders.Validators;

using OnePortal.Application.UseCases.V1.Commands.VirtualFit.Orders.Validators;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;
using Xunit;

public sealed class CreateOrderCommandValidatorTests
{
    private readonly CreateOrderCommandValidator _validator = new();

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void CheckoutEnforcesCartSizeLimits(int count, bool isValid)
    {
        var lines = Enumerable.Range(0, count).Select(_ => new VfitOrderLineInput(Guid.NewGuid(), 1)).ToArray();
        var result = _validator.Validate(new CreateOrderCommand(NewOrder() with { Items = lines }));

        Assert.Equal(isValid, result.IsValid);
        if (!isValid)
            Assert.Contains(result.Errors, failure => failure.PropertyName == "Input.Items");
    }

    [Fact]
    public void CheckoutRequiresAnIdempotencyKeyAndRecipient()
    {
        var result = _validator.Validate(new CreateOrderCommand(NewOrder() with
        {
            CheckoutRequestId = Guid.Empty,
            CustomerName = " "
        }));

        Assert.Collection(result.Errors,
            failure => Assert.Equal("Input.CheckoutRequestId", failure.PropertyName),
            failure => Assert.Equal("Input.CustomerName", failure.PropertyName));
    }

    private static VfitOrderInput NewOrder() => new(Guid.NewGuid(), "Test recipient", "0910000111",
        null, null, "StorePickup", null, "Cash", null, [new(Guid.NewGuid(), 1)]);
}
