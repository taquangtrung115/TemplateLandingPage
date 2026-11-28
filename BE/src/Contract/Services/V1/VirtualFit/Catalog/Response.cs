namespace OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed record VfitCategoryView(Guid Id, string Slug, string Name, string Description, string ImageUrl, int SortOrder, bool IsActive, int Revision);
public sealed record VfitPublicSkuView(Guid Id, string SkuCode, string Size, string ColorName, string ColorHex, int AvailableQty, bool IsActive);
public sealed record VfitProductView(Guid Id, Guid CategoryId, string Code, string Slug, string Name, string Summary, string Description,
    decimal BasePrice, decimal? CompareAtPrice, string ThumbnailUrl, IReadOnlyList<string> Gallery, IReadOnlyList<VfitColor> Colors,
    IReadOnlyList<string> Sizes, bool TryOnEnabled, decimal TryOnGarmentX, decimal TryOnGarmentY, decimal TryOnModelX, int SortOrder,
    bool IsFeatured, bool IsActive, int Revision, IReadOnlyList<VfitPublicSkuView> VariantSkus);
public sealed record VfitImageView(string Url);
public sealed record VfitImageFile(byte[] Content, string ContentType);
public sealed record VfitProductImageView(Guid Id, string Url);
