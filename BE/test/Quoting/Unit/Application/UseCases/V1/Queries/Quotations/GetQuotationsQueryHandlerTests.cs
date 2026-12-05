namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Quotations;

using Moq;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Quotations;
using OnePortal.Contract.Services.V1.Quoting.Quotations;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class GetQuotationsQueryHandlerTests
{
    [Fact]
    public async Task KeepsFilteredTotalForPageBeyondTheLastRow()
    {
        using var cancellation = new CancellationTokenSource();
        var customerId = Guid.NewGuid();
        var request = new GetQuotationsQuery("Sent", customerId, "LED", 3, 20);
        var repository = new Mock<IQuotationRepository>(MockBehavior.Strict);
        repository.Setup(x => x.GetPagedAsync("Sent", customerId, "LED", 3, 20, cancellation.Token)).ReturnsAsync([]);
        repository.Setup(x => x.CountAsync("Sent", customerId, "LED", cancellation.Token)).ReturnsAsync(29);

        var result = await new GetQuotationsQueryHandler(repository.Object).Handle(request, cancellation.Token);

        Assert.Empty(result.Value.Data);
        Assert.Equal(29, result.Value.Total);
        Assert.Equal(3, result.Value.Page);
        Assert.Equal(20, result.Value.PageSize);
    }
}
