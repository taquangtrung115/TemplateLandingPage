namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.ProductGroups;

using Moq;
using OnePortal.Application.UseCases.V1.Queries.Quoting.ProductGroups;
using OnePortal.Contract.Services.V1.Quoting.ProductGroups;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class SearchQuotingProductGroupsQueryHandlerTests
{
    [Fact]
    public async Task ReturnsInactiveGroupMetadataWhenRequested()
    {
        var group = QuotingProductGroup.Create("LIGHT", "Lighting", "Fixture accessories", 9, false);
        var repository = new Mock<IQuotingProductGroupRepository>(MockBehavior.Strict);
        repository.Setup(x => x.SearchAsync(true, default)).ReturnsAsync([group]);

        var result = await new SearchQuotingProductGroupsQueryHandler(repository.Object)
            .Handle(new SearchQuotingProductGroupsQuery(true), default);

        Assert.Equal(new QuotingProductGroupDto(group.Id, "LIGHT", "Lighting", "Fixture accessories", 9, false),
            Assert.Single(result.Value.Groups));
    }
}
