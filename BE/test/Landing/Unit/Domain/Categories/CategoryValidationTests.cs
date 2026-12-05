namespace OnePortal.Tests.Landing.Unit.Domain.Categories;

using FluentAssertions;
using OnePortal.Domain.Entities.Categories;
using Xunit;

public sealed class CategoryValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Category_Create_Should_ThrowArgumentException_WhenNameIsInvalid(string? name)
    {
        var act = () => Category.Create(name!, "slug", "desc", "Heart", 1);
        act.Should().Throw<ArgumentException>().WithParameterName("name");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Category_Create_Should_ThrowArgumentException_WhenSlugIsInvalid(string? slug)
    {
        var act = () => Category.Create("Name", slug!, "desc", "Heart", 1);
        act.Should().Throw<ArgumentException>().WithParameterName("slug");
    }

    [Fact]
    public void Category_Update_Should_ThrowArgumentException_WhenSlugIsEmpty()
    {
        var category = Category.Create("Name", "slug", "desc", "Heart", 1);
        var act = () => category.Update("Name", "", "desc", "Heart", 1, true);
        act.Should().Throw<ArgumentException>().WithParameterName("slug");
    }
}
