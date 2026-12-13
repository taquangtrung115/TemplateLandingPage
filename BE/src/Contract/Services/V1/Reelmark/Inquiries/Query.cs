namespace OnePortal.Contract.Services.V1.Reelmark.Inquiries;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetInquiriesQuery(int Page, string? Status = null) : IQuery<InquiryPage>;
