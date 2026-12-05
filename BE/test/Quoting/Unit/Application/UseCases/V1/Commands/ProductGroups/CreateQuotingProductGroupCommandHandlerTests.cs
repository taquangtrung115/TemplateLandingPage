namespace OnePortal.Tests.Quoting.Unit.Application.UseCases.V1.Commands.ProductGroups;

using Moq;
using OnePortal.Application.UseCases.V1.Commands.Quoting.ProductGroups;
using OnePortal.Application.UseCases.V1.Quoting.ProductGroups;
using OnePortal.Contract.Services.V1.Quoting.ProductGroups;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Repositories.Quoting;
using Xunit;

public sealed class CreateQuotingProductGroupCommandHandlerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SavesOnlyIfTheCodeIsUnique(bool unique)
    {
        using var cancellation = new CancellationTokenSource();
        var command = new CreateQuotingProductGroupCommand("LB", "Lighting", "Lighting equipment", 3, false);
        var repository = new Mock<IQuotingProductGroupRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repository.Setup(x => x.IsCodeUniqueAsync(command.Code, null, cancellation.Token)).ReturnsAsync(unique);
        QuotingProductGroup? group = null;
        if (unique)
        {
            repository.Setup(x => x.Add(It.IsAny<QuotingProductGroup>())).Callback<QuotingProductGroup>(value => group = value);
            unitOfWork.Setup(x => x.SaveChangesAsync(cancellation.Token)).ReturnsAsync(1);
        }

        var result = await new CreateQuotingProductGroupCommandHandler(repository.Object, unitOfWork.Object)
            .Handle(command, cancellation.Token);

        if (unique)
        {
            Assert.NotNull(group);
            Assert.Equal(new CreateQuotingProductGroupResult(group.Id), result.Value);
            Assert.Equal(3, group.SortOrder);
            Assert.False(group.IsActive);
            unitOfWork.Verify(x => x.SaveChangesAsync(cancellation.Token), Times.Once);
        }
        else
        {
            Assert.Equal(QuotingProductGroupErrors.DuplicateCode, result.Error);
            unitOfWork.VerifyNoOtherCalls();
        }
    }
}
