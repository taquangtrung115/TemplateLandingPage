namespace OnePortal.Persistence.Repositories.Reelmark;

using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Reelmark.Catalog;
using OnePortal.Contract.Services.V1.Reelmark.Content;
using OnePortal.Contract.Services.V1.Reelmark.Inquiries;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Domain.Entities.Reelmark;
using OnePortal.Domain.Entities.Tenancy;

public sealed partial class ReelmarkStore(ApplicationDbContext database, IRequestActor actor, TimeProvider time) : IReelmarkStore
{
    private const int InquiryPageSize = 30;
    private const int ProductPageSize = 100;

    #region Catalog queries
    public async Task<Result<ReelmarkProductPage>> GetProductsAsync(int page, CancellationToken cancellationToken)
    {
        if (database.CurrentTenantId == Guid.Empty || database.CurrentAppKey != TenantDefaults.ReelmarkKey)
            return Result.Failure<ReelmarkProductPage>(new Error("Reelmark.NotFound", "Workspace chưa bật Reelmark."));
        if (page is < 1 or > 10_000)
            return Result.Failure<ReelmarkProductPage>(new Error("Reelmark.InvalidPage", "Số trang không hợp lệ."));

        var items = await VisibleProducts().OrderBy(row => row.Group == null ? int.MaxValue : row.Group.SortOrder)
            .ThenBy(row => row.Code).ThenBy(row => row.Id).Skip((page - 1) * ProductPageSize).Take(ProductPageSize + 1)
            .Select(row => new ReelmarkProductView(row.Id, row.Code, row.Name, row.Description, row.Unit, row.ImageUrl,
                row.GroupId, row.Group == null ? row.Category : row.Group.Name)).ToListAsync(cancellationToken);
        if (items.Count == 0) return Result.Success(new ReelmarkProductPage([], false));
        var imageJson = await database.ReelmarkContents.AsNoTracking().Select(row => row.ProductImagesJson).SingleOrDefaultAsync(cancellationToken);
        var customImages = ReadProductImages(imageJson);
        var pageItems = items.Take(ProductPageSize).Select(row => customImages.TryGetValue(row.Id, out var image)
            ? row with { ImageUrl = image, UsesCustomImage = true } : row).ToArray();
        return Result.Success(new ReelmarkProductPage(pageItems, items.Count > ProductPageSize));
    }

    private IQueryable<QuotingProduct> VisibleProducts()
    {
        var tenantId = database.CurrentTenantId;
        var activeQuoting = database.TenantApplications.IgnoreQueryFilters().AsNoTracking().Where(row => row.TenantId == tenantId
            && row.AppKey == "quoting" && row.IsEnabled && row.ProvisioningStatus == "Ready");
        // Replace the Quoting-only app filter with an explicit tenant boundary for the storefront projection.
        return database.QuotingProducts.IgnoreQueryFilters().AsNoTracking().Where(row => row.TenantId == tenantId
            && row.IsActive && !row.IsDeleted && (row.GroupId == null || row.Group != null && row.Group.TenantId == tenantId && row.Group.IsActive && !row.Group.IsDeleted)
            && activeQuoting.Any());
    }
    #endregion

    #region Inquiry queries
    public async Task<Result<InquiryPage>> GetInquiriesAsync(int page, CancellationToken cancellationToken, string? status = null)
    {
        if (database.CurrentTenantId == Guid.Empty || database.CurrentAppKey != TenantDefaults.ReelmarkKey || actor.Role != "Admin")
            return Result.Failure<InquiryPage>(new Error("Reelmark.Forbidden", "Bạn chưa có quyền xem yêu cầu liên hệ."));
        if (page is < 1 or > 10_000)
            return Result.Failure<InquiryPage>(new Error("Reelmark.InvalidPage", "Số trang không hợp lệ."));

        var items = await database.ReelmarkInquiries.AsNoTracking().Where(i => status == null || i.Status == status).OrderByDescending(row => row.CreatedAtUtc).ThenByDescending(row => row.Id)
            .Skip((page - 1) * InquiryPageSize).Take(InquiryPageSize + 1)
            .Select(row => new InquiryView(row.Id, row.Name, row.Email, row.Phone, row.Company, row.Need,
                row.ProductId, row.ProductName, row.Message, row.CreatedAtUtc, row.Status, row.Revision,
                database.Users.Where(u => u.Id == row.AssigneeId).Select(u => u.FullName).FirstOrDefault(),
                row.AssigneeId == actor.UserId, row.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
        return Result.Success(new InquiryPage(items.Take(InquiryPageSize).ToArray(), items.Count > InquiryPageSize));
    }
    #endregion

    #region Inquiry commands
    public async Task<Result<InquiryReceipt>> SetInquiryStatusAsync(SetInquiryStatusCommand request, CancellationToken ct)
    {
        if (database.CurrentAppKey != TenantDefaults.ReelmarkKey || actor.Role != "Admin" || actor.UserId is not Guid userId)
            return Result.Failure<InquiryReceipt>(new Error("Reelmark.Forbidden", "Bạn chưa có quyền xử lý yêu cầu."));
        var row = await database.ReelmarkInquiries.SingleOrDefaultAsync(item => item.Id == request.Id, ct);
        if (row is null) return Result.Failure<InquiryReceipt>(new Error("Reelmark.NotFound", "Không tìm thấy yêu cầu."));
        var conflict = new Error("Reelmark.Conflict", "Yêu cầu đã thay đổi hoặc có người phụ trách. Hãy tải lại danh sách.");
        if (row.Revision != request.ExpectedRevision || (row.Status, request.Status) is not
            (("New", "InProgress") or ("InProgress", "Closed") or ("InProgress", "New") or ("Closed", "New"))
            || row.Status == "InProgress" && row.AssigneeId != userId)
            return Result.Failure<InquiryReceipt>(conflict);
        row.Status = request.Status;
        row.AssigneeId = request.Status == "New" ? null : userId;
        row.UpdatedAtUtc = time.GetUtcNow().UtcDateTime;
        row.Revision++;
        try { await database.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Result.Failure<InquiryReceipt>(conflict); }
        return Result.Success(new InquiryReceipt(row.Id));
    }

    public Task<Result<InquiryReceipt>> CreateInquiryAsync(CreateInquiryCommand command, CancellationToken cancellationToken) =>
        database.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            if (database.CurrentTenantId == Guid.Empty || database.CurrentAppKey != TenantDefaults.ReelmarkKey)
                return Result.Failure<InquiryReceipt>(new Error("Reelmark.NotFound", "Workspace chưa bật Reelmark."));

            database.ChangeTracker.Clear();
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            // Match the provisioning lock so an in-flight form cannot write after the app has been removed.
            var lockKey = $"{database.CurrentTenantId}:{TenantDefaults.ReelmarkKey}";
            await database.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))", cancellationToken);
            if (!await database.TenantApplications.AsNoTracking().AnyAsync(row => row.AppKey == TenantDefaults.ReelmarkKey
                && row.IsEnabled && row.ProvisioningStatus == "Ready", cancellationToken))
                return Result.Failure<InquiryReceipt>(new Error("Reelmark.NotFound", "Workspace chưa bật Reelmark."));

            var inquiry = new ReelmarkInquiry
            {
                RequestId = command.RequestId,
                Name = command.Name!.Trim(),
                Email = command.Email!.Trim(),
                Phone = command.Phone?.Trim() ?? string.Empty,
                Company = command.Company?.Trim() ?? string.Empty,
                Need = command.Need!,
                ProductId = command.ProductId,
                Message = command.Message?.Trim() ?? string.Empty,
                CreatedAtUtc = time.GetUtcNow().UtcDateTime
            };
            var existing = await database.ReelmarkInquiries.AsNoTracking().SingleOrDefaultAsync(row => row.RequestId == command.RequestId, cancellationToken);
            if (existing is not null)
            {
                return existing.Name == inquiry.Name && existing.Email == inquiry.Email && existing.Phone == inquiry.Phone
                    && existing.Company == inquiry.Company && existing.Need == inquiry.Need && existing.ProductId == inquiry.ProductId && existing.Message == inquiry.Message
                    ? Result.Success(new InquiryReceipt(existing.Id))
                    : Result.Failure<InquiryReceipt>(new Error("Reelmark.Conflict", "Mã gửi đã được sử dụng cho một yêu cầu khác."));
            }

            if (inquiry.Need is not ("products" or "franchise" or "distribution" or "market-development" or "chain-operations" or "other"))
            {
                var partnerJson = await database.ReelmarkContents.AsNoTracking().Select(row => row.PartnersJson).SingleOrDefaultAsync(cancellationToken);
                if (partnerJson is null || JsonSerializer.Deserialize<PartnerContent[]>(partnerJson, ContentJson)?.Any(partner => partner.Key == inquiry.Need) != true)
                    return Result.Failure<InquiryReceipt>(new Error("Reelmark.InvalidNeed", "Nhu cầu tư vấn không còn khả dụng."));
            }

            if (inquiry.ProductId is Guid productId)
            {
                inquiry.ProductName = await VisibleProducts().Where(row => row.Id == productId).Select(row => row.Name).SingleOrDefaultAsync(cancellationToken);
                if (inquiry.ProductName is null)
                    return Result.Failure<InquiryReceipt>(new Error("Reelmark.InvalidProduct", "Sản phẩm này hiện không có trong danh mục."));
            }

            database.ReelmarkInquiries.Add(inquiry);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result.Success(new InquiryReceipt(inquiry.Id));
        });
    #endregion
}
