namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;

public sealed class ConfirmMomoCommandHandler(IVirtualFitStore store) : ICommandHandler<ConfirmMomoCommand, VfitPaymentSubmissionView>
{
    public Task<Result<VfitPaymentSubmissionView>> Handle(ConfirmMomoCommand request, CancellationToken cancellationToken) =>
        store.ConfirmMomoAsync(request.Input, cancellationToken);
}
