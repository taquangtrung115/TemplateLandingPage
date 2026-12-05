namespace OnePortal.Tests.Platform.Unit.Application.UseCases.V1.Queries.Users;

using Moq;
using OnePortal.Application.UseCases.V1.Queries.Users;
using OnePortal.Contract.Services.V1.Users;
using OnePortal.Domain.Entities.Users;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class GetUsersQueryHandlerTests
{
    [Fact]
    public async Task PreservesIdentityRoleAndActiveStateInTheUserList()
    {
        var user = User.Create("staff@example.test", "test-hash", "Staff Member", "User");
        user.UpdateProfile("Staff Member", "User", false);
        var repository = new Mock<IUserRepository>(MockBehavior.Strict);
        repository.Setup(x => x.GetAllAsync(default)).ReturnsAsync([user]);

        var result = await new GetUsersQueryHandler(repository.Object).Handle(new GetUsersQuery(), default);

        var mapped = Assert.Single(result.Value);
        Assert.Equal(user.Id, mapped.Id);
        Assert.Equal(user.Email, mapped.Email);
        Assert.Equal(user.FullName, mapped.FullName);
        Assert.Equal("User", mapped.Role);
        Assert.False(mapped.IsActive);
    }
}
