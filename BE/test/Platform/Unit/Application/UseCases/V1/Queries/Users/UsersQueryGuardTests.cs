namespace OnePortal.Tests.Platform.Unit.Application.UseCases.V1.Queries.Users;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Users;
using OnePortal.Contract.Services.V1.Auth;
using OnePortal.Contract.Services.V1.Users;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class UsersQueryGuardTests
{
    [Fact]
    public async Task GetUserByIdQuery_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetUserByIdQuery(Guid.NewGuid());
        var userRepository = new Mock<IUserRepository>(MockBehavior.Strict);
        userRepository.Setup(target => target.GetByIdAsync(request.Id, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new GetUserByIdQueryHandler(userRepository.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(UserErrors.NotFound, result.Error);
        userRepository.Verify(target => target.GetByIdAsync(request.Id, cancellation.Token), Times.Once);
        userRepository.VerifyNoOtherCalls();
    }
}
