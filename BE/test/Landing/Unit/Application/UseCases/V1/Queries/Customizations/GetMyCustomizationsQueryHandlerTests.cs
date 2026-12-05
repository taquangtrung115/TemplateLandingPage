namespace OnePortal.Tests.Landing.Unit.Application.UseCases.V1.Queries.Customizations;

using Moq;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Queries.Customizations;
using OnePortal.Contract.Services.V1.Customizations;
using OnePortal.Domain.ReadModels;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class GetMyCustomizationsQueryHandlerTests
{
    [Fact]
    public async Task SearchesOnlyByOwnerAndReturnsWorkspaceMetadataWithClampedPagination()
    {
        using var cancellation = new CancellationTokenSource();
        var owner = Guid.NewGuid();
        var row = new CustomizationSummary(Guid.NewGuid(), owner, Guid.NewGuid(), "Invitation", "Reception",
            "reception", 4, 2, Guid.NewGuid(), new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc));
        var scope = new TenantContext();
        scope.Initialize(Guid.NewGuid(), "landing", "custom-sites");
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        repository.Setup(x => x.SearchAsync(owner, false, 1, 100, cancellation.Token)).ReturnsAsync(([row], 207));
        var handler = new GetMyCustomizationsQueryHandler(repository.Object, scope);

        var result = await handler.Handle(new GetMyCustomizationsQuery(owner, -2, 500), cancellation.Token);

        Assert.Equal(207, result.Value.Total);
        Assert.Equal(1, result.Value.Page);
        Assert.Equal(100, result.Value.PageSize);
        var site = Assert.Single(result.Value.Data);
        Assert.Equal(row.Id, site.Id);
        Assert.Equal(row.PublishedVersionId, site.PublishedVersionId);
        Assert.Equal("custom-sites", site.TenantKey);
    }
}
