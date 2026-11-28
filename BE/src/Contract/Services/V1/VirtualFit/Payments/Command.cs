namespace OnePortal.Contract.Services.V1.VirtualFit.Payments;

using OnePortal.Contract.Abstractions.Message;

public sealed record SavePaymentConfigCommand(VfitPaymentConfigInput Input) : ICommand<VfitPaymentConfigView>;

public sealed record ConfirmMomoCommand(VfitMomoConfirmInput Input) : ICommand<VfitPaymentSubmissionView>;

public sealed record ConfirmBankCommand(VfitBankConfirmInput Input) : ICommand<VfitPaymentSubmissionView>;

public sealed record VerifyPaymentCommand(Guid Id, VfitVerifyPaymentInput Input) : ICommand<VfitPaymentView>;

public sealed record VfitPaymentConfigInput(string StoreName, string? Hotline, string? Address, bool MomoEnabled, string? MomoPartnerName,
    string? MomoPhone, string? MomoQrImageUrl, string? MomoPayLinkTemplate, bool BankEnabled, string? BankCode, string? BankName,
    string? BankAccountNumber, string? BankAccountName, string? BankBranch, int ExpectedRevision);
public sealed record VfitMomoConfirmInput(string OrderCode, decimal Amount, string MomoTransId, string CustomerPhone, string? Note,
    int? ExpectedConfigRevision = null);
public sealed record VfitBankConfirmInput(string OrderCode, string BankCode, decimal Amount, string TransferMemo, string CustomerPhone, string? Note,
    int? ExpectedConfigRevision = null);
public sealed record VfitVerifyPaymentInput(bool IsVerified, string? ProviderTransId, string? StaffNote, int ExpectedRevision);
