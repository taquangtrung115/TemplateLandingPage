namespace OnePortal.Contract.Services.V1.Interactions;

using OnePortal.Contract.Abstractions.Message;

public record SubmitRsvpCommand(
    Guid? CustomizationVersionId,
    Guid? CustomizationId,
    string GuestName,
    string? Email,
    string? Phone,
    string AttendingStatus,
    int NumberOfGuests,
    string? DietaryNotes,
    string? Wishes) : ICommand<Guid>;

public record SubmitGuestbookCommand(
    Guid? CustomizationVersionId,
    Guid? CustomizationId,
    string SenderName,
    string Message) : ICommand<Guid>;

public sealed record RsvpArrivalInput(bool CheckedIn, DateTimeOffset? ExpectedCheckedInAt);
public sealed record SetRsvpArrivalCommand(Guid CustomizationId, Guid VersionId, Guid EntryId, RsvpArrivalInput Input,
    Guid? CurrentUserId, bool IsAdmin) : ICommand<bool>;

public sealed record GuestbookVisibilityInput(bool Hidden);
public sealed record SetGuestbookVisibilityCommand(Guid CustomizationId, Guid VersionId, Guid EntryId, bool Hidden,
    Guid? CurrentUserId, bool IsAdmin) : ICommand<bool>;
