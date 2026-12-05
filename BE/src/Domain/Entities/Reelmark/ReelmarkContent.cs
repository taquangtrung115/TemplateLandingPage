namespace OnePortal.Domain.Entities.Reelmark;

using OnePortal.Domain.Abstractions;

public sealed class ReelmarkContent : TenantEntity<Guid>
{
    public ReelmarkContent() => Id = Guid.NewGuid();

    public string RecipesJson { get; set; } = "[]";
    public string PartnersJson { get; set; } = "[]";
    public string ProductImagesJson { get; set; } = "{}";
    public int Revision { get; set; } = 1;
}
