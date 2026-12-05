namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Support;

using Moq;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Support;
using OnePortal.Contract.Services.V1.Quoting.Support;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class SearchQuotingSupportQueryHandlerTests
{
    [Theory]
    [InlineData("Unknown")]
    [InlineData("1")]
    [InlineData("New, InProgress")]
    public async Task RejectsNonCanonicalStatusBeforeReadingTheStore(string status)
    {
        var repository = new Mock<IQuotingSupportRepository>(MockBehavior.Strict);
        var handler = new SearchQuotingSupportQueryHandler(repository.Object);

        var result = await handler.Handle(new SearchQuotingSupportQuery(status), default);

        Assert.Equal("QuotingSupport.InvalidStatus", result.Error.Code);
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UsesIdenticalFiltersForRowsAndCountAndMapsTheWorkflowStatus()
    {
        var row = QuotingSupportRequest.Create(Guid.NewGuid(), "Customer", "guest@example.test", null,
            "PDF", "urgent", "PDF preview missing.");
        row.ChangeStatus(QuotingSupportStatus.InProgress, Guid.NewGuid());
        using var cancellation = new CancellationTokenSource();
        var repository = new Mock<IQuotingSupportRepository>(MockBehavior.Strict);
        repository.Setup(x => x.CountAsync(QuotingSupportStatus.InProgress, "PDF", "urgent", cancellation.Token)).ReturnsAsync(29);
        repository.Setup(x => x.SearchAsync(QuotingSupportStatus.InProgress, "PDF", "urgent", 3, 10, cancellation.Token))
            .ReturnsAsync([row]);

        var result = await new SearchQuotingSupportQueryHandler(repository.Object)
            .Handle(new SearchQuotingSupportQuery("InProgress", "PDF", "urgent", 3, 10), cancellation.Token);

        Assert.Equal(29, result.Value.Total);
        Assert.Equal(3, result.Value.Page);
        Assert.Equal(10, result.Value.PageSize);
        var mapped = Assert.Single(result.Value.Data);
        Assert.Equal(row.Id, mapped.Id);
        Assert.Equal("InProgress", mapped.Status);
        Assert.Equal(row.Revision, mapped.Revision);
    }
}
