namespace OnePortal.Tests.Landing.Unit.Application.UseCases.V1.Queries.Customizations;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Customizations.Helpers;
using OnePortal.Application.UseCases.V1.Queries.Customizations;
using OnePortal.Contract.Services.V1.Customizations;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class CustomizationsQueryGuardTests
{
    [Fact]
    public async Task GetCustomizationByIdQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetCustomizationByIdQuery(Guid.NewGuid(), Guid.NewGuid(), "current user role sample");
        var customizationRepository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var templateRepository = new Mock<ITemplateRepository>(MockBehavior.Strict);
        customizationRepository.Setup(target => target.ReadByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetCustomizationByIdQueryHandler(customizationRepository.Object, templateRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(CustomizationErrors.NotFound, result.Error);
        customizationRepository.Verify(target => target.ReadByIdAsync(request.Id, cancellation.Token), Times.Once);
        customizationRepository.VerifyNoOtherCalls();
        templateRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetCustomizationVersionQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetCustomizationVersionQuery(
            Id: Guid.NewGuid(),
            VersionId: Guid.NewGuid(),
            CurrentUserId: Guid.NewGuid(),
            CurrentUserRole: "current user role sample");
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var scope = new Mock<ITenantContext>(MockBehavior.Strict);
        repository.Setup(target => target.ReadAccessAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetCustomizationVersionQueryHandler(repository.Object, scope.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(CustomizationErrors.NotFound, result.Error);
        repository.Verify(target => target.ReadAccessAsync(request.Id, cancellation.Token), Times.Once);
        repository.VerifyNoOtherCalls();
        scope.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetCustomizationVersionsQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetCustomizationVersionsQuery(Guid.NewGuid(), Guid.NewGuid(), "current user role sample", 5, 20);
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var scope = new Mock<ITenantContext>(MockBehavior.Strict);
        repository.Setup(target => target.ReadAccessAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetCustomizationVersionsQueryHandler(repository.Object, scope.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(CustomizationErrors.NotFound, result.Error);
        repository.Verify(target => target.ReadAccessAsync(request.Id, cancellation.Token), Times.Once);
        repository.VerifyNoOtherCalls();
        scope.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetMyCustomizationsQuery_WithoutRequiredRole()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetMyCustomizationsQuery(Guid.NewGuid(), 3, 20);
        var customizationRepository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var scope = new Mock<ITenantContext>(MockBehavior.Strict);
        var handler = new GetMyCustomizationsQueryHandler(customizationRepository.Object, scope.Object);

        var result = await handler.Handle(request with { UserId = Guid.Empty }, cancellation.Token);

        Assert.Equal(CustomizationErrors.Unauthorized, result.Error);
        customizationRepository.VerifyNoOtherCalls();
        scope.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SearchAdminCustomizationsQuery_WithoutRequiredRole()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new SearchAdminCustomizationsQuery(Guid.NewGuid(), "current user role sample", true, 5, 20);
        var repository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var scope = new Mock<ITenantContext>(MockBehavior.Strict);
        var handler = new SearchAdminCustomizationsQueryHandler(repository.Object, scope.Object);

        var result = await handler.Handle(request with { CurrentUserRole = "User" }, cancellation.Token);

        Assert.Equal(CustomizationErrors.Unauthorized, result.Error);
        repository.VerifyNoOtherCalls();
        scope.VerifyNoOtherCalls();
    }
}
