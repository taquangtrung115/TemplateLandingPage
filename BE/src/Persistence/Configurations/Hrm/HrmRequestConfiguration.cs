namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmRequestConfiguration : IEntityTypeConfiguration<HrmRequest>
{
    public void Configure(EntityTypeBuilder<HrmRequest> builder)
    {
        builder.ToTable("Requests", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.Kind, row.Status, row.StartDate });
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId, row.StartDate });
        builder.HasIndex(row => new { row.TenantId, row.VehicleId, row.Status, row.StartDate });
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmVehicle>().WithMany().HasForeignKey(row => row.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmBenefitPolicy>().WithMany().HasForeignKey(row => row.BenefitPolicyId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.BenefitType).HasMaxLength(40);
        builder.Property(row => row.PayoutMode).HasMaxLength(20);
        builder.Property(row => row.ApprovedAmount).HasPrecision(18, 2);
        builder.Property(row => row.InsuranceReferenceSalary).HasPrecision(18, 2);
        builder.Property(row => row.Kind).HasMaxLength(40);
        builder.Property(row => row.LeaveType).HasMaxLength(20);
        builder.Property(row => row.Subject).HasMaxLength(160);
        builder.Property(row => row.Note).HasMaxLength(1000);
        builder.Property(row => row.Quantity).HasPrecision(18, 2);
        builder.Property(row => row.Status).HasMaxLength(40);
        builder.Property(row => row.ReviewNote).HasMaxLength(1000);
        builder.HasIndex(row => new { row.TenantId, row.PendingApproverUserId, row.Status });
        builder.HasIndex(row => new { row.TenantId, row.Status, row.ApprovalDueAtUtc })
            .HasFilter("\"ApprovalDueAtUtc\" IS NOT NULL");
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
