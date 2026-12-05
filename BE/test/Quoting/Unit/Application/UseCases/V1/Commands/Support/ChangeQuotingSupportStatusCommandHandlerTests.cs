namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Commands.Support;

using Moq;
using OnePortal.Application.UseCases.V1.Commands.Quoting.Support;
using OnePortal.Contract.Services.V1.Quoting.Support;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class ChangeQuotingSupportStatusCommandHandlerTests
{
    [Theory]
    [InlineData("Unknown")]
    [InlineData("2")]
    public async Task RejectsNonCanonicalStatusBeforeLoadingOrSaving(string status)
    {
        var repository = new Mock<IQuotingSupportRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var handler = new ChangeQuotingSupportStatusCommandHandler(repository.Object, unitOfWork.Object);

        var result = await handler.Handle(new ChangeQuotingSupportStatusCommand(Guid.NewGuid(), status, 1, Guid.NewGuid()), default);

        Assert.Equal("QuotingSupport.InvalidStatus", result.Error.Code);
        repository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChecksExpectedRevisionBeforeRecordingTheOperator(bool stale)
    {
        var ticket = QuotingSupportRequest.Create(Guid.NewGuid(), "Requester", "requester@example.test", null,
            "PDF", "normal", "Need help with exporting the quote.");
        var actorId = Guid.NewGuid();
        var repository = new Mock<IQuotingSupportRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repository.Setup(x => x.GetByIdAsync(ticket.Id, default)).ReturnsAsync(ticket);
        if (!stale)
        {
            repository.Setup(x => x.Update(ticket));
            unitOfWork.Setup(x => x.SaveChangesAsync(default)).ReturnsAsync(1);
        }
        var handler = new ChangeQuotingSupportStatusCommandHandler(repository.Object, unitOfWork.Object);
        var command = new ChangeQuotingSupportStatusCommand(ticket.Id, "Resolved", stale ? ticket.Revision - 1 : ticket.Revision, actorId);

        var result = await handler.Handle(command, default);

        if (stale)
        {
            Assert.Equal("QuotingSupport.Conflict", result.Error.Code);
            Assert.Equal(QuotingSupportStatus.New, ticket.Status);
            unitOfWork.VerifyNoOtherCalls();
        }
        else
        {
            Assert.Equal("Resolved", result.Value.Request.Status);
            Assert.Equal(actorId, result.Value.Request.ResolvedByUserId);
            Assert.Equal(command.ExpectedRevision + 1, result.Value.Request.Revision);
            unitOfWork.Verify(x => x.SaveChangesAsync(default), Times.Once);
        }
    }
}
