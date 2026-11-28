namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;
using OnePortal.Contract.Services.V1.VirtualFit;

public sealed class GetOrdersQueryHandler(IVirtualFitStore store) : IQueryHandler<GetOrdersQuery, VfitPage<VfitOrderView>>
{
    public Task<Result<VfitPage<VfitOrderView>>> Handle(GetOrdersQuery request, CancellationToken cancellationToken) =>
        store.GetOrdersAsync(request.Filter, cancellationToken);
}
