namespace OnePortal.Tests.Landing.Unit.Domain.Interactions;

using FluentAssertions;
using OnePortal.Domain.Entities.Interactions;
using Xunit;

public sealed class GuestbookEntryValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void GuestbookEntry_Create_Should_ThrowArgumentException_WhenSenderNameIsInvalid(string? name)
    {
        var act = () => GuestbookEntry.Create(Guid.NewGuid(), name!, "Best wishes!");
        act.Should().Throw<ArgumentException>().WithParameterName("senderName");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void GuestbookEntry_Create_Should_ThrowArgumentException_WhenMessageIsInvalid(string? message)
    {
        var act = () => GuestbookEntry.Create(Guid.NewGuid(), "Friend", message!);
        act.Should().Throw<ArgumentException>().WithParameterName("message");
    }
}
