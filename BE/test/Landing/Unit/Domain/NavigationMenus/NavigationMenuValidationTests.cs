namespace OnePortal.Tests.Landing.Unit.Domain.NavigationMenus;

using FluentAssertions;
using OnePortal.Domain.Entities.NavigationMenus;
using Xunit;

public sealed class NavigationMenuValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void NavigationMenu_Create_Should_ThrowArgumentException_WhenTitleIsInvalid(string? title)
    {
        var act = () => NavigationMenu.Create(title!, "/url", null, 1);
        act.Should().Throw<ArgumentException>().WithParameterName("title");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void NavigationMenu_Create_Should_ThrowArgumentException_WhenUrlIsInvalid(string? url)
    {
        var act = () => NavigationMenu.Create("Title", url!, null, 1);
        act.Should().Throw<ArgumentException>().WithParameterName("url");
    }

    [Fact]
    public void NavigationMenu_Update_Should_ThrowArgumentException_WhenParentIdIsSelf()
    {
        var menu = NavigationMenu.Create("Title", "/url", null, 1);
        var act = () => menu.Update("Title", "/url", menu.Id, 1, "_self", null, null, null, true);
        act.Should().Throw<ArgumentException>().WithParameterName("parentId")
            .WithMessage("*cannot be its own parent*");
    }
}
