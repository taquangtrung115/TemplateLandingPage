namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Commands.ProductGroups;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Quoting.ProductGroups;
using OnePortal.Application.UseCases.V1.Quoting.ProductGroups;
using OnePortal.Contract.Services.V1.Quoting.ProductGroups;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class ProductGroupsCommandGuardTests
{
    [Fact]
    public async Task DeleteQuotingProductGroupCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new DeleteQuotingProductGroupCommand(Guid.NewGuid());
        var repository = new Mock<IQuotingProductGroupRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new DeleteQuotingProductGroupCommandHandler(repository.Object, unitOfWork.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotingProductGroupErrors.NotFound, result.Error);
        repository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        repository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateQuotingProductGroupCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new UpdateQuotingProductGroupCommand(
            Id: Guid.NewGuid(),
            Code: "TEST-001",
            Name: "Sample record",
            Description: "description sample",
            SortOrder: 6,
            IsActive: true);
        var repository = new Mock<IQuotingProductGroupRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new UpdateQuotingProductGroupCommandHandler(repository.Object, unitOfWork.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(QuotingProductGroupErrors.NotFound, result.Error);
        repository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        repository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }
}
