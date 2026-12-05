namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Queries.Dashboard;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Hrm.Dashboard;
using OnePortal.Contract.Services.V1.Hrm.Dashboard;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmDashboardQueryHandlerTests
{
    [Fact]
    public Task GetDashboardQueryPreservesStoreResult()
    {
        var request = new GetDashboardQuery("chart scope sample", Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IHrmStore, DashboardView>(
            token => target => target.GetDashboardAsync(request.ChartScope, request.DepartmentId, token),
            (target, token) => new GetDashboardQueryHandler(target).Handle(request, token),
            new DashboardView(new DateOnly(2027, 1, 5), 3, 4, 5, 6, [], [], [], [], 11));
    }
}
