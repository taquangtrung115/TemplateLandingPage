namespace OnePortal.Tests.Platform.Unit.Application.UseCases.V1.Commands.Users;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Users;
using OnePortal.Contract.Services.V1.Users;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class UsersCommandGuardTests
{
    [Fact]
    public async Task DeleteUserCommand_CannotDeleteCurrentUser()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new DeleteUserCommand(Guid.NewGuid(), Guid.NewGuid());
        var userRepository = new Mock<IUserRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var handler = new DeleteUserCommandHandler(userRepository.Object, unitOfWork.Object);

        var result = await handler.Handle(request with { CurrentUserId = request.Id }, cancellation.Token);

        Assert.Equal(UserErrors.CannotDeleteSelf, result.Error);
        userRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateUserCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new UpdateUserCommand(Guid.NewGuid(), "full name sample", "User", true);
        var userRepository = new Mock<IUserRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        userRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new UpdateUserCommandHandler(userRepository.Object, unitOfWork.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(UserErrors.NotFound, result.Error);
        userRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        userRepository.VerifyNoOtherCalls();
        unitOfWork.VerifyNoOtherCalls();
    }
}
