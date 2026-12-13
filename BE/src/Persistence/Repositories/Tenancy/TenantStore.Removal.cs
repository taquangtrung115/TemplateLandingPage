namespace OnePortal.Persistence.Repositories.Tenancy;

using Microsoft.EntityFrameworkCore;
using OnePortal.Application.UseCases.V1.Tenancy.Helpers;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Tenancy;
using OnePortal.Domain.Abstractions;
using OnePortal.Domain.Entities.Tenancy;

public sealed partial class TenantStore
{
    #region Removal commands
    public Task<Result<bool>> DeleteAsync(Guid tenantId, string confirmKey, bool force, CancellationToken cancellationToken) =>
        database.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            database.ChangeTracker.Clear();
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            await LockAllApplicationsAsync(database, tenantId, cancellationToken);
            var locked = await database.Tenants.FromSqlInterpolated($"SELECT * FROM platform.\"Tenants\" WHERE \"Id\" = {tenantId} FOR UPDATE")
                .AsNoTracking().ToListAsync(cancellationToken);
            var tenant = locked.SingleOrDefault();
            if (tenant is null) return Result.Failure<bool>(TenancyErrors.NotFound);
            if (!string.Equals(confirmKey?.Trim(), tenant.Key, StringComparison.OrdinalIgnoreCase)) return Result.Failure<bool>(TenancyErrors.InvalidConfirmation);
            var isDefault = tenantId == TenantDefaults.LandingId || tenantId == TenantDefaults.QuotingId
                || tenantId == TenantDefaults.PhotoPrintId || tenantId == TenantDefaults.VirtualFitId;
            if ((force || isDefault) && tenant.IsActive) return Result.Failure<bool>(TenancyErrors.LockBeforeDeletion);
            if (isDefault && !force) return Result.Failure<bool>(TenancyErrors.ConfirmPermanentDeletion);
            if (!force && (await ForTenant(database.Quotations, tenantId).AnyAsync(cancellationToken)
                || await ForTenant(database.PhotoOrders, tenantId).AnyAsync(cancellationToken)
                || await ForTenant(database.PhotoPaymentTransactions, tenantId).AnyAsync(cancellationToken)
                || await ForTenant(database.VfitOrders, tenantId).AnyAsync(row => !row.IsDemo, cancellationToken)
                || await ForTenant(database.VfitStockReceipts, tenantId).AnyAsync(row => row.CreatedByUserId != null, cancellationToken)
                || await ForTenant(database.RestaurantReservations, tenantId).AnyAsync(row => !row.IsDemo, cancellationToken)
                || await ForTenant(database.RestaurantStockDocuments, tenantId).AnyAsync(row => row.CreatedByUserId != null, cancellationToken)
                || await ForTenant(database.HrmEmployees, tenantId).AnyAsync(row => !row.IsDemo, cancellationToken)
                || await ForTenant(database.HrmPunches, tenantId).AnyAsync(row => row.Source != "Demo", cancellationToken)
                || await ForTenant(database.HrmPayrollPeriods, tenantId).AnyAsync(cancellationToken)
                || await ForTenant(database.HrmCandidates, tenantId).AnyAsync(cancellationToken)
                || await ForTenant(database.TravelBookings, tenantId).AnyAsync(cancellationToken)
                || await ForTenant(database.TravelTickets, tenantId).AnyAsync(cancellationToken)
                || await ForTenant(database.ReelmarkInquiries, tenantId).AnyAsync(cancellationToken)
                || await ForTenant(database.UserCustomizations, tenantId).AnyAsync(row => row.IsPublished || row.PublishedVersionId != null, cancellationToken)
                || await ForTenant(database.CustomizationVersions, tenantId).AnyAsync(row => row.PublishedAtUtc != null, cancellationToken)))
                return Result.Failure<bool>(TenancyErrors.HasBusinessData);

            foreach (var appKey in TenantDefaults.ApplicationKeys)
                await PurgeApplicationRowsAsync(tenantId, appKey, cancellationToken);
            await ForTenant(database.TenantWorkspaceMemberships, tenantId).ExecuteDeleteAsync(cancellationToken);
            await database.Tenants.Where(row => row.Id == tenantId).ExecuteDeleteAsync(cancellationToken);
            Audit(database, tenantId, tenant.Key, "WorkspaceDeleted", before: tenant.Name);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result.Success(true);
        });

    public Task<Result<TenantDto>> UninstallApplicationAsync(Guid tenantId, string appKey, bool purgeData, CancellationToken cancellationToken) =>
        database.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            database.ChangeTracker.Clear();
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            await LockApplicationAsync(database, tenantId, appKey, cancellationToken);
            var applications = ForTenant(database.TenantApplications, tenantId).Where(row => row.AppKey == appKey);
            var application = await applications.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
            if (application is null) return Result.Failure<TenantDto>(TenancyErrors.NotFound);
            if (purgeData)
                await PurgeApplicationRowsAsync(tenantId, appKey, cancellationToken);
            else
                await applications.ExecuteUpdateAsync(update => update.SetProperty(row => row.IsEnabled, false)
                    .SetProperty(row => row.AllowSelfRegistration, false), cancellationToken);

            var tenant = await DescribeAsync(tenantId, cancellationToken);
            if (purgeData || application.IsEnabled || application.AllowSelfRegistration)
                Audit(database, tenantId, tenant.Key, purgeData ? "ApplicationPurged" : "ApplicationDisabled", appKey,
                    before: AppAccess(application.IsEnabled, application.AllowSelfRegistration));
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result.Success(tenant);
        });
    #endregion

    #region Tenant-scoped purge
    private static IQueryable<TEntity> ForTenant<TEntity>(DbSet<TEntity> rows, Guid tenantId)
        where TEntity : class, ITenantEntity => rows.IgnoreQueryFilters().Where(row => row.TenantId == tenantId);

    private async Task PurgeApplicationRowsAsync(Guid tenantId, string appKey, CancellationToken cancellationToken)
    {
        switch (appKey)
        {
            case TenantDefaults.ReelmarkKey:
                await ForTenant(database.ReelmarkInquiries, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.ReelmarkContents, tenantId).ExecuteDeleteAsync(cancellationToken);
                break;
            case TenantDefaults.HrmKey:
                await ForTenant(database.HrmScheduleEvents, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmAnnouncements, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmInsuranceDeclarations, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmInsuranceProfiles, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmPayslips, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmPayrollPeriods, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmStatutoryRules, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmPerformanceReviews, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmReviewCycles, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmCandidates, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmJobPostings, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmRequests, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmBenefitPolicies, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmVehicles, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmLeavePolicies, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmLeaveBalances, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmTimesheets, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmAttendancePeriods, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmPunches, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmShiftAssignments, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmHolidays, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmShiftDefinitions, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmContractAddendums, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmLaborContracts, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmEmployeeDependents, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmEmployees, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmPositions, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmDepartments, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.HrmBranches, tenantId).ExecuteDeleteAsync(cancellationToken);
                break;
            case "restaurant":
                await ForTenant(database.RestaurantReservations, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.RestaurantStockDocuments, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.RestaurantRecipeLines, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.RestaurantMenuItems, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.RestaurantMenuCategories, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.RestaurantDiningTables, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.RestaurantIngredients, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.RestaurantProfiles, tenantId).ExecuteDeleteAsync(cancellationToken);
                break;
            case "travel":
                await ForTenant(database.TravelTickets, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.TravelPaymentReceipts, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.TravelPayments, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.TravelBookings, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.TravelGuideBlocks, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.TravelDepartures, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.TravelGuides, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.TravelTours, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.TravelSettings, tenantId).ExecuteDeleteAsync(cancellationToken);
                break;
            case "photoprint":
                await ForTenant(database.PhotoUploads, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.PhotoPaymentTransactions, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.PhotoOrderItems, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.PhotoOrders, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.PhotoDemos, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.PhotoProducts, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.PhotoCategories, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.PhotoSupportRequests, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.PhotoContactConfigs, tenantId).ExecuteDeleteAsync(cancellationToken);
                break;
            case "virtualfit":
                await ForTenant(database.VfitPaymentTransactions, tenantId).ExecuteDeleteAsync(cancellationToken);
                // Tenant-composite FK cascades remove bill, order and receipt lines with their parent.
                await ForTenant(database.VfitBills, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.VfitOrders, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.VfitStockReceipts, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.VfitInventoryLedger, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.VfitProductImages, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.VfitProductVariantSkus, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.VfitProducts, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.VfitCategories, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.VfitStorePaymentConfigs, tenantId).ExecuteDeleteAsync(cancellationToken);
                break;
            case "quoting":
                await ForTenant(database.QuotationHistories, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.QuotationItems, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.QuotationFiles, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.Quotations, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.QuotationTemplateVersions, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.QuotationTemplates, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.QuotingCustomers, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.QuotingProducts, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.QuotingProductGroups, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.QuotingSupportRequests, tenantId).ExecuteDeleteAsync(cancellationToken);
                break;
            case "landing":
                // Published drafts and navigation submenus can reference rows in the deletion set.
                await ForTenant(database.UserCustomizations, tenantId).Where(row => row.PublishedVersionId != null)
                    .ExecuteUpdateAsync(update => update.SetProperty(row => row.PublishedVersionId, (Guid?)null), cancellationToken);
                await ForTenant(database.NavigationMenus, tenantId).Where(row => row.ParentId != null)
                    .ExecuteUpdateAsync(update => update.SetProperty(row => row.ParentId, (Guid?)null), cancellationToken);
                await ForTenant(database.CustomizationSlugAliases, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.RsvpEntries, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.GuestbookEntries, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.CustomizationVersions, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.UserCustomizations, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.Products, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.NavigationMenus, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.Templates, tenantId).ExecuteDeleteAsync(cancellationToken);
                await ForTenant(database.Categories, tenantId).ExecuteDeleteAsync(cancellationToken);
                break;
        }
        await ForTenant(database.TenantMemberships, tenantId).Where(row => row.AppKey == appKey).ExecuteDeleteAsync(cancellationToken);
        await ForTenant(database.TenantSeedHistory, tenantId).Where(row => row.AppKey == appKey).ExecuteDeleteAsync(cancellationToken);
        await ForTenant(database.TenantApplications, tenantId).Where(row => row.AppKey == appKey).ExecuteDeleteAsync(cancellationToken);
    }
    #endregion
}
