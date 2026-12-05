namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Commands.Support;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Quoting.Support;
using OnePortal.Application.UseCases.V1.Quoting.Support.Helpers;
using OnePortal.Contract.Services.V1.Quoting.Support;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class SupportCommandGuardTests
{
    [Fact]
    public async Task ChangeQuotingSupportStatusCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new ChangeQuotingSupportStatusCommand(Guid.NewGuid(), nameof(QuotingSupportStatus.InProgress), 4, Guid.NewGuid());
        var repository = new Mock<IQuotingSupportRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new ChangeQuotingSupportStatusCommandHandler(repository.Object, unitOfWork.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal("QuotingSupport.NotFound", result.Error.Code);
        repository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        repository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }
}
