namespace OnePortal.Tests.Landing.Unit.Application.UseCases.V1.Commands.Customizations;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Customizations;
using OnePortal.Application.UseCases.V1.Customizations.Helpers;
using OnePortal.Contract.Services.V1.Customizations;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Entities.Customizations;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class CustomizationsCommandGuardTests
{
    [Fact]
    public async Task AssignCustomizationOwnerCommand_WithoutRequiredRole()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new AssignCustomizationOwnerCommand(
            Id: Guid.NewGuid(),
            UserId: Guid.NewGuid(),
            ExpectedRevision: 4,
            CurrentUserId: Guid.NewGuid(),
            CurrentUserRole: "current user role sample");
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var handler = new AssignCustomizationOwnerCommandHandler(repository.Object, users.Object, unitOfWork.Object, NullLogger<AssignCustomizationOwnerCommandHandler>.Instance);

        var result = await handler.Handle(request with { CurrentUserRole = "User" }, cancellation.Token);

        Assert.Equal(CustomizationErrors.Unauthorized, result.Error);
        repository.VerifyNoOtherCalls();
        users.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateCustomizationVersionCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new CreateCustomizationVersionCommand(
            Id: Guid.NewGuid(),
            Title: "Sample title",
            Slug: "sample-record",
            ConfigJson: "config json sample",
            ExpectedRevision: 6,
            RequestId: Guid.NewGuid(),
            CurrentUserId: Guid.NewGuid(),
            CurrentUserRole: "current user role sample");
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new CreateCustomizationVersionCommandHandler(repository.Object, unitOfWork.Object, NullLogger<CreateCustomizationVersionCommandHandler>.Instance);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(CustomizationErrors.NotFound, result.Error);
        repository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        repository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteCustomizationCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new DeleteCustomizationCommand(Guid.NewGuid(), Guid.NewGuid(), "current user role sample", 5);
        var customizationRepository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        customizationRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new DeleteCustomizationCommandHandler(customizationRepository.Object, unitOfWork.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(CustomizationErrors.NotFound, result.Error);
        customizationRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        customizationRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RemoveCustomizationPublicationCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new RemoveCustomizationPublicationCommand(
            Id: Guid.NewGuid(),
            VersionId: Guid.NewGuid(),
            ExpectedRevision: 4,
            CurrentUserId: Guid.NewGuid(),
            CurrentUserRole: "current user role sample");
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new RemoveCustomizationPublicationCommandHandler(repository.Object, unitOfWork.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(CustomizationErrors.NotFound, result.Error);
        repository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        repository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetCustomizationPublicationCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new SetCustomizationPublicationCommand(
            Id: Guid.NewGuid(),
            VersionId: Guid.NewGuid(),
            ExpectedRevision: 4,
            CurrentUserId: Guid.NewGuid(),
            CurrentUserRole: "current user role sample");
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        repository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new SetCustomizationPublicationCommandHandler(repository.Object, unitOfWork.Object, NullLogger<SetCustomizationPublicationCommandHandler>.Instance);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(CustomizationErrors.NotFound, result.Error);
        repository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        repository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }
}
