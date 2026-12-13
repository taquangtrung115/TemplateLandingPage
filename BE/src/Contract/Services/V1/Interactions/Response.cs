namespace OnePortal.Contract.Services.V1.Interactions;

using OnePortal.Contract.Abstractions.Shared;

public record RsvpResponse(
    Guid Id,
    Guid? CustomizationId,
    string GuestName,
    string? Email,
    string? Phone,
    string AttendingStatus,
    int NumberOfGuests,
    string? DietaryNotes,
    string? Wishes,
    DateTime CreatedAtUtc,
    DateTime? CheckedInAtUtc = null);

public sealed record RsvpPageResponse(IReadOnlyList<RsvpResponse> Data, int Total, int Page, int PageSize, long ExpectedGuests, long CheckedInGuests);

public record GuestbookResponse(
    string SenderName,
    string Message,
    DateTime CreatedAtUtc,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] Guid? Id = null,
    bool IsHidden = false);

public static class InteractionErrors
{
    public static readonly Error VersionRequired = new("Interaction.VersionRequired", "CustomizationVersionId is required.");
    public static readonly Error VersionUnavailable = new("Interaction.VersionUnavailable", "The requested published version is unavailable.");
    public static readonly Error FeatureDisabled = new("Interaction.FeatureDisabled", "This response form is not available.");
    public static readonly Error CustomizationMismatch = new("Interaction.CustomizationMismatch", "The version does not belong to the requested page.");
    public static readonly Error NotFound = new("Interaction.NotFound", "The requested interaction data was not found.");
    public static readonly Error AccessDenied = new("Interaction.AccessDenied", "You do not have access to this interaction data.");
    public static readonly Error InvalidArrivalFilter = new("Interaction.InvalidArrivalFilter", "Kiểm tra bộ lọc khách tham dự.");
    public static readonly Error ArrivalConflict = new("Interaction.ArrivalConflict", "Trạng thái check-in đã thay đổi. Tải lại danh sách khách.");
    public static readonly Error NotAttending = new("Interaction.NotAttending", "Chỉ check-in khách đã xác nhận tham dự.");
}
