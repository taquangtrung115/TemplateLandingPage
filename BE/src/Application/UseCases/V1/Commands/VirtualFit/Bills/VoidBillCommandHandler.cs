namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Bills;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Bills;

public sealed class VoidBillCommandHandler(IVirtualFitStore store) : ICommandHandler<VoidBillCommand, VfitBillView>
{
    public Task<Result<VfitBillView>> Handle(VoidBillCommand request, CancellationToken cancellationToken) =>
        store.VoidBillAsync(request.Id, request.Input, cancellationToken);
}
