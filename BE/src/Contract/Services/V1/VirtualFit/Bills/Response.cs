namespace OnePortal.Contract.Services.V1.VirtualFit.Bills;

public sealed record VfitBillLineView(Guid Id, string SkuCode, string ItemName, string Size, string ColorName, int Quantity,
    decimal UnitPrice, decimal DiscountAmount, decimal LineTotal, decimal TaxAmount);
public sealed record VfitBillPaymentView(string Channel, string TransactionCode, string? ProviderTransId, decimal Amount);
public sealed record VfitBillView(Guid Id, string BillNumber, Guid OrderId, string OrderCode, string CustomerName, string CustomerPhone, string? ShippingAddress,
    string BillingStatus, string PaymentMethod, string PaymentStatus, decimal SubTotal, decimal ShippingFee, decimal DiscountAmount, decimal VatRate,
    decimal VatAmount, decimal GrandTotal, decimal PaidAmount, DateTime IssuedAtUtc, string? VoidReason, int Revision,
    IReadOnlyList<VfitBillLineView> Details, IReadOnlyList<VfitBillPaymentView> Payments);
