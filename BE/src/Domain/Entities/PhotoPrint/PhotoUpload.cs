namespace OnePortal.Domain.Entities.PhotoPrint;

using OnePortal.Domain.Abstractions;

public sealed class PhotoUpload : TenantEntity<Guid>
{
    public PhotoUpload() => Id = Guid.NewGuid();
    public string FileName { get; set; } = "";
    public int WidthPx { get; set; }
    public int HeightPx { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
