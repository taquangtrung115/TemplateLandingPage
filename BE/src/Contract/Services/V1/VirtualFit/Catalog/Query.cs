namespace OnePortal.Contract.Services.V1.VirtualFit.Catalog;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetCategoriesQuery(bool IncludeInactive) : IQuery<IReadOnlyList<VfitCategoryView>>;

public sealed record GetProductsQuery(VfitProductFilter Filter) : IQuery<VfitPage<VfitProductView>>;

public sealed record GetProductQuery(string Slug) : IQuery<VfitProductView>;

public sealed record GetProductImageQuery(Guid Id) : IQuery<VfitImageFile>;
public sealed record ListProductImagesQuery(Guid ProductId) : IQuery<IReadOnlyList<VfitProductImageView>>;

public sealed record VfitProductFilter(string? CategorySlug, string? Search, bool InStockOnly, string? Sort, int Page, int PageSize,
    string? Size = null, decimal? MinPrice = null, decimal? MaxPrice = null, bool IncludeInactive = false);
