namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Orders;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Orders;

public sealed class GetDashboardQueryHandler(IVirtualFitStore store) : IQueryHandler<GetDashboardQuery, VfitDashboardView>
{
    public Task<Result<VfitDashboardView>> Handle(GetDashboardQuery request, CancellationToken cancellationToken) =>
        store.GetDashboardAsync(cancellationToken);
}
