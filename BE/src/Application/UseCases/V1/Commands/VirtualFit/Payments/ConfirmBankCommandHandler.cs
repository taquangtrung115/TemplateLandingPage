namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;

public sealed class ConfirmBankCommandHandler(IVirtualFitStore store) : ICommandHandler<ConfirmBankCommand, VfitPaymentSubmissionView>
{
    public Task<Result<VfitPaymentSubmissionView>> Handle(ConfirmBankCommand request, CancellationToken cancellationToken) =>
        store.ConfirmBankAsync(request.Input, cancellationToken);
}
