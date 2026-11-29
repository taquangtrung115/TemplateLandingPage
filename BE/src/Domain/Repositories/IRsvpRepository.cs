namespace OnePortal.Domain.Repositories;

using OnePortal.Domain.Entities.Interactions;
using OnePortal.Domain.Abstractions.Repositories;
public interface IRsvpRepository : IRepositoryBase<RsvpEntry, Guid>
{
    Task<List<RsvpEntry>> GetByCustomizationIdAsync(Guid customizationId, CancellationToken cancellationToken = default);
    Task<(List<RsvpEntry> Data, int Total)> GetPageByCustomizationVersionIdAsync(Guid versionId, int page, int pageSize,
        CancellationToken cancellationToken = default, string? search = null, bool? checkedIn = null);
    Task<(long ExpectedGuests, long CheckedInGuests)> CountAttendanceAsync(Guid versionId, CancellationToken cancellationToken);
    Task<RsvpEntry?> FindForArrivalAsync(Guid versionId, Guid entryId, CancellationToken cancellationToken);
    Task<bool> SetArrivalAsync(Guid versionId, Guid entryId, DateTime? expected, DateTime? arrival, Guid? checkedInBy, CancellationToken cancellationToken);
}
