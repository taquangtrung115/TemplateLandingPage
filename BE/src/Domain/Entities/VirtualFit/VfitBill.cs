namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitBill : TenantEntity<Guid>
{
    public VfitBill() => Id = Guid.NewGuid();

    public string BillNumber { get; set; } = string.Empty;
    public Guid OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? ShippingAddress { get; set; }
    public string BillingStatus { get; set; } = "Issued";
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal VatRate { get; set; }
    public decimal VatAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public DateTime IssuedAtUtc { get; set; }
    public Guid? IssuedByUserId { get; set; }
    public string? VoidReason { get; set; }
    public int Revision { get; set; } = 1;
    public List<VfitBillDetail> Details { get; set; } = [];
}
