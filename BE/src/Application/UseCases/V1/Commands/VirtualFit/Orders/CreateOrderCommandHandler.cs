namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;

public sealed class CreateOrderCommandHandler(IVirtualFitStore store) : ICommandHandler<CreateOrderCommand, VfitOrderView>
{
    public Task<Result<VfitOrderView>> Handle(CreateOrderCommand request, CancellationToken cancellationToken) =>
        store.CreateOrderAsync(request.Input, cancellationToken);
}
