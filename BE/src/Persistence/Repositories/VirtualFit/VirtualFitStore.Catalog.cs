namespace OnePortal.Persistence.Repositories.VirtualFit;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;
using OnePortal.Domain.Entities.VirtualFit;

public sealed partial class VirtualFitStore
{
    #region Catalog queries
    public async Task<Result<IReadOnlyList<VfitCategoryView>>> GetCategoriesAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        if (includeInactive && !IsAdmin) return Forbidden<IReadOnlyList<VfitCategoryView>>();
        var rows = await database.VfitCategories.AsNoTracking().Where(row => includeInactive || row.IsActive)
            .OrderBy(row => row.SortOrder).ThenBy(row => row.Id)
            .Select(row => new VfitCategoryView(row.Id, row.Slug, row.Name, row.Description, row.ImageUrl, row.SortOrder, row.IsActive, row.Revision))
            .ToArrayAsync(cancellationToken);
        return Result.Success<IReadOnlyList<VfitCategoryView>>(rows);
    }

    public async Task<Result<VfitPage<VfitProductView>>> GetProductsAsync(VfitProductFilter filter, CancellationToken cancellationToken)
    {
        if (filter.IncludeInactive && !IsAdmin) return Forbidden<VfitPage<VfitProductView>>();
        if (!Fits(filter.Search, 120) || filter.MinPrice < 0 || filter.MaxPrice < filter.MinPrice)
            return Invalid<VfitPage<VfitProductView>>("Bộ lọc sản phẩm chưa hợp lệ.");

        var products = from product in database.VfitProducts.AsNoTracking()
                       join category in database.VfitCategories.AsNoTracking() on product.CategoryId equals category.Id
                       where (filter.IncludeInactive || (category.IsActive && product.IsActive))
                          && (filter.CategorySlug == null || category.Slug == filter.CategorySlug)
                          && (filter.MinPrice == null || product.BasePrice >= filter.MinPrice)
                          && (filter.MaxPrice == null || product.BasePrice <= filter.MaxPrice)
                       select product;

        var skus = database.VfitProductVariantSkus.AsNoTracking();
        if (!filter.IncludeInactive) skus = skus.Where(row => row.IsActive);
        if (filter.InStockOnly || filter.Size is not null)
            products = products.Where(product => skus.Any(sku => sku.ProductId == product.Id
                && (filter.Size == null || sku.Size == filter.Size) && (!filter.InStockOnly || sku.StockQty > sku.ReservedQty)));
        if (Clean(filter.Search) is { } term)
        {
            var pattern = Pattern(term);
            products = products.Where(product => EF.Functions.ILike(product.Name, pattern, "\\") || EF.Functions.ILike(product.Code, pattern, "\\")
                || skus.Any(sku => sku.ProductId == product.Id && EF.Functions.ILike(sku.SkuCode, pattern, "\\")));
        }

        products = filter.Sort switch
        {
            "price-asc" => products.OrderBy(product => product.BasePrice).ThenBy(product => product.Id),
            "price-desc" => products.OrderByDescending(product => product.BasePrice).ThenBy(product => product.Id),
            "name" => products.OrderBy(product => product.Name).ThenBy(product => product.Id),
            _ => products.OrderBy(product => product.SortOrder).ThenBy(product => product.Id)
        };
        var page = await PageAsync(products, filter.Page, filter.PageSize, cancellationToken);
        var ids = page.Rows.Select(row => row.Id).ToArray();
        var lookup = (await skus.Where(row => Enumerable.Contains(ids, row.ProductId)).OrderBy(row => row.SkuCode).ToArrayAsync(cancellationToken))
            .ToLookup(row => row.ProductId);
        return Page(page, product => ProductView(product, lookup[product.Id]));
    }

    public async Task<Result<VfitProductView>> GetProductAsync(string slug, CancellationToken cancellationToken)
    {
        var product = await database.VfitProducts.AsNoTracking().SingleOrDefaultAsync(row => row.Slug == slug && row.IsActive
            && database.VfitCategories.Any(category => category.Id == row.CategoryId && category.IsActive), cancellationToken);
        if (product is null) return Missing<VfitProductView>();
        var skus = await database.VfitProductVariantSkus.AsNoTracking().Where(row => row.ProductId == product.Id && row.IsActive)
            .OrderBy(row => row.SkuCode).ToArrayAsync(cancellationToken);
        return ProductView(product, skus);
    }
    #endregion

    #region Catalog commands
    public Task<Result<VfitCategoryView>> SaveCategoryAsync(Guid? id, VfitCategoryInput input, CancellationToken cancellationToken) =>
        WriteAsync<VfitCategoryView>(async () =>
        {
            if (!Slug(input.Slug) || !Required(input.Name, 140) || !Fits(input.Description, 4000) || !Image(input.ImageUrl))
                return Invalid<VfitCategoryView>("Kiểm tra tên, slug và ảnh danh mục.");
            var row = id is null ? Own(new VfitCategory()) : await database.VfitCategories.SingleOrDefaultAsync(category => category.Id == id, cancellationToken);
            if (row is null) return Missing<VfitCategoryView>();
            if (id is not null)
            {
                if (row.Revision != input.ExpectedRevision) return Conflict<VfitCategoryView>();
                if (!input.IsActive && await HasActiveProductsAsync(row.Id, cancellationToken))
                    return Conflict<VfitCategoryView>("Hãy ngừng bán các sản phẩm trong danh mục trước.");
                row.Revision++;
            }
            row.Slug = input.Slug;
            row.Name = input.Name.Trim();
            row.Description = Clean(input.Description) ?? "";
            row.ImageUrl = Clean(input.ImageUrl) ?? "";
            row.SortOrder = input.SortOrder;
            row.IsActive = input.IsActive;
            if (id is null) database.VfitCategories.Add(row);
            return new VfitCategoryView(row.Id, row.Slug, row.Name, row.Description, row.ImageUrl, row.SortOrder, row.IsActive, row.Revision);
        }, cancellationToken);

    public Task<Result<bool>> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken) =>
        WriteAsync<bool>(async () =>
        {
            var row = await database.VfitCategories.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (row is null) return Missing<bool>();
            if (!row.IsActive) return true;
            if (await HasActiveProductsAsync(id, cancellationToken))
                return Conflict<bool>("Hãy ngừng bán các sản phẩm trong danh mục trước.");
            row.IsActive = false;
            row.Revision++;
            return true;
        }, cancellationToken);

    public Task<Result<VfitProductView>> SaveProductAsync(Guid? id, VfitProductInput input, CancellationToken cancellationToken) =>
        WriteAsync<VfitProductView>(async () =>
        {
            if (!Slug(input.Slug) || !ProductCode(input.Code, 40) || !Required(input.Name, 140) || !Price(input.BasePrice) || input.BasePrice <= 0
                || input.CompareAtPrice is { } compare && (!Price(compare) || compare < input.BasePrice)
                || !Fits(input.Summary, 600) || !Fits(input.Description, 10_000) || !Required(input.ThumbnailUrl, 2048) || !Image(input.ThumbnailUrl)
                || input.Gallery is { } gallery && (gallery.Count > 12 || gallery.Any(url => !Required(url, 2048) || !Image(url)))
                || !Percent(input.TryOnGarmentX) || !Percent(input.TryOnGarmentY) || !Percent(input.TryOnModelX))
                return Invalid<VfitProductView>("Kiểm tra mã, mô tả, giá, hình ảnh và tọa độ thử đồ.");
            if (!await database.VfitCategories.AsNoTracking().AnyAsync(category => category.Id == input.CategoryId && (!input.IsActive || category.IsActive), cancellationToken))
                return Invalid<VfitProductView>("Danh mục không khả dụng.");

            var row = id is null ? Own(new VfitProduct()) : await database.VfitProducts.SingleOrDefaultAsync(product => product.Id == id, cancellationToken);
            if (row is null) return Missing<VfitProductView>();
            if (id is not null && row.Revision != input.ExpectedRevision) return Conflict<VfitProductView>();
            var imageIds = (input.Gallery ?? []).Append(input.ThumbnailUrl).Where(url => url.StartsWith("/virtualfit-image/", StringComparison.Ordinal))
                .Select(url => Guid.Parse(url["/virtualfit-image/".Length..])).Distinct().ToArray();
            if (imageIds.Length > 0 && await database.VfitProductImages.AsNoTracking().CountAsync(image => Enumerable.Contains(imageIds, image.Id) && image.ProductId == row.Id, cancellationToken) != imageIds.Length)
                return Invalid<VfitProductView>("Ảnh tải lên không thuộc sản phẩm này.");
            row.CategoryId = input.CategoryId;
            row.Code = input.Code;
            row.Slug = input.Slug;
            row.Name = input.Name.Trim();
            row.Summary = Clean(input.Summary) ?? "";
            row.Description = Clean(input.Description) ?? "";
            row.BasePrice = input.BasePrice;
            row.CompareAtPrice = input.CompareAtPrice;
            row.ThumbnailUrl = input.ThumbnailUrl;
            row.GalleryJson = Serialize(input.Gallery ?? []);
            row.TryOnEnabled = input.TryOnEnabled;
            row.TryOnGarmentX = input.TryOnGarmentX;
            row.TryOnGarmentY = input.TryOnGarmentY;
            row.TryOnModelX = input.TryOnModelX;
            row.SortOrder = input.SortOrder;
            row.IsFeatured = input.IsFeatured;
            row.IsActive = input.IsActive;
            if (id is null) database.VfitProducts.Add(row);
            else row.Revision++;
            var skus = id is null ? [] : await database.VfitProductVariantSkus.AsNoTracking().Where(sku => sku.ProductId == id)
                .OrderBy(sku => sku.SkuCode).ToArrayAsync(cancellationToken);
            return ProductView(row, skus);
        }, cancellationToken);

    public Task<Result<bool>> DeleteProductAsync(Guid id, CancellationToken cancellationToken) =>
        WriteAsync<bool>(async () =>
        {
            var row = await database.VfitProducts.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (row is null) return Missing<bool>();
            if (!row.IsActive) return true;
            row.IsActive = false;
            row.Revision++;
            return true;
        }, cancellationToken);

    public Task<Result<VfitProductView>> SaveSkusAsync(Guid id, VfitSkusInput input, CancellationToken cancellationToken) =>
        WriteAsync<VfitProductView>(async () =>
        {
            if (input.Skus is null || input.Skus.Count is < 1 or > 100 || input.Skus.Any(sku => sku is null ||
                !ProductCode(sku.SkuCode, 48) || !Sizes.Contains(sku.Size) || !Required(sku.ColorName, 50) || !Matches(sku.ColorHex, "^#[0-9a-fA-F]{6}$")
                || sku.ReorderPoint is < 0 or > MaxStock || sku.InitialStock is < 0 or > MaxStock || !Cost(sku.InitialCost)))
                return Invalid<VfitProductView>("Kiểm tra mã SKU, size, màu, tồn đầu kỳ và giá vốn.");
            if (input.Skus.Select(sku => sku.SkuCode).Distinct().Count() != input.Skus.Count
                || input.Skus.Select(sku => (sku.Size, sku.ColorName.Trim().ToUpperInvariant())).Distinct().Count() != input.Skus.Count
                || input.Skus.Where(sku => sku.Id.HasValue).GroupBy(sku => sku.Id).Any(group => group.Count() > 1)
                || input.Skus.GroupBy(sku => sku.ColorName.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Any(group => group.Select(sku => sku.ColorHex).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 1))
                return Invalid<VfitProductView>("SKU hoặc tổ hợp size và màu bị trùng, hoặc một màu có nhiều mã hex.");

            var product = await database.VfitProducts.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
            if (product is null) return Missing<VfitProductView>();
            if (product.Revision != input.ExpectedRevision) return Conflict<VfitProductView>();
            var existing = await database.VfitProductVariantSkus.Where(row => row.ProductId == id).ToDictionaryAsync(row => row.Id, cancellationToken);
            if (input.Skus.Any(sku => sku.Id.HasValue && !existing.ContainsKey(sku.Id.Value)))
                return Invalid<VfitProductView>("Có SKU không thuộc sản phẩm.");
            if (existing.Keys.Except(input.Skus.Where(row => row.Id.HasValue).Select(row => row.Id!.Value)).Any())
                return Invalid<VfitProductView>("Tắt SKU hiện có nếu muốn ngừng bán.");
            if (input.Skus.Any(inputSku => inputSku.Id is { } skuId && existing[skuId] is { } saved
                && (saved.SkuCode != inputSku.SkuCode || saved.Size != inputSku.Size || !string.Equals(saved.ColorName, inputSku.ColorName.Trim(), StringComparison.OrdinalIgnoreCase))))
                return Invalid<VfitProductView>("Tạo SKU mới khi đổi mã, size hoặc tên màu để giữ lịch sử kho.");

            var now = DateTime.UtcNow;
            foreach (var sku in input.Skus)
            {
                var row = sku.Id.HasValue ? existing[sku.Id.Value] : Own(new VfitProductVariantSku { ProductId = id });
                row.SkuCode = sku.SkuCode;
                row.Size = sku.Size;
                row.ColorName = sku.ColorName.Trim();
                row.ColorHex = sku.ColorHex;
                row.ReorderPoint = sku.ReorderPoint;
                row.IsActive = sku.IsActive;
                if (sku.Id.HasValue)
                {
                    row.Revision++;
                    continue;
                }
                row.AverageCost = sku.InitialCost;
                database.VfitProductVariantSkus.Add(row);
                existing.Add(row.Id, row);
                if (sku.InitialStock > 0)
                    Move(row, sku.InitialStock, 0, "Adjustment", "Manual", row.SkuCode, "Tồn đầu kỳ", now, actor.UserId, incrementRevision: false);
            }
            var active = existing.Values.Where(row => row.IsActive).ToArray();
            product.ColorsJson = Serialize(active.GroupBy(row => row.ColorName, StringComparer.OrdinalIgnoreCase)
                .Select(group => new VfitColor(group.Key, group.First().ColorHex)));
            product.SizesJson = Serialize(active.Select(row => row.Size).Distinct());
            product.Revision++;
            return ProductView(product, existing.Values.OrderBy(row => row.SkuCode));
        }, cancellationToken);
    #endregion

    #region Catalog mappings and image validation
    private Task<bool> HasActiveProductsAsync(Guid categoryId, CancellationToken cancellationToken) =>
        database.VfitProducts.AsNoTracking().AnyAsync(row => row.CategoryId == categoryId && row.IsActive, cancellationToken);
    private static bool Slug(string? value) => Required(value, 100) && Matches(value, "^[a-z0-9]+(?:-[a-z0-9]+)*$");
    private static bool ProductCode(string? value, int max) => Required(value, max) && Matches(value, "^[A-Z0-9]+(?:[-_][A-Z0-9]+)*$");
    private static bool Percent(decimal value) => value is >= 0 and <= 100;
    private static bool Https(string? url) => url is not null && Fits(url, 2048) && !url.Any(char.IsControl) && !url.Contains('\\')
        && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0;
    private static bool Image(string? url) => string.IsNullOrEmpty(url) || Https(url)
        || Matches(url, @"^/assets/virtualfit/[a-zA-Z0-9_-]+\.(png|jpe?g|webp)$")
        || (url.StartsWith("/virtualfit-image/", StringComparison.Ordinal) && Guid.TryParseExact(url["/virtualfit-image/".Length..], "D", out _));

    private static VfitProductView ProductView(VfitProduct row, IEnumerable<VfitProductVariantSku> skus) => new(
        row.Id, row.CategoryId, row.Code, row.Slug, row.Name, row.Summary, row.Description, row.BasePrice, row.CompareAtPrice,
        row.ThumbnailUrl, Read<string>(row.GalleryJson), Read<VfitColor>(row.ColorsJson), Read<string>(row.SizesJson), row.TryOnEnabled,
        row.TryOnGarmentX, row.TryOnGarmentY, row.TryOnModelX, row.SortOrder, row.IsFeatured, row.IsActive, row.Revision,
        skus.Select(sku => new VfitPublicSkuView(sku.Id, sku.SkuCode, sku.Size, sku.ColorName, sku.ColorHex, sku.AvailableQty, sku.IsActive)).ToArray());
    #endregion
}
