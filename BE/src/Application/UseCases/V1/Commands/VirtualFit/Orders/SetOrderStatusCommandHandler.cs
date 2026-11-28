namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;

public sealed class SetOrderStatusCommandHandler(IVirtualFitStore store) : ICommandHandler<SetOrderStatusCommand, VfitOrderView>
{
    public Task<Result<VfitOrderView>> Handle(SetOrderStatusCommand request, CancellationToken cancellationToken) =>
        store.SetOrderStatusAsync(request.Id, request.Input, cancellationToken);
}
