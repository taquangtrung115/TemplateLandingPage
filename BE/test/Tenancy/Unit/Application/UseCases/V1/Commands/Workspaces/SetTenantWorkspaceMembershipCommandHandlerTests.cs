namespace OnePortal.Tests.Tenancy.Unit.Application.UseCases.V1.Commands.Workspaces;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Commands.Tenancy;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Tenancy;
using Xunit;

public sealed class SetTenantWorkspaceMembershipCommandHandlerTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("changed password", "new-hash")]
    public async Task NormalizesMemberIdentityAndHashesOnlyAnExplicitPassword(string? password, string? expectedHash)
    {
        using var cancellation = new CancellationTokenSource();
        var tenantId = Guid.NewGuid();
        var actor = new RequestActor();
        actor.Initialize(Guid.NewGuid(), true, null);
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var hasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        if (password is not null)
            hasher.Setup(x => x.HashPassword(password)).Returns(expectedHash!);
        store.Setup(x => x.SetWorkspaceMembershipAsync(tenantId, "admin@example.test", "Admin", "Workspace Admin",
            expectedHash, cancellation.Token)).ReturnsAsync(Result.Success(true));
        var handler = new SetTenantWorkspaceMembershipCommandHandler(store.Object, actor, hasher.Object);
        var command = new SetTenantWorkspaceMembershipCommand(tenantId, " ADMIN@example.test ", "Admin", " Workspace Admin ", password);

        var result = await handler.Handle(command, cancellation.Token);

        Assert.True(result.Value);
        if (password is null) hasher.VerifyNoOtherCalls();
        else hasher.Verify(x => x.HashPassword(password), Times.Once);
    }
}
