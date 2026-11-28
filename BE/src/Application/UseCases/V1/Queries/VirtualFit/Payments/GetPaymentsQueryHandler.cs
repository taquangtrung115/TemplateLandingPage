namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Payments;
using OnePortal.Contract.Services.V1.VirtualFit;

public sealed class GetPaymentsQueryHandler(IVirtualFitStore store) : IQueryHandler<GetPaymentsQuery, VfitPage<VfitPaymentView>>
{
    public Task<Result<VfitPage<VfitPaymentView>>> Handle(GetPaymentsQuery request, CancellationToken cancellationToken) =>
        store.GetPaymentsAsync(request.Filter, cancellationToken);
}
