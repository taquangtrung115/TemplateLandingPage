namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitStorePaymentConfig : TenantEntity<Guid>
{
    public VfitStorePaymentConfig() => Id = Guid.NewGuid();

    public string StoreName { get; set; } = string.Empty;
    public string? Hotline { get; set; }
    public string? Address { get; set; }
    public bool MomoEnabled { get; set; }
    public string? MomoPartnerName { get; set; }
    public string? MomoPhone { get; set; }
    public string? MomoQrImageUrl { get; set; }
    public string? MomoPayLinkTemplate { get; set; }
    public bool BankEnabled { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNumber { get; set; }
    public string? BankAccountName { get; set; }
    public string? BankBranch { get; set; }
    public bool IsDemo { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public int Revision { get; set; } = 1;
}
