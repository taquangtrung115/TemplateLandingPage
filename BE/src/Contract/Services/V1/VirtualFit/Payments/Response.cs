namespace OnePortal.Contract.Services.V1.VirtualFit.Payments;

public sealed record VfitPaymentConfigView(string StoreName, string? Hotline, string? Address, bool MomoEnabled, string? MomoPartnerName,
    string? MomoPhone, string? MomoQrImageUrl, string? MomoPayLinkTemplate, bool BankEnabled, string? BankCode, string? BankName,
    string? BankAccountNumber, string? BankAccountName, string? BankBranch, bool IsDemo, int Revision);
public sealed record VfitPaymentSubmissionView(string TransactionCode, string Status, string PaymentStatus, string? BillNumber);
public sealed record VfitPaymentView(Guid Id, string TransactionCode, Guid OrderId, string OrderCode, Guid? BillId, string Channel, string ProviderName,
    string DestinationAccount, decimal Amount, string TransferMemo, string? ProviderTransId, string CustomerPhone, string? Note, string Status,
    string? StaffNote, Guid? VerifiedByUserId, DateTime CreatedAtUtc, DateTime? VerifiedAtUtc, int Revision);
