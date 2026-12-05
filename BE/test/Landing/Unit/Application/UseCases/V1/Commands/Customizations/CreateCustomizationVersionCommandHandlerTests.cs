namespace OnePortal.Tests.Landing.Unit.Application.UseCases.V1.Commands.Customizations;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OnePortal.Application.UseCases.V1.Commands.Customizations;
using OnePortal.Contract.Services.V1.Customizations;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Entities.Customizations;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class CreateCustomizationVersionCommandHandlerTests
{
    [Fact]
    public async Task ReplayingARequestReturnsTheOriginalSnapshotAndRejectsADifferentPayload()
    {
        using var cancellation = new CancellationTokenSource();
        var owner = Guid.NewGuid();
        var site = UserCustomization.Create(owner, Guid.NewGuid(), "Draft title", "draft-title", "{}");
        var request = new CreateCustomizationVersionCommand(site.Id, "New title", "new-title", "{}",
            site.Revision, Guid.NewGuid(), owner, "User");
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        CustomizationVersion? snapshot = null;
        repository.Setup(x => x.GetByIdAsync(site.Id, cancellation.Token)).ReturnsAsync(site);
        repository.Setup(x => x.GetVersionByRequestAsync(site.Id, request.RequestId, cancellation.Token))
            .ReturnsAsync(() => snapshot);
        repository.Setup(x => x.FindSlugOwnerAsync("new-title", cancellation.Token)).ReturnsAsync(site.Id);
        repository.Setup(x => x.AddVersion(It.IsAny<CustomizationVersion>()))
            .Callback<CustomizationVersion>(version => snapshot = version);
        unitOfWork.Setup(x => x.SaveChangesAsync(cancellation.Token)).ReturnsAsync(1);
        var handler = new CreateCustomizationVersionCommandHandler(repository.Object, unitOfWork.Object,
            NullLogger<CreateCustomizationVersionCommandHandler>.Instance);

        var created = await handler.Handle(request, cancellation.Token);
        var retried = await handler.Handle(request, cancellation.Token);
        var changed = await handler.Handle(request with { Title = "Different title" }, cancellation.Token);

        Assert.NotNull(snapshot);
        Assert.Equal(snapshot.Id, created.Value.VersionId);
        Assert.Equal(created.Value, retried.Value);
        Assert.Equal(CustomizationErrors.Conflict, changed.Error);
        Assert.Equal("New title", site.Title);
        unitOfWork.Verify(x => x.SaveChangesAsync(cancellation.Token), Times.Once);
        repository.Verify(x => x.AddVersion(It.IsAny<CustomizationVersion>()), Times.Once);
    }
}
