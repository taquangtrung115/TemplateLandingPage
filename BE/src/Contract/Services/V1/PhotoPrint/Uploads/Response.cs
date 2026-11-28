namespace OnePortal.Contract.Services.V1.PhotoPrint.Uploads;

public sealed record UploadedPhotoResponse(string FileUrl, string ThumbnailUrl, string? TenantFileUrl = null);

public sealed record PhotoDownloadResponse(Stream Content, string ContentType, IDisposable? Owner = null);
