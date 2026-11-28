namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;

public sealed class GetOrderQueryHandler(IVirtualFitStore store) : IQueryHandler<GetOrderQuery, VfitOrderView>
{
    public Task<Result<VfitOrderView>> Handle(GetOrderQuery request, CancellationToken cancellationToken) =>
        store.GetOrderAsync(request.Id, cancellationToken);
}
