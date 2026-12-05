namespace OnePortal.Tests.Platform.Unit.Application.UseCases.V1.Commands.Users;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Users;
using OnePortal.Contract.Services.V1.Auth;
using OnePortal.Contract.Services.V1.Users;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Entities.Users;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class CreateUserCommandHandlerTests
{
    [Fact]
    public async Task DuplicateEmailIsRejectedBeforeHashingOrSaving()
    {
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var command = new CreateUserCommand("staff@example.test", "sample password", "Staff Member", "User");
        users.Setup(x => x.ExistsByEmailAsync(command.Email, default)).ReturnsAsync(true);

        var result = await new CreateUserCommandHandler(users.Object, unitOfWork.Object, passwordHasher.Object).Handle(command, default);

        Assert.Equal(AuthErrors.DuplicateEmail, result.Error);
        passwordHasher.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SavesOnlyThePasswordHashAndReturnsTheCreatedId()
    {
        using var cancellation = new CancellationTokenSource();
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var passwordHasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var command = new CreateUserCommand("STAFF@example.test", "sample password", " Staff Member ", "User");
        users.Setup(x => x.ExistsByEmailAsync(command.Email, cancellation.Token)).ReturnsAsync(false);
        passwordHasher.Setup(x => x.HashPassword(command.Password)).Returns("stored-password-hash");
        User? saved = null;
        users.Setup(x => x.Add(It.IsAny<User>())).Callback<User>(user => saved = user);
        unitOfWork.Setup(x => x.SaveChangesAsync(cancellation.Token)).ReturnsAsync(1);

        var result = await new CreateUserCommandHandler(users.Object, unitOfWork.Object, passwordHasher.Object)
            .Handle(command, cancellation.Token);

        Assert.NotNull(saved);
        Assert.Equal(saved.Id, result.Value);
        Assert.Equal("staff@example.test", saved.Email);
        Assert.Equal("Staff Member", saved.FullName);
        Assert.Equal("stored-password-hash", saved.PasswordHash);
        unitOfWork.Verify(x => x.SaveChangesAsync(cancellation.Token), Times.Once);
    }
}
