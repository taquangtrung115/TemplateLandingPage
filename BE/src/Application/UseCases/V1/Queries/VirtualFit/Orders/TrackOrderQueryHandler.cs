namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;

public sealed class TrackOrderQueryHandler(IVirtualFitStore store) : IQueryHandler<TrackOrderQuery, VfitOrderView>
{
    public Task<Result<VfitOrderView>> Handle(TrackOrderQuery request, CancellationToken cancellationToken) =>
        store.TrackOrderAsync(request.OrderCode, request.Phone, cancellationToken);
}
