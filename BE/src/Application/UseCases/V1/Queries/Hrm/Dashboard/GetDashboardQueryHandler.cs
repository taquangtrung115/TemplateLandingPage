namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Dashboard;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Dashboard;

public sealed class GetDashboardQueryHandler(IHrmStore store) : IQueryHandler<GetDashboardQuery, DashboardView>
{
    private readonly IHrmStore _store = store;

    public Task<Result<DashboardView>> Handle(GetDashboardQuery request, CancellationToken cancellationToken) =>
        _store.GetDashboardAsync(request.ChartScope, request.DepartmentId, cancellationToken);
}
