namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Products;

using Microsoft.EntityFrameworkCore;
using Moq;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Products;
using OnePortal.Contract.Services.V1.Quoting.Products;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using OnePortal.Persistence;
using Xunit;

public sealed class GetQuotingProductsQueryHandlerTests
{
    [Fact]
    public async Task PrefersGroupMetadataAndPreservesLegacyCategoryWhenNoGroupExists()
    {
        await using var database = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var group = QuotingProductGroup.Create("LIGHT", "Lighting", null, 9, true);
        var grouped = QuotingProduct.Create("L1", "Pendant", null, "unit", 45_000, null, "Legacy");
        grouped.AssignGroup(group, updateLegacyCategory: false);
        database.Entry(grouped).Reference(product => product.Group).CurrentValue = group;
        var legacy = QuotingProduct.Create("C1", "Cable", null, "pack", 7_500, null, "Accessories");
        var repository = new Mock<IQuotingProductRepository>(MockBehavior.Strict);
        repository.Setup(x => x.SearchAsync("lamp", "Lighting", false, default)).ReturnsAsync([grouped, legacy]);

        var result = await new GetQuotingProductsQueryHandler(repository.Object)
            .Handle(new GetQuotingProductsQuery("lamp", "Lighting", false), default);

        Assert.Collection(result.Value,
            row => { Assert.Equal("Lighting", row.Category); Assert.Equal(group.Id, row.GroupId); Assert.Equal(9, row.GroupSortOrder); },
            row => { Assert.Equal("Accessories", row.Category); Assert.Null(row.GroupId); Assert.Equal(0, row.GroupSortOrder); });
    }
}
