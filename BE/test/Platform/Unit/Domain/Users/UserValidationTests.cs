namespace OnePortal.Tests.Platform.Unit.Domain.Users;

using FluentAssertions;
using OnePortal.Domain.Entities.Users;
using Xunit;

public sealed class UserValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void User_Create_Should_ThrowArgumentException_WhenEmailIsInvalid(string? email)
    {
        var act = () => User.Create(email!, "passwordHash", "Nguyen Van A");
        act.Should().Throw<ArgumentException>().WithParameterName("email");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void User_Create_Should_ThrowArgumentException_WhenPasswordHashIsInvalid(string? hash)
    {
        var act = () => User.Create("test@template.com", hash!, "Nguyen Van A");
        act.Should().Throw<ArgumentException>().WithParameterName("passwordHash");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void User_Create_Should_ThrowArgumentException_WhenFullNameIsInvalid(string? fullName)
    {
        var act = () => User.Create("test@template.com", "hash", fullName!);
        act.Should().Throw<ArgumentException>().WithParameterName("fullName");
    }

    [Fact]
    public void User_UpdateProfile_Should_ThrowArgumentException_WhenFullNameIsEmpty()
    {
        var user = User.Create("test@template.com", "hash", "Valid Name");
        var act = () => user.UpdateProfile("", "Admin", true);
        act.Should().Throw<ArgumentException>().WithParameterName("fullName");
    }

    [Fact]
    public void User_ChangePassword_Should_ThrowArgumentException_WhenPasswordHashIsEmpty()
    {
        var user = User.Create("test@template.com", "hash", "Valid Name");
        var act = () => user.ChangePassword("");
        act.Should().Throw<ArgumentException>().WithParameterName("newPasswordHash");
    }

    [Fact]
    public void User_Delete_Should_SetSoftDeleteFlags()
    {
        var user = User.Create("test@template.com", "hash", "Valid Name");
        user.Delete();
        user.IsDeleted.Should().BeTrue();
        user.DeletedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public void User_Create_Should_NormalizeEmail_And_TrimFullName()
    {
        var user = User.Create("  User.Test@Example.COM  ", "hash123", "  Nguyen Van A  ");
        user.Email.Should().Be("user.test@example.com");
        user.FullName.Should().Be("Nguyen Van A");
    }
}
