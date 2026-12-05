namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Commands.Customers;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Quoting.Customers;
using OnePortal.Contract.Services.V1.Quoting.Customers;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class CustomersCommandGuardTests
{
    [Fact]
    public async Task DeleteQuotingCustomerCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new DeleteQuotingCustomerCommand(Guid.NewGuid());
        var customerRepository = new Mock<IQuotingCustomerRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        customerRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new DeleteQuotingCustomerCommandHandler(customerRepository.Object, unitOfWork.Object, NullLogger<DeleteQuotingCustomerCommandHandler>.Instance);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotingCustomerErrors.NotFound, result.Error);
        customerRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        customerRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateQuotingCustomerCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new UpdateQuotingCustomerCommand(
            Id: Guid.NewGuid(),
            Name: "Sample record",
            ContactPerson: "contact person sample",
            Phone: "0912345678",
            Email: "guest@example.test",
            Address: "address sample",
            TaxCode: "tax code sample",
            Notes: "notes sample",
            IsActive: true);
        var customerRepository = new Mock<IQuotingCustomerRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        customerRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new UpdateQuotingCustomerCommandHandler(customerRepository.Object, unitOfWork.Object, NullLogger<UpdateQuotingCustomerCommandHandler>.Instance);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotingCustomerErrors.NotFound, result.Error);
        customerRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        customerRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }
}
