namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Queries.Bills;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.VirtualFit.Bills;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Contract.Services.V1.VirtualFit.Bills;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class VirtualFitBillsQueryHandlerTests
{
    [Fact]
    public Task GetBillQueryPreservesStoreResult()
    {
        var request = new GetBillQuery(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitBillView>(
            token => target => target.GetBillAsync(request.Id, token),
            (target, token) => new GetBillQueryHandler(target).Handle(request, token),
            new VfitBillView(
                Id: Guid.NewGuid(),
                BillNumber: "bill number sample",
                OrderId: Guid.NewGuid(),
                OrderCode: "order code sample",
                CustomerName: "customer name sample",
                CustomerPhone: "customer phone sample",
                ShippingAddress: "shipping address sample",
                BillingStatus: "billing status sample",
                PaymentMethod: "payment method sample",
                PaymentStatus: "payment status sample",
                SubTotal: 11.25m,
                ShippingFee: 12.25m,
                DiscountAmount: 13.25m,
                VatRate: 14.25m,
                VatAmount: 15.25m,
                GrandTotal: 16.25m,
                PaidAmount: 17.25m,
                IssuedAtUtc: new DateTime(2027, 1, 22, 8, 0, 0, DateTimeKind.Utc),
                VoidReason: "void reason sample",
                Revision: 21,
                Details: [],
                Payments: []));
    }

    [Fact]
    public Task GetBillsQueryPreservesStoreResult()
    {
        var request = new GetBillsQuery(new VfitQueueFilter("sample", "Pending", 4, 20));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPage<VfitBillView>>(
            token => target => target.GetBillsAsync(request.Filter, token),
            (target, token) => new GetBillsQueryHandler(target).Handle(request, token),
            new VfitPage<VfitBillView>([], 3, 4, 20));
    }

    [Fact]
    public Task TrackBillQueryPreservesStoreResult()
    {
        var request = new TrackBillQuery("bill number sample", "order code sample", "0912345678");
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitBillView>(
            token => target => target.TrackBillAsync(request.BillNumber, request.OrderCode, request.Phone, token),
            (target, token) => new TrackBillQueryHandler(target).Handle(request, token),
            new VfitBillView(
                Id: Guid.NewGuid(),
                BillNumber: "bill number sample",
                OrderId: Guid.NewGuid(),
                OrderCode: "order code sample",
                CustomerName: "customer name sample",
                CustomerPhone: "customer phone sample",
                ShippingAddress: "shipping address sample",
                BillingStatus: "billing status sample",
                PaymentMethod: "payment method sample",
                PaymentStatus: "payment status sample",
                SubTotal: 11.25m,
                ShippingFee: 12.25m,
                DiscountAmount: 13.25m,
                VatRate: 14.25m,
                VatAmount: 15.25m,
                GrandTotal: 16.25m,
                PaidAmount: 17.25m,
                IssuedAtUtc: new DateTime(2027, 1, 22, 8, 0, 0, DateTimeKind.Utc),
                VoidReason: "void reason sample",
                Revision: 21,
                Details: [],
                Payments: []));
    }
}
