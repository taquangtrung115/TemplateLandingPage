namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Commands.Bills;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.VirtualFit.Bills;
using OnePortal.Contract.Services.V1.VirtualFit.Bills;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class VirtualFitBillsCommandHandlerTests
{
    [Fact]
    public Task IssueBillCommandPreservesStoreResult()
    {
        var request = new IssueBillCommand(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitBillView>(
            token => target => target.IssueBillAsync(request.OrderId, token),
            (target, token) => new IssueBillCommandHandler(target).Handle(request, token),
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
    public Task VoidBillCommandPreservesStoreResult()
    {
        var request = new VoidBillCommand(Guid.NewGuid(), new VfitVoidBillInput("reason sample", 3));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitBillView>(
            token => target => target.VoidBillAsync(request.Id, request.Input, token),
            (target, token) => new VoidBillCommandHandler(target).Handle(request, token),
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
