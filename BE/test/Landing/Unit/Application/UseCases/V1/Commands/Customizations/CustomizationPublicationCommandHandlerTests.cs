namespace OnePortal.Tests.Landing.Unit.Application.UseCases.V1.Commands.Customizations;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OnePortal.Application.UseCases.V1.Commands.Customizations;
using OnePortal.Contract.Services.V1.Customizations;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Entities.Customizations;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class CustomizationPublicationCommandHandlerTests
{
    [Fact]
    public async Task PublishingRejectsStaleRevisionThenRepeatedPublicationKeepsTheSameRevision()
    {
        var owner = Guid.NewGuid();
        var site = UserCustomization.Create(owner, Guid.NewGuid(), "Landing page", "landing-page", "{}");
        var version = CustomizationVersion.Create(site, Guid.NewGuid(), "snapshot-hash");
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repository.Setup(x => x.GetByIdAsync(site.Id, default)).ReturnsAsync(site);
        repository.Setup(x => x.GetVersionAsync(site.Id, version.Id, default)).ReturnsAsync(version);
        unitOfWork.Setup(x => x.SaveChangesAsync(default)).ReturnsAsync(1);
        var handler = new SetCustomizationPublicationCommandHandler(repository.Object, unitOfWork.Object,
            NullLogger<SetCustomizationPublicationCommandHandler>.Instance);
        var request = new SetCustomizationPublicationCommand(site.Id, version.Id, site.Revision, owner, "User");

        var stale = await handler.Handle(request with { ExpectedRevision = site.Revision + 1 }, default);
        Assert.Equal(CustomizationErrors.Conflict, stale.Error);
        Assert.False(version.IsPublic);
        unitOfWork.VerifyNoOtherCalls();

        var published = await handler.Handle(request, default);
        var repeated = await handler.Handle(request with { ExpectedRevision = published.Value.Revision }, default);

        Assert.True(version.IsPublic);
        Assert.Equal(version.Id, site.PublishedVersionId);
        Assert.Equal(published.Value, repeated.Value);
        unitOfWork.Verify(x => x.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task UnpublishingTheActiveVersionClearsItsPublicPointer()
    {
        var owner = Guid.NewGuid();
        var site = UserCustomization.Create(owner, Guid.NewGuid(), "Landing page", "landing-page", "{}");
        var version = CustomizationVersion.Create(site, Guid.NewGuid(), "snapshot-hash");
        version.Publish();
        site.SetPublication(version.Id);
        var revision = site.Revision;
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repository.Setup(x => x.GetByIdAsync(site.Id, default)).ReturnsAsync(site);
        repository.Setup(x => x.GetVersionAsync(site.Id, version.Id, default)).ReturnsAsync(version);
        unitOfWork.Setup(x => x.SaveChangesAsync(default)).ReturnsAsync(1);
        var handler = new RemoveCustomizationPublicationCommandHandler(repository.Object, unitOfWork.Object);

        var result = await handler.Handle(new RemoveCustomizationPublicationCommand(site.Id, version.Id, revision, owner, "User"), default);

        Assert.False(version.IsPublic);
        Assert.Null(site.PublishedVersionId);
        Assert.Equal(revision + 1, result.Value.Revision);
        unitOfWork.Verify(x => x.SaveChangesAsync(default), Times.Once);
    }
}
