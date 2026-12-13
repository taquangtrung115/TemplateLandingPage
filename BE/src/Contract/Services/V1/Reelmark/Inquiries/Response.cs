namespace OnePortal.Contract.Services.V1.Reelmark.Inquiries;

public sealed record InquiryReceipt(Guid Id);
public sealed record InquiryView(Guid Id, string Name, string Email, string Phone, string Company, string Need,
    Guid? ProductId, string? ProductName, string Message, DateTime CreatedAtUtc, string Status, int Revision, string? Assignee, bool IsMine, DateTime? UpdatedAtUtc);
public sealed record InquiryPage(IReadOnlyList<InquiryView> Items, bool HasMore);
