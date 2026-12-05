namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Queries.Customers;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Quoting.Customers;
using OnePortal.Contract.Services.V1.Quoting.Customers;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class CustomersQueryGuardTests
{
    [Fact]
    public async Task GetQuotingCustomerByIdQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetQuotingCustomerByIdQuery(Guid.NewGuid());
        var customerRepository = new Mock<IQuotingCustomerRepository>(MockBehavior.Strict);
        customerRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetQuotingCustomerByIdQueryHandler(customerRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotingCustomerErrors.NotFound, result.Error);
        customerRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        customerRepository.VerifyNoOtherCalls();
    }
}
