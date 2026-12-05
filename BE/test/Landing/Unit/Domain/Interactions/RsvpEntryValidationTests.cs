namespace OnePortal.Tests.Landing.Unit.Domain.Interactions;

using FluentAssertions;
using OnePortal.Domain.Entities.Interactions;
using Xunit;

public sealed class RsvpEntryValidationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void RsvpEntry_Create_Should_ThrowArgumentException_WhenGuestNameIsInvalid(string? name)
    {
        var act = () => RsvpEntry.Create(Guid.NewGuid(), name!, "email@test.com", "0123456789", "attending", 2, null, null);
        act.Should().Throw<ArgumentException>().WithParameterName("guestName");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void RsvpEntry_Create_Should_NormalizeNumberOfGuestsToAtLeastOne(int guests)
    {
        var rsvp = RsvpEntry.Create(Guid.NewGuid(), "Guest", null, null, "attending", guests, null, null);
        rsvp.NumberOfGuests.Should().Be(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void RsvpEntry_Create_Should_DefaultAttendingStatus_WhenEmpty(string? status)
    {
        var rsvp = RsvpEntry.Create(Guid.NewGuid(), "Guest", null, null, status!, 1, null, null);
        rsvp.AttendingStatus.Should().Be("attending");
    }
}
