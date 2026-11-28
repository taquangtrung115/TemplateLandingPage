namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitPaymentTransaction : TenantEntity<Guid>
{
    public VfitPaymentTransaction() => Id = Guid.NewGuid();

    public string TransactionCode { get; set; } = string.Empty;
    public Guid OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public Guid? BillId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string DestinationAccount { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string TransferMemo { get; set; } = string.Empty;
    public string? ProviderTransId { get; set; }
    public string CustomerPhone { get; set; } = string.Empty;
    public string? Note { get; set; }
    public string Status { get; set; } = "PendingVerify";
    public string? StaffNote { get; set; }
    public Guid? VerifiedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public int Revision { get; set; } = 1;
}
