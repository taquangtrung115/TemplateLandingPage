namespace OnePortal.Contract.Services.V1.VirtualFit.Payments;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetPaymentConfigQuery() : IQuery<VfitPaymentConfigView>;

public sealed record GetPaymentsQuery(VfitPaymentFilter Filter) : IQuery<VfitPage<VfitPaymentView>>;

public sealed record VfitPaymentFilter(string? Search, string? Status, string? Channel, int Page, int PageSize);
