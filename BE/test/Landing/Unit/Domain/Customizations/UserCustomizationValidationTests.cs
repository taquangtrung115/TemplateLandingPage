namespace OnePortal.Tests.Landing.Unit.Domain.Customizations;

using FluentAssertions;
using OnePortal.Domain.Entities.Customizations;
using Xunit;

public sealed class UserCustomizationValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void UserCustomization_Create_Should_ThrowArgumentException_WhenTitleIsInvalid(string? title)
    {
        var act = () => UserCustomization.Create(Guid.NewGuid(), Guid.NewGuid(), title!, "slug", "{}");
        act.Should().Throw<ArgumentException>().WithParameterName("title");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void UserCustomization_Create_Should_ThrowArgumentException_WhenSlugIsInvalid(string? slug)
    {
        var act = () => UserCustomization.Create(Guid.NewGuid(), Guid.NewGuid(), "Title", slug!, "{}");
        act.Should().Throw<ArgumentException>().WithParameterName("slug");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void UserCustomization_Create_Should_ThrowArgumentException_WhenConfigJsonIsInvalid(string? config)
    {
        var act = () => UserCustomization.Create(Guid.NewGuid(), Guid.NewGuid(), "Title", "slug", config!);
        act.Should().Throw<ArgumentException>().WithParameterName("configJson");
    }
}
