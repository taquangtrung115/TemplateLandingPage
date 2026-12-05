namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Commands.Support;

using Moq;
using OnePortal.Application.UseCases.V1.Commands.Quoting.Support;
using OnePortal.Contract.Services.V1.Quoting.Support;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class SubmitQuotingSupportCommandHandlerTests
{
    [Fact]
    public async Task SavesANewRequestWithItsOwnerAndPriority()
    {
        using var cancellation = new CancellationTokenSource();
        var command = new SubmitQuotingSupportCommand(Guid.NewGuid(), "Support Customer", "customer@example.test",
            null, "Export", "high", "Please review the PDF export.");
        var repository = new Mock<IQuotingSupportRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        QuotingSupportRequest? request = null;
        repository.Setup(x => x.Add(It.IsAny<QuotingSupportRequest>())).Callback<QuotingSupportRequest>(value => request = value);
        unitOfWork.Setup(x => x.SaveChangesAsync(cancellation.Token)).ReturnsAsync(1);

        var result = await new SubmitQuotingSupportCommandHandler(repository.Object, unitOfWork.Object).Handle(command, cancellation.Token);

        Assert.NotNull(request);
        Assert.Equal(request.Id, result.Value.Id);
        Assert.Equal(command.UserId, request.CreatedByUserId);
        Assert.Equal(command.Message, request.Message);
        Assert.Equal("high", request.Priority);
        Assert.Equal(QuotingSupportStatus.New, request.Status);
        unitOfWork.Verify(x => x.SaveChangesAsync(cancellation.Token), Times.Once);
    }
}
