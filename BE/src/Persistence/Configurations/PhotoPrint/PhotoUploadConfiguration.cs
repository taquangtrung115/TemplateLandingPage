namespace OnePortal.Persistence.Configurations.PhotoPrint;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.PhotoPrint;

public sealed class PhotoUploadConfiguration : IEntityTypeConfiguration<PhotoUpload>
{
    public void Configure(EntityTypeBuilder<PhotoUpload> builder)
    {
        builder.ToTable("Uploads", "photo");
        builder.Property(row => row.FileName).HasMaxLength(48);
        builder.HasIndex(row => new { row.TenantId, row.FileName }).IsUnique();
    }
}
