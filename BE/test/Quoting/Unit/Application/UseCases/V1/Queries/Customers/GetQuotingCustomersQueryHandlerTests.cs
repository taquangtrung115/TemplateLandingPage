namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Customers;

using Moq;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Customers;
using OnePortal.Contract.Services.V1.Quoting.Customers;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class GetQuotingCustomersQueryHandlerTests
{
    [Fact]
    public async Task ForwardsSearchAndReturnsTheCustomerContactDetails()
    {
        using var cancellation = new CancellationTokenSource();
        var customer = QuotingCustomer.Create("Design Office", "Contact Person", "0912345678",
            "contact@example.test", null, "0312345678", null);
        var repository = new Mock<IQuotingCustomerRepository>(MockBehavior.Strict);
        repository.Setup(x => x.SearchAsync("design", true, cancellation.Token)).ReturnsAsync([customer]);

        var result = await new GetQuotingCustomersQueryHandler(repository.Object)
            .Handle(new GetQuotingCustomersQuery("design", true), cancellation.Token);

        var row = Assert.Single(result.Value);
        Assert.Equal(customer.Id, row.Id);
        Assert.Equal("Contact Person", row.ContactPerson);
        Assert.Equal("0912345678", row.Phone);
        Assert.Equal("0312345678", row.TaxCode);
    }
}
