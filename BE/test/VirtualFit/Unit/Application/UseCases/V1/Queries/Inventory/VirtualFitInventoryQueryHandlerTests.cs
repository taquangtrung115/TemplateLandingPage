namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Queries.Inventory;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.VirtualFit.Inventory;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Contract.Services.V1.VirtualFit.Inventory;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class VirtualFitInventoryQueryHandlerTests
{
    [Fact]
    public Task GetInventoryQueryPreservesStoreResult()
    {
        var request = new GetInventoryQuery(
            Filter: new VfitInventoryFilter("sample", "category slug sample", true, 5, 20, Guid.NewGuid()));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPage<VfitInventorySkuView>>(
            token => target => target.GetInventoryAsync(request.Filter, token),
            (target, token) => new GetInventoryQueryHandler(target).Handle(request, token),
            new VfitPage<VfitInventorySkuView>([], 3, 4, 20));
    }

    [Fact]
    public Task GetLedgerQueryPreservesStoreResult()
    {
        var request = new GetLedgerQuery(
            Filter: new VfitLedgerFilter("sku code sample", new DateOnly(2027, 1, 6), new DateOnly(2027, 1, 7), 5, 20));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPage<VfitLedgerView>>(
            token => target => target.GetLedgerAsync(request.Filter, token),
            (target, token) => new GetLedgerQueryHandler(target).Handle(request, token),
            new VfitPage<VfitLedgerView>([], 3, 4, 20));
    }

    [Fact]
    public Task GetReceiptsQueryPreservesStoreResult()
    {
        var request = new GetReceiptsQuery(new VfitQueueFilter("sample", "Pending", 4, 20));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitPage<VfitReceiptView>>(
            token => target => target.GetReceiptsAsync(request.Filter, token),
            (target, token) => new GetReceiptsQueryHandler(target).Handle(request, token),
            new VfitPage<VfitReceiptView>([], 3, 4, 20));
    }
}
