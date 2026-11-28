namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Bills;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Bills;
using OnePortal.Contract.Services.V1.VirtualFit;

public sealed class GetBillsQueryHandler(IVirtualFitStore store) : IQueryHandler<GetBillsQuery, VfitPage<VfitBillView>>
{
    public Task<Result<VfitPage<VfitBillView>>> Handle(GetBillsQuery request, CancellationToken cancellationToken) =>
        store.GetBillsAsync(request.Filter, cancellationToken);
}
