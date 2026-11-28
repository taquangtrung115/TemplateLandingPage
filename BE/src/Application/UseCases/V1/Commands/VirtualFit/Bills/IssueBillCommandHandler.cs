namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Bills;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Bills;

public sealed class IssueBillCommandHandler(IVirtualFitStore store) : ICommandHandler<IssueBillCommand, VfitBillView>
{
    public Task<Result<VfitBillView>> Handle(IssueBillCommand request, CancellationToken cancellationToken) =>
        store.IssueBillAsync(request.OrderId, cancellationToken);
}
