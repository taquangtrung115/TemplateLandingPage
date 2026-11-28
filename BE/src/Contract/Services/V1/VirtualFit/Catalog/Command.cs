namespace OnePortal.Contract.Services.V1.VirtualFit.Catalog;

using OnePortal.Contract.Abstractions.Message;

public sealed record SaveCategoryCommand(Guid? Id, VfitCategoryInput Input) : ICommand<VfitCategoryView>;

public sealed record DeleteCategoryCommand(Guid Id) : ICommand<bool>;

public sealed record SaveProductCommand(Guid? Id, VfitProductInput Input) : ICommand<VfitProductView>;

public sealed record DeleteProductCommand(Guid Id) : ICommand<bool>;

public sealed record SaveSkusCommand(Guid Id, VfitSkusInput Input) : ICommand<VfitProductView>;

public sealed record UploadProductImageCommand(Guid ProductId, Stream Content, long Length) : ICommand<VfitImageView>;
public sealed record DeleteProductImageCommand(Guid ProductId, Guid ImageId) : ICommand<bool>;

public sealed record VfitCategoryInput(string Slug, string Name, string? Description, string? ImageUrl, int SortOrder, bool IsActive, int? ExpectedRevision);
public sealed record VfitColor(string Name, string Hex);
public sealed record VfitProductInput(Guid CategoryId, string Code, string Slug, string Name, string? Summary, string? Description,
    decimal BasePrice, decimal? CompareAtPrice, string ThumbnailUrl, IReadOnlyList<string>? Gallery, bool TryOnEnabled, decimal TryOnGarmentX,
    decimal TryOnGarmentY, decimal TryOnModelX, int SortOrder, bool IsFeatured, bool IsActive, int? ExpectedRevision);
public sealed record VfitSkuInput(Guid? Id, string SkuCode, string Size, string ColorName, string ColorHex, int InitialStock,
    int ReorderPoint, decimal InitialCost, bool IsActive);
public sealed record VfitSkusInput(int ExpectedRevision, IReadOnlyList<VfitSkuInput> Skus);
