namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Inventory;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Inventory;

public sealed class AdjustInventoryCommandHandler(IVirtualFitStore store) : ICommandHandler<AdjustInventoryCommand, VfitInventorySkuView>
{
    public Task<Result<VfitInventorySkuView>> Handle(AdjustInventoryCommand request, CancellationToken cancellationToken) =>
        store.AdjustInventoryAsync(request.Input, cancellationToken);
}
