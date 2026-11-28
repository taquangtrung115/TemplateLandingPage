namespace OnePortal.Application.UseCases.V1.Commands.VirtualFit.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;

public sealed class SavePaymentConfigCommandHandler(IVirtualFitStore store) : ICommandHandler<SavePaymentConfigCommand, VfitPaymentConfigView>
{
    public Task<Result<VfitPaymentConfigView>> Handle(SavePaymentConfigCommand request, CancellationToken cancellationToken) =>
        store.SavePaymentConfigAsync(request.Input, cancellationToken);
}
