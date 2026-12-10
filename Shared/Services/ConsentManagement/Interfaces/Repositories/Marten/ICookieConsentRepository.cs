using snowcoreBlog.Backend.ConsentManagement.Core.Entities.Consent;
using snowcoreBlog.Backend.Shared.Core.Interfaces.Repositories;

namespace snowcoreBlog.Backend.ConsentManagement.Interfaces.Repositories.Marten;

public interface ICookieConsentRepository : IRepository<CookieConsentEntity>
{
    /// <summary>
    /// Resolve the active consent record for a pseudonymous consent identifier.
    /// Returns <c>null</c> when no record exists (first decision or cleaned up).
    /// </summary>
    Task<CookieConsentEntity?> GetByConsentIdAsync(Guid consentId, CancellationToken token = default);

    /// <summary>
    /// Hard-deletes consent records not refreshed since <paramref name="cutoffUtc"/>
    /// (GDPR storage limitation — no tombstones beyond the retention window).
    /// Returns the number of removed records.
    /// </summary>
    Task<int> RemoveStaleAsync(DateTimeOffset cutoffUtc, CancellationToken token = default);
}