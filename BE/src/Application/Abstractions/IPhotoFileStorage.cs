namespace OnePortal.Application.Abstractions;

using OnePortal.Contract.Services.V1.PhotoPrint.Uploads;

public interface IPhotoFileStorage
{
    (int Width, int Height)? Inspect(Stream content);
    Task<bool> ExistsAsync(Guid tenantId, string fileName, CancellationToken cancellationToken);
    Task SaveAsync(Guid tenantId, string fileName, string contentType, Stream content, long length, CancellationToken cancellationToken);
    Task<PhotoDownloadResponse?> OpenAsync(Guid tenantId, string fileName, string contentType, CancellationToken cancellationToken);
}
