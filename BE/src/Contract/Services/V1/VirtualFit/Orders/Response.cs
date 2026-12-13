namespace OnePortal.Contract.Services.V1.VirtualFit.Orders;

public sealed record VfitOrderLineView(Guid Id, Guid ProductId, Guid VariantSkuId, string SkuCode, string ProductName, string Size,
    string ColorName, string ColorHex, string ThumbnailUrl, decimal UnitPrice, int Quantity, decimal LineTotal);
public sealed record VfitShipmentView(string? FromStatus, string ToStatus, string? Carrier, string? TrackingNumber,
    string? LocationOrNote, string ActorName, DateTime CreatedAtUtc);
public sealed record VfitOrderView(Guid Id, string OrderCode, string CustomerName, string CustomerPhone, string? CustomerEmail, string? ShippingAddress,
    string DeliveryMethod, string? ShippingCarrier, string? TrackingNumber, decimal ShippingFee, string PaymentMethod, string PaymentStatus,
    string OrderStatus, decimal SubTotal, decimal DiscountTotal, decimal GrandTotal, string? Notes, string? AdminNote, DateTime CreatedAtUtc,
    DateTime? PaidAtUtc, DateTime? DeliveredAtUtc, int Revision, string? BillNumber, string? TransferMemo, bool CanConfirmPayment, bool IsDemo,
    IReadOnlyList<VfitOrderLineView> Items, IReadOnlyList<VfitShipmentView> ShipmentLogs, DateTime? HoldUntilUtc = null, string? RefundReference = null);
public sealed record VfitDashboardView(decimal PaidToday, decimal DemoPaidToday, int PendingOrders, int ShippingOrders, int LowStockSkus, int PendingPayments);

public sealed record VfitCartSkuView(Guid Id, Guid ProductId, string ProductName, string Slug, string SkuCode, string Size,
    string ColorName, string ThumbnailUrl, decimal UnitPrice, int AvailableQty);
