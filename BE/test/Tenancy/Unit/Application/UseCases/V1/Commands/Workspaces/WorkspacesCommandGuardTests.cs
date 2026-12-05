namespace OnePortal.Tests.Tenancy.Unit.Application.UseCases.V1.Commands.Workspaces;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Commands.Tenancy;
using OnePortal.Application.UseCases.V1.Tenancy.Helpers;
using OnePortal.Contract.Services.V1.Tenancy;
using OnePortal.Domain.Entities.Tenancy;
using Xunit;

public sealed class WorkspacesCommandGuardTests
{
    [Fact]
    public async Task ConfigureTenantApplicationCommand_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new ConfigureTenantApplicationCommand(Guid.NewGuid(), "app key sample", true, true);
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new ConfigureTenantApplicationCommandHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteTenantCommand_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new DeleteTenantCommand(Guid.NewGuid(), "confirm key sample", true);
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new DeleteTenantCommandHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RemoveTenantMemberCommand_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new RemoveTenantMemberCommand(Guid.NewGuid(), "app key sample", Guid.NewGuid());
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new RemoveTenantMemberCommandHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetTenantWorkspaceMembershipCommand_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new SetTenantWorkspaceMembershipCommand(
            TenantId: Guid.NewGuid(),
            Email: "guest@example.test",
            Role: "User",
            FullName: "full name sample",
            NewPassword: "new password sample");
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var handler = new SetTenantWorkspaceMembershipCommandHandler(store.Object, new RequestActor(), passwordHasher.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
        passwordHasher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UninstallTenantApplicationCommand_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new UninstallTenantApplicationCommand(Guid.NewGuid(), "app key sample", true);
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new UninstallTenantApplicationCommandHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateTenantCommand_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new UpdateTenantCommand(Guid.NewGuid(), "Sample record", true);
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new UpdateTenantCommandHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateTenantMemberProfileCommand_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new UpdateTenantMemberProfileCommand(
            TenantId: Guid.NewGuid(),
            UserId: Guid.NewGuid(),
            FullName: "full name sample",
            NewPassword: "new password sample",
            AppKey: "app key sample");
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var handler = new UpdateTenantMemberProfileCommandHandler(store.Object, new RequestActor(), passwordHasher.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
        passwordHasher.VerifyNoOtherCalls();
    }
}
