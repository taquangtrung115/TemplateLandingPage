namespace OnePortal.Persistence.Configurations.Restaurant;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Restaurant;

public sealed class StockDocumentConfiguration : IEntityTypeConfiguration<StockDocument>
{
    public void Configure(EntityTypeBuilder<StockDocument> builder)
    {
        builder.ToTable("StockDocuments", "restaurant");
        builder.HasIndex(row => new { row.TenantId, row.RequestId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.ReversesId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.CreatedAtUtc });
        builder.Property(row => row.RequestHash).HasMaxLength(64);
        builder.Property(row => row.Reference).HasMaxLength(80);
        builder.Property(row => row.Note).HasMaxLength(400);
        builder.HasOne<DiningTable>().WithMany().HasForeignKey(row => row.DiningTableId).OnDelete(DeleteBehavior.Restrict);
    }
}
