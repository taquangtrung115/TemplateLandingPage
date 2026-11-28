namespace OnePortal.Contract.Services.V1.VirtualFit;

public sealed record VfitPage<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record VfitQueueFilter(string? Search, string? Status, int Page, int PageSize);
