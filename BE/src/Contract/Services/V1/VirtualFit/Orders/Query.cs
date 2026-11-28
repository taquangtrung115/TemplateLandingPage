namespace OnePortal.Contract.Services.V1.VirtualFit.Orders;

using OnePortal.Contract.Abstractions.Message;

public sealed record TrackOrderQuery(string OrderCode, string Phone) : IQuery<VfitOrderView>;

public sealed record GetOrdersQuery(VfitOrderFilter Filter) : IQuery<VfitPage<VfitOrderView>>;

public sealed record GetOrderQuery(Guid Id) : IQuery<VfitOrderView>;

public sealed record GetDashboardQuery() : IQuery<VfitDashboardView>;

public sealed record ValidateCartQuery(IReadOnlyList<VfitOrderLineInput> Items) : IQuery<IReadOnlyList<VfitCartSkuView>>;

public sealed record VfitCartInput(IReadOnlyList<VfitOrderLineInput> Items);

public sealed record VfitOrderFilter(string? Search, string? Status, string? PaymentStatus, int Page, int PageSize);
