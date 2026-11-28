namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Inventory;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Inventory;

public sealed class SetReceiptStatusCommandHandler(IVirtualFitStore store) : ICommandHandler<SetReceiptStatusCommand, VfitReceiptView>
{
    public Task<Result<VfitReceiptView>> Handle(SetReceiptStatusCommand request, CancellationToken cancellationToken) =>
        store.SetReceiptStatusAsync(request.Id, request.Input, request.Complete, cancellationToken);
}
