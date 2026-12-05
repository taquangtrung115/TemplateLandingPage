namespace OnePortal.Tests.Platform.Unit.Application.UseCases.V1.Queries.Auth;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Queries.Auth;
using OnePortal.Contract.Services.V1.Auth;
using OnePortal.Contract.Services.V1.Users;
using OnePortal.Domain.Entities.Users;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class AuthQueryGuardTests
{
    [Theory]
    [InlineData(null, "User")]
    [InlineData("Admin", "Admin")]
    public async Task CurrentUserRoleComesFromTheRequestScope(string? workspaceRole, string expectedRole)
    {
        var user = User.Create("staff@example.test", "stored-hash", "Staff", "Admin");
        var actor = new RequestActor();
        actor.Initialize(user.Id, false, workspaceRole);
        var repository = new Mock<IUserRepository>(MockBehavior.Strict);
        repository.Setup(x => x.GetByIdAsync(user.Id, default)).ReturnsAsync(user);
        var handler = new GetCurrentUserQueryHandler(repository.Object, actor);

        var result = await handler.Handle(new GetCurrentUserQuery(user.Id), default);

        Assert.Equal(user.Id, result.Value.Id);
        Assert.Equal(expectedRole, result.Value.Role);
        Assert.False(result.Value.IsPlatformAdmin);
    }

    [Fact]
    public async Task GetCurrentUserQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetCurrentUserQuery(Guid.NewGuid());
        var userRepository = new Mock<IUserRepository>(MockBehavior.Strict);
        var actor = new Mock<IRequestActor>(MockBehavior.Strict);
        userRepository.Setup(target => target.GetByIdAsync(request.UserId, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetCurrentUserQueryHandler(userRepository.Object, actor.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(UserErrors.NotFound, result.Error);
        userRepository.Verify(target => target.GetByIdAsync(request.UserId, cancellation.Token), Times.Once);
        userRepository.VerifyNoOtherCalls();
        actor.VerifyNoOtherCalls();
    }
}
