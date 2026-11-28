namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitProductImage : TenantEntity<Guid>
{
    public VfitProductImage() => Id = Guid.NewGuid();

    public Guid ProductId { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
}
