namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Commands.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.VirtualFit.Orders;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class VirtualFitOrdersCommandHandlerTests
{
    [Fact]
    public Task CreateOrderCommandPreservesStoreResult()
    {
        var request = new CreateOrderCommand(
            Input: new VfitOrderInput(
                CheckoutRequestId: Guid.NewGuid(),
                CustomerName: "customer name sample",
                CustomerPhone: "customer phone sample",
                CustomerEmail: "customer email sample",
                ShippingAddress: "shipping address sample",
                DeliveryMethod: "delivery method sample",
                ShippingCarrier: "shipping carrier sample",
                PaymentMethod: "payment method sample",
                Notes: "notes sample",
                Items: [new VfitOrderLineInput(Guid.NewGuid(), 3)],
                ExpectedGrandTotal: 11.25m));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitOrderView>(
            token => target => target.CreateOrderAsync(request.Input, token),
            (target, token) => new CreateOrderCommandHandler(target).Handle(request, token),
            new VfitOrderView(
                Id: Guid.NewGuid(),
                OrderCode: "order code sample",
                CustomerName: "customer name sample",
                CustomerPhone: "customer phone sample",
                CustomerEmail: "customer email sample",
                ShippingAddress: "shipping address sample",
                DeliveryMethod: "delivery method sample",
                ShippingCarrier: "shipping carrier sample",
                TrackingNumber: "tracking number sample",
                ShippingFee: 10.25m,
                PaymentMethod: "payment method sample",
                PaymentStatus: "payment status sample",
                OrderStatus: "order status sample",
                SubTotal: 14.25m,
                DiscountTotal: 15.25m,
                GrandTotal: 16.25m,
                Notes: "notes sample",
                AdminNote: "admin note sample",
                CreatedAtUtc: new DateTime(2027, 1, 23, 8, 0, 0, DateTimeKind.Utc),
                PaidAtUtc: new DateTime(2027, 1, 24, 8, 0, 0, DateTimeKind.Utc),
                DeliveredAtUtc: new DateTime(2027, 1, 25, 8, 0, 0, DateTimeKind.Utc),
                Revision: 23,
                BillNumber: "bill number sample",
                TransferMemo: "transfer memo sample",
                CanConfirmPayment: true,
                IsDemo: true,
                Items: [],
                ShipmentLogs: []));
    }

    [Fact]
    public Task SetOrderStatusCommandPreservesStoreResult()
    {
        var request = new SetOrderStatusCommand(
            Id: Guid.NewGuid(),
            Input: new VfitOrderStatusInput(
                Status: "Pending",
                ShippingCarrier: "shipping carrier sample",
                TrackingNumber: "tracking number sample",
                Note: "note sample",
                ExpectedRevision: 6));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitOrderView>(
            token => target => target.SetOrderStatusAsync(request.Id, request.Input, token),
            (target, token) => new SetOrderStatusCommandHandler(target).Handle(request, token),
            new VfitOrderView(
                Id: Guid.NewGuid(),
                OrderCode: "order code sample",
                CustomerName: "customer name sample",
                CustomerPhone: "customer phone sample",
                CustomerEmail: "customer email sample",
                ShippingAddress: "shipping address sample",
                DeliveryMethod: "delivery method sample",
                ShippingCarrier: "shipping carrier sample",
                TrackingNumber: "tracking number sample",
                ShippingFee: 10.25m,
                PaymentMethod: "payment method sample",
                PaymentStatus: "payment status sample",
                OrderStatus: "order status sample",
                SubTotal: 14.25m,
                DiscountTotal: 15.25m,
                GrandTotal: 16.25m,
                Notes: "notes sample",
                AdminNote: "admin note sample",
                CreatedAtUtc: new DateTime(2027, 1, 23, 8, 0, 0, DateTimeKind.Utc),
                PaidAtUtc: new DateTime(2027, 1, 24, 8, 0, 0, DateTimeKind.Utc),
                DeliveredAtUtc: new DateTime(2027, 1, 25, 8, 0, 0, DateTimeKind.Utc),
                Revision: 23,
                BillNumber: "bill number sample",
                TransferMemo: "transfer memo sample",
                CanConfirmPayment: true,
                IsDemo: true,
                Items: [],
                ShipmentLogs: []));
    }
}
