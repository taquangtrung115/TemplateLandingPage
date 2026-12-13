namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitOrder : TenantEntity<Guid>
{
    public VfitOrder() => Id = Guid.NewGuid();

    public string OrderCode { get; set; } = string.Empty;
    public Guid? CheckoutRequestId { get; set; }
    public string? CheckoutFingerprint { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? CustomerEmail { get; set; }
    public string? ShippingAddress { get; set; }
    public string DeliveryMethod { get; set; } = string.Empty;
    public string? ShippingCarrier { get; set; }
    public string? TrackingNumber { get; set; }
    public decimal ShippingFee { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = "Unpaid";
    public string OrderStatus { get; set; } = "Pending";
    public decimal SubTotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public string? Notes { get; set; }
    public string? AdminNote { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? HoldUntilUtc { get; set; }
    public DateTime? RefundedAtUtc { get; set; }
    public Guid? RefundedBy { get; set; }
    public string? RefundReference { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }
    public bool IsDemo { get; set; }
    public int Revision { get; set; } = 1;
    public List<VfitOrderItem> Items { get; set; } = [];
    public List<VfitOrderShipmentLog> ShipmentLogs { get; set; } = [];
}
