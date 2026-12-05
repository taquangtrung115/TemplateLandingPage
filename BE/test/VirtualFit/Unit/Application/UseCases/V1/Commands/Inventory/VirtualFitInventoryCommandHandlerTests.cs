namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Commands.Inventory;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.VirtualFit.Inventory;
using OnePortal.Contract.Services.V1.VirtualFit.Inventory;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class VirtualFitInventoryCommandHandlerTests
{
    [Fact]
    public Task AdjustInventoryCommandPreservesStoreResult()
    {
        var request = new AdjustInventoryCommand(new VfitAdjustmentInput(Guid.NewGuid(), 3, "note sample", 5));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitInventorySkuView>(
            token => target => target.AdjustInventoryAsync(request.Input, token),
            (target, token) => new AdjustInventoryCommandHandler(target).Handle(request, token),
            new VfitInventorySkuView(
                Id: Guid.NewGuid(),
                ProductId: Guid.NewGuid(),
                SkuCode: "sku code sample",
                ProductName: "product name sample",
                Size: "size sample",
                ColorName: "color name sample",
                ColorHex: "color hex sample",
                StockQty: 9,
                ReservedQty: 10,
                AvailableQty: 11,
                ReorderPoint: 12,
                AverageCost: 12.25m,
                IsActive: true,
                Revision: 15));
    }

    [Fact]
    public Task CreateReceiptCommandPreservesStoreResult()
    {
        var request = new CreateReceiptCommand(
            Input: new VfitReceiptInput(
                SupplierName: "supplier name sample",
                SupplierPhone: "supplier phone sample",
                WarehouseLocation: "warehouse location sample",
                Note: "note sample",
                Items: [new VfitReceiptLineInput(Guid.NewGuid(), 3, 3.25m)]));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitReceiptView>(
            token => target => target.CreateReceiptAsync(request.Input, token),
            (target, token) => new CreateReceiptCommandHandler(target).Handle(request, token),
            new VfitReceiptView(
                Id: Guid.NewGuid(),
                ReceiptCode: "receipt code sample",
                SupplierName: "supplier name sample",
                SupplierPhone: "supplier phone sample",
                WarehouseLocation: "warehouse location sample",
                Note: "note sample",
                Status: "Pending",
                TotalQuantity: 9,
                TotalCost: 9.25m,
                CreatedAtUtc: new DateTime(2027, 1, 14, 8, 0, 0, DateTimeKind.Utc),
                CompletedAtUtc: new DateTime(2027, 1, 15, 8, 0, 0, DateTimeKind.Utc),
                Revision: 13,
                Items: []));
    }

    [Fact]
    public Task SetReceiptStatusCommandPreservesStoreResult()
    {
        var request = new SetReceiptStatusCommand(Guid.NewGuid(), new VfitReceiptStatusInput(2), true);
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitReceiptView>(
            token => target => target.SetReceiptStatusAsync(request.Id, request.Input, request.Complete, token),
            (target, token) => new SetReceiptStatusCommandHandler(target).Handle(request, token),
            new VfitReceiptView(
                Id: Guid.NewGuid(),
                ReceiptCode: "receipt code sample",
                SupplierName: "supplier name sample",
                SupplierPhone: "supplier phone sample",
                WarehouseLocation: "warehouse location sample",
                Note: "note sample",
                Status: "Pending",
                TotalQuantity: 9,
                TotalCost: 9.25m,
                CreatedAtUtc: new DateTime(2027, 1, 14, 8, 0, 0, DateTimeKind.Utc),
                CompletedAtUtc: new DateTime(2027, 1, 15, 8, 0, 0, DateTimeKind.Utc),
                Revision: 13,
                Items: []));
    }
}
