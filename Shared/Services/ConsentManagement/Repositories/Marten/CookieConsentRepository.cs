using Marten;
using snowcoreBlog.Backend.ConsentManagement.Core.Entities.Consent;
using snowcoreBlog.Backend.ConsentManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.Backend.Infrastructure.Repositories.Marten.Base;

namespace snowcoreBlog.Backend.ConsentManagement.Repositories.Marten;

public class CookieConsentRepository(IDocumentSession session) : BaseMartenRepository<CookieConsentEntity>(session), ICookieConsentRepository
{
    private readonly IDocumentSession _session = session;

    public async Task<CookieConsentEntity?> GetByConsentIdAsync(Guid consentId, CancellationToken token = default)
    {
        return await _session.Query<CookieConsentEntity>()
            .FirstOrDefaultAsync(c => c.ConsentId == consentId, token);
    }

    public async Task<int> RemoveStaleAsync(DateTimeOffset cutoffUtc, CancellationToken token = default)
    {
        var staleCount = await _session.Query<CookieConsentEntity>()
            .Where(c => c.UpdatedAtUtc < cutoffUtc)
            .CountAsync(token);

        if (staleCount > 0)
        {
            // Hard bulk delete — retention erasure must not leave tombstones.
            _session.DeleteWhere<CookieConsentEntity>(c => c.UpdatedAtUtc < cutoffUtc);
            await _session.SaveChangesAsync(token);
        }

        return staleCount;
    }
}