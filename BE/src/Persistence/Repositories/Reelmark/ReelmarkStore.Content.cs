namespace OnePortal.Persistence.Repositories.Reelmark;

using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Reelmark.Content;
using OnePortal.Domain.Entities.Reelmark;
using OnePortal.Domain.Entities.Tenancy;

public sealed partial class ReelmarkStore
{
    private static readonly JsonSerializerOptions ContentJson = new(JsonSerializerDefaults.Web);
    private static readonly Error ContentMissing = new("Reelmark.NotFound", "Không tìm thấy nội dung Reelmark.");
    private static readonly Error ContentDenied = new("Reelmark.Forbidden", "Bạn chưa có quyền quản trị Reelmark.");
    private static readonly Error ContentConflict = new("Reelmark.Conflict", "Nội dung đã thay đổi. Tải lại trước khi lưu.");

    #region Queries
    public async Task<Result<ReelmarkContentView>> GetContentAsync(bool admin, CancellationToken cancellationToken)
    {
        if (database.CurrentTenantId == Guid.Empty || database.CurrentAppKey != TenantDefaults.ReelmarkKey)
            return Result.Failure<ReelmarkContentView>(ContentMissing);
        if (admin && actor.Role != "Admin") return Result.Failure<ReelmarkContentView>(ContentDenied);

        var row = await database.ReelmarkContents.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        return row is null ? Result.Failure<ReelmarkContentView>(ContentMissing) : Result.Success(ToContentView(row, admin));
    }
    #endregion

    #region Commands
    public async Task<Result<ReelmarkContentView>> SaveContentAsync(SaveReelmarkContentCommand request, CancellationToken cancellationToken)
    {
        if (database.CurrentTenantId == Guid.Empty || database.CurrentAppKey != TenantDefaults.ReelmarkKey || actor.Role != "Admin")
            return Result.Failure<ReelmarkContentView>(ContentDenied);

        var row = await database.ReelmarkContents.SingleOrDefaultAsync(cancellationToken);
        if (row is null) return Result.Failure<ReelmarkContentView>(ContentMissing);
        if (row.Revision != request.ExpectedRevision) return Result.Failure<ReelmarkContentView>(ContentConflict);

        var currentImages = ReadProductImages(row.ProductImagesJson);
        var changedProducts = request.ProductImages.Where(entry => currentImages.GetValueOrDefault(entry.Key) != entry.Value)
            .Select(entry => entry.Key).ToArray();
        if (changedProducts.Length > 0 && await VisibleProducts().CountAsync(product => Enumerable.Contains(changedProducts, product.Id), cancellationToken) != changedProducts.Length)
            return Result.Failure<ReelmarkContentView>(new Error("Reelmark.InvalidProduct", "Chỉ có thể đổi ảnh cho sản phẩm đang hoạt động trong Quoting của workspace này."));

        row.RecipesJson = JsonSerializer.Serialize(request.Recipes, ContentJson);
        row.PartnersJson = JsonSerializer.Serialize(request.Partners, ContentJson);
        row.ProductImagesJson = JsonSerializer.Serialize(request.ProductImages, ContentJson);
        if (request.ContactChannels is { } channels)
        {
            row.ZaloUrl = string.IsNullOrWhiteSpace(channels.ZaloUrl) ? null : channels.ZaloUrl.Trim();
            row.ZaloQrImageUrl = string.IsNullOrWhiteSpace(channels.ZaloQrImageUrl) ? null : channels.ZaloQrImageUrl.Trim();
            row.FacebookUrl = string.IsNullOrWhiteSpace(channels.FacebookUrl) ? null : channels.FacebookUrl.Trim();
        }
        row.Revision++;
        try { await database.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return Result.Failure<ReelmarkContentView>(ContentConflict); }

        return Result.Success(ToContentView(row, true));
    }
    #endregion

    private static Dictionary<Guid, string> ReadProductImages(string? json) => json is null ? []
        : JsonSerializer.Deserialize<Dictionary<Guid, string>>(json, ContentJson) ?? [];

    private static ReelmarkContentView ToContentView(ReelmarkContent row, bool admin) => new(
        JsonSerializer.Deserialize<RecipeContent[]>(row.RecipesJson, ContentJson) ?? [],
        JsonSerializer.Deserialize<PartnerContent[]>(row.PartnersJson, ContentJson) ?? [],
        admin ? ReadProductImages(row.ProductImagesJson) : null, row.Revision,
        new ReelmarkContactChannelsDto(row.ZaloUrl, row.ZaloQrImageUrl, row.FacebookUrl));
}
