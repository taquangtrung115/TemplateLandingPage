namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitProduct : TenantEntity<Guid>
{
    public VfitProduct() => Id = Guid.NewGuid();

    public Guid CategoryId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public string ThumbnailUrl { get; set; } = string.Empty;
    public string GalleryJson { get; set; } = "[]";
    public string ColorsJson { get; set; } = "[]";
    public string SizesJson { get; set; } = "[]";
    public bool TryOnEnabled { get; set; }
    public decimal TryOnGarmentX { get; set; }
    public decimal TryOnGarmentY { get; set; }
    public decimal TryOnModelX { get; set; }
    public int SortOrder { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public int Revision { get; set; } = 1;
}
