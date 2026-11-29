namespace OnePortal.Persistence.Configurations.Tenancy;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Tenancy;

public sealed class TenantAuditEventConfiguration : IEntityTypeConfiguration<TenantAuditEvent>
{
    public void Configure(EntityTypeBuilder<TenantAuditEvent> builder)
    {
        builder.ToTable("TenantAuditEvents", "platform");
        builder.Property(row => row.TenantKey).HasMaxLength(63);
        builder.Property(row => row.Action).HasMaxLength(48);
        builder.Property(row => row.AppKey).HasMaxLength(63);
        builder.Property(row => row.PreviousValue).HasMaxLength(240);
        builder.Property(row => row.NewValue).HasMaxLength(240);
        builder.HasIndex(row => new { row.OccurredAtUtc, row.Id });
        builder.HasIndex(row => new { row.TenantKey, row.OccurredAtUtc, row.Id });
        builder.HasIndex(row => new { row.Action, row.OccurredAtUtc, row.Id });
    }
}
