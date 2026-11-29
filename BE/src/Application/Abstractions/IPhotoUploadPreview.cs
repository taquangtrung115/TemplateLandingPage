namespace OnePortal.Application.Abstractions;

public interface IPhotoUploadPreview
{
    string Issue(Guid tenantId, string fileName);
    bool IsValid(Guid tenantId, string fileName, string token);
}
