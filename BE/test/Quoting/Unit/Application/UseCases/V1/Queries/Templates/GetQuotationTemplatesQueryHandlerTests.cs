namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Templates;

using Moq;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Templates;
using OnePortal.Contract.Services.V1.Quoting.Templates;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class GetQuotationTemplatesQueryHandlerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExcludesDeletedTemplatesAndOptionallyIncludesInactiveOnes(bool includeInactive)
    {
        var active = QuotationTemplate.Create("ACTIVE", "Active", null, true);
        var version = active.AddNewVersion("Template v1", "{}", "", "[]", "{}", "{}", null, null);
        var inactive = QuotationTemplate.Create("INACTIVE", "Hidden", null, false);
        inactive.UpdateInfo("Hidden", null, false);
        var deleted = QuotationTemplate.Create("DELETED", "Deleted", null, false);
        deleted.Delete();
        var repository = new Mock<IQuotationTemplateRepository>(MockBehavior.Strict);
        repository.Setup(x => x.GetAllAsync(default)).ReturnsAsync([active, inactive, deleted]);

        var result = await new GetQuotationTemplatesQueryHandler(repository.Object)
            .Handle(new GetQuotationTemplatesQuery(includeInactive), default);

        Assert.Equal(includeInactive ? new[] { active.Id, inactive.Id } : [active.Id], result.Value.Select(row => row.Id));
        var mapped = Assert.Single(result.Value.First().Versions);
        Assert.Equal(version.Id, mapped.Id);
        Assert.Equal("Template v1", mapped.Title);
    }
}
