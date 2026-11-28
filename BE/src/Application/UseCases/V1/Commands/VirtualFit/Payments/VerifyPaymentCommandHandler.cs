namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;

public sealed class VerifyPaymentCommandHandler(IVirtualFitStore store) : ICommandHandler<VerifyPaymentCommand, VfitPaymentView>
{
    public Task<Result<VfitPaymentView>> Handle(VerifyPaymentCommand request, CancellationToken cancellationToken) =>
        store.VerifyPaymentAsync(request.Id, request.Input, cancellationToken);
}
