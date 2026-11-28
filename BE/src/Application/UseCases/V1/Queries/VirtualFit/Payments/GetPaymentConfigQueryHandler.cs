namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;

public sealed class GetPaymentConfigQueryHandler(IVirtualFitStore store) : IQueryHandler<GetPaymentConfigQuery, VfitPaymentConfigView>
{
    public Task<Result<VfitPaymentConfigView>> Handle(GetPaymentConfigQuery request, CancellationToken cancellationToken) =>
        store.GetPaymentConfigAsync(cancellationToken);
}
