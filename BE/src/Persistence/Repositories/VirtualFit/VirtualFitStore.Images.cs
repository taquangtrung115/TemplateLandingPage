namespace OnePortal.Persistence.Repositories.VirtualFit;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;
using OnePortal.Domain.Entities.VirtualFit;

public sealed partial class VirtualFitStore
{
    public async Task<Result<VfitImageView>> UploadProductImageAsync(Guid productId, Stream content, long length, CancellationToken cancellationToken)
    {
        if (!IsAdmin) return Forbidden<VfitImageView>();
        if (length is < 12 or > 5 * 1024 * 1024) return Invalid<VfitImageView>("Chọn ảnh PNG, JPEG hoặc WebP tối đa 5 MB.");
        var bytes = new byte[(int)length];
        try { await content.ReadExactlyAsync(bytes, cancellationToken); }
        catch (EndOfStreamException) { return Invalid<VfitImageView>("Tệp ảnh không đầy đủ."); }
        var mime = ImageType(bytes);
        if (mime is null) return Invalid<VfitImageView>("Định dạng ảnh không được hỗ trợ.");
        return await WriteAsync<VfitImageView>(async () =>
        {
            if (!await database.VfitProducts.AsNoTracking().AnyAsync(row => row.Id == productId, cancellationToken)) return Missing<VfitImageView>();
            if (await database.VfitProductImages.AsNoTracking().CountAsync(row => row.ProductId == productId, cancellationToken) >= 24)
                return Conflict<VfitImageView>("Sản phẩm đã đạt giới hạn 24 ảnh tải lên.");
            var image = Own(new VfitProductImage { ProductId = productId, ContentType = mime, Content = bytes });
            database.VfitProductImages.Add(image);
            return new VfitImageView($"/virtualfit-image/{image.Id:D}");
        }, cancellationToken);
    }

    public async Task<Result<VfitImageFile>> GetProductImageAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await database.VfitProductImages.AsNoTracking().Where(image => image.Id == id)
            .Select(image => new VfitImageFile(image.Content, image.ContentType)).SingleOrDefaultAsync(cancellationToken);
        // Historical bills and orders can still show their product snapshots after a product is retired.
        return row is null ? Missing<VfitImageFile>() : row;
    }

    private static string? ImageType(ReadOnlySpan<byte> bytes)
    {
        if (bytes[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "image/png";
        if (bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255) return "image/jpeg";
        return bytes[..4].SequenceEqual("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8) ? "image/webp" : null;
    }
}
