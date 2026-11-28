namespace OnePortal.Contract.Services.V1.VirtualFit.Orders;

using OnePortal.Contract.Abstractions.Message;

public sealed record CreateOrderCommand(VfitOrderInput Input) : ICommand<VfitOrderView>;

public sealed record SetOrderStatusCommand(Guid Id, VfitOrderStatusInput Input) : ICommand<VfitOrderView>;

public sealed record VfitOrderLineInput(Guid VariantSkuId, int Quantity);
public sealed record VfitOrderInput(Guid CheckoutRequestId, string CustomerName, string CustomerPhone, string? CustomerEmail, string? ShippingAddress,
    string DeliveryMethod, string? ShippingCarrier, string PaymentMethod, string? Notes, IReadOnlyList<VfitOrderLineInput> Items, decimal? ExpectedGrandTotal = null);
public sealed record VfitOrderStatusInput(string Status, string? ShippingCarrier, string? TrackingNumber, string? Note, int ExpectedRevision);
