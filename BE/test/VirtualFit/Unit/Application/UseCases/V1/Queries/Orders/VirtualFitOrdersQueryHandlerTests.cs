namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Queries.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.VirtualFit.Orders;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class VirtualFitOrdersQueryHandlerTests
{
    [Fact]
    public Task GetDashboardQueryPreservesStoreResult()
    {
        var request = new GetDashboardQuery();
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitDashboardView>(
            token => target => target.GetDashboardAsync(token),
            (target, token) => new GetDashboardQueryHandler(target).Handle(request, token),
            new VfitDashboardView(1.25m, 2.25m, 4, 5, 6, 7));
    }

    [Fact]
    public Task GetOrderQueryPreservesStoreResult()
    {
        var request = new GetOrderQuery(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitOrderView>(
            token => target => target.GetOrderAsync(request.Id, token),
            (target, token) => new GetOrderQueryHandler(target).Handle(request, token),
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
    public Task GetOrdersQueryPreservesStoreResult()
    {
        var request = new GetOrdersQuery(new VfitOrderFilter("sample", "Pending", "payment status sample", 5, 20));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPage<VfitOrderView>>(
            token => target => target.GetOrdersAsync(request.Filter, token),
            (target, token) => new GetOrdersQueryHandler(target).Handle(request, token),
            new VfitPage<VfitOrderView>([], 3, 4, 20));
    }

    [Fact]
    public Task TrackOrderQueryPreservesStoreResult()
    {
        var request = new TrackOrderQuery("order code sample", "0912345678");
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitOrderView>(
            token => target => target.TrackOrderAsync(request.OrderCode, request.Phone, token),
            (target, token) => new TrackOrderQueryHandler(target).Handle(request, token),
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
    public Task ValidateCartQueryPreservesStoreResult()
    {
        var request = new ValidateCartQuery([new VfitOrderLineInput(Guid.NewGuid(), 3)]);
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, IReadOnlyList<VfitCartSkuView>>(
            token => target => target.ValidateCartAsync(request.Items, token),
            (target, token) => new ValidateCartQueryHandler(target).Handle(request, token),
            []);
    }
}
