namespace OnePortal.Tests.Landing.Unit.Domain.Templates;

using FluentAssertions;
using OnePortal.Domain.Entities.Templates;
using Xunit;

public sealed class TemplateValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Template_Create_Should_ThrowArgumentException_WhenNameIsInvalid(string? name)
    {
        var act = () => Template.Create(name!, "slug", "desc", "Wedding", "http://thumb.jpg", null, "{}");
        act.Should().Throw<ArgumentException>().WithParameterName("name");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Template_Create_Should_ThrowArgumentException_WhenSlugIsInvalid(string? slug)
    {
        var act = () => Template.Create("Name", slug!, "desc", "Wedding", "http://thumb.jpg", null, "{}");
        act.Should().Throw<ArgumentException>().WithParameterName("slug");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Template_Create_Should_ThrowArgumentException_WhenThumbnailUrlIsInvalid(string? thumb)
    {
        var act = () => Template.Create("Name", "slug", "desc", "Wedding", thumb!, null, "{}");
        act.Should().Throw<ArgumentException>().WithParameterName("thumbnailUrl");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Template_Create_Should_ThrowArgumentException_WhenDefaultConfigJsonIsInvalid(string? config)
    {
        var act = () => Template.Create("Name", "slug", "desc", "Wedding", "http://thumb.jpg", null, config!);
        act.Should().Throw<ArgumentException>().WithParameterName("defaultConfigJson");
    }

    [Fact]
    public void Template_Update_Should_ThrowArgumentException_WhenNameIsEmpty()
    {
        var template = Template.Create("Name", "slug", "desc", "Wedding", "http://thumb.jpg", null, "{}");
        var act = () => template.Update("", "slug", "desc", "Wedding", "http://thumb.jpg", null, "{}", true);
        act.Should().Throw<ArgumentException>().WithParameterName("name");
    }
}
