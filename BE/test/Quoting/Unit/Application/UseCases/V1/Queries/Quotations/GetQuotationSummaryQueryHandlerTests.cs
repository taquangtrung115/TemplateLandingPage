namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Quotations;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Quotations;
using OnePortal.Contract.Services.V1.Quoting.Quotations;
using Xunit;

public sealed class GetQuotationSummaryQueryHandlerTests
{
    [Fact]
    public async Task UsesMidnightUtcOnTheFirstDayOfTheCurrentMonth()
    {
        using var cancellation = new CancellationTokenSource();
        var summary = new GetQuotationSummaryResult(7, 2, 2, 1, 1, 1, 90_000, new Dictionary<string, decimal>());
        var service = new Mock<IQuotationSummaryService>(MockBehavior.Strict);
        var now = DateTime.UtcNow;
        var requestedDate = default(DateTime);
        service.Setup(x => x.GetSummaryAsync(It.IsAny<DateTime>(), cancellation.Token))
            .Callback<DateTime, CancellationToken>((date, _) => requestedDate = date)
            .ReturnsAsync(summary);

        var result = await new GetQuotationSummaryQueryHandler(service.Object)
            .Handle(new GetQuotationSummaryQuery(), cancellation.Token);

        Assert.Same(summary, result.Value);
        Assert.Equal(DateTimeKind.Utc, requestedDate.Kind);
        Assert.InRange(requestedDate, MonthStart(now), MonthStart(DateTime.UtcNow));
        Assert.Equal(MonthStart(requestedDate), requestedDate);
    }

    private static DateTime MonthStart(DateTime timestamp) =>
        new(timestamp.Year, timestamp.Month, 1, 0, 0, 0, DateTimeKind.Utc);
}
