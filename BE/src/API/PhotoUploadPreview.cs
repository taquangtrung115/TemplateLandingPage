namespace OnePortal.API;

using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using OnePortal.Application.Abstractions;

public sealed class PhotoUploadPreview(IDataProtectionProvider protection) : IPhotoUploadPreview
{
    private readonly ITimeLimitedDataProtector _protector =
        protection.CreateProtector("OnePortal.PhotoPrint.UploadPreview.v1").ToTimeLimitedDataProtector();

    public string Issue(Guid tenantId, string fileName) =>
        _protector.Protect(Payload(tenantId, fileName), TimeSpan.FromMinutes(30));

    public bool IsValid(Guid tenantId, string fileName, string token)
    {
        if (token.Length > 512) return false;
        try { return _protector.Unprotect(token) == Payload(tenantId, fileName); }
        catch (CryptographicException) { return false; }
    }

    private static string Payload(Guid tenantId, string fileName) => $"{tenantId:N}:{fileName}";
}
