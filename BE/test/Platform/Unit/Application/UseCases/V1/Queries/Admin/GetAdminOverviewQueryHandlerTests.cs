namespace OnePortal.Tests.Platform.Unit.Application.UseCases.V1.Queries.Admin;

using Moq;
using OnePortal.Application.UseCases.V1.Queries.Admin;
using OnePortal.Contract.Services.V1.Admin;
using OnePortal.Domain.ReadModels;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class GetAdminOverviewQueryHandlerTests
{
    [Fact]
    public async Task MapsEachCounterIntoItsCorrespondingDashboardField()
    {
        using var cancellation = new CancellationTokenSource();
        var repository = new Mock<IAdminOverviewRepository>(MockBehavior.Strict);
        repository.Setup(x => x.GetCountsAsync(cancellation.Token)).ReturnsAsync(new AdminOverviewCounts(2, 3, 5, 7));

        var result = await new GetAdminOverviewQueryHandler(repository.Object).Handle(new GetAdminOverviewQuery(), cancellation.Token);

        Assert.Equal(new AdminOverviewResponse(2, 3, 5, 7), result.Value);
        repository.Verify(x => x.GetCountsAsync(cancellation.Token), Times.Once);
    }
}
