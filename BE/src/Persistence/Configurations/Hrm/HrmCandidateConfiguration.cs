namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmCandidateConfiguration : IEntityTypeConfiguration<HrmCandidate>
{
    public void Configure(EntityTypeBuilder<HrmCandidate> builder)
    {
        builder.ToTable("Candidates", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.JobId, row.Email }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.Stage, row.CreatedAtUtc });
        builder.HasOne<HrmJobPosting>().WithMany().HasForeignKey(row => row.JobId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.FullName).HasMaxLength(160);
        builder.Property(row => row.Email).HasMaxLength(254);
        builder.Property(row => row.Phone).HasMaxLength(40);
        builder.Property(row => row.ResumeUrl).HasMaxLength(1000);
        builder.Property(row => row.CoverLetter).HasMaxLength(4000);
        builder.Property(row => row.Stage).HasMaxLength(40);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
