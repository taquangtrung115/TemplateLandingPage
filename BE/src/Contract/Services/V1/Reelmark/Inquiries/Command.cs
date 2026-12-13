namespace OnePortal.Contract.Services.V1.Reelmark.Inquiries;

using OnePortal.Contract.Abstractions.Message;

public sealed record CreateInquiryCommand(Guid RequestId, string? Name, string? Email, string? Phone, string? Company,
    string? Need, Guid? ProductId, string? Message) : ICommand<InquiryReceipt>;

public sealed record SetInquiryStatusCommand(Guid Id, string Status, int ExpectedRevision) : ICommand<InquiryReceipt>;
