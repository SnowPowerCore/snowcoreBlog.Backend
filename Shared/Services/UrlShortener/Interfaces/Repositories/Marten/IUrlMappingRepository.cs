using snowcoreBlog.Backend.UrlShortener.Core.Entities.UrlShortener;
using snowcoreBlog.Backend.Shared.Core.Interfaces.Repositories;

namespace snowcoreBlog.Backend.UrlShortener.Interfaces.Repositories.Marten;

public interface IUrlMappingRepository : IRepository<UrlMappingEntity>
{
    Task<UrlMappingEntity?> GetByCodeAsync(string code, CancellationToken ct = default);

    /// <summary>Finds the active mapping for an original URL (idempotent create lookup).</summary>
    Task<UrlMappingEntity?> GetActiveByOriginalUrlAsync(string originalUrl, CancellationToken ct = default);

    Task RecordClickAsync(ClickEventEntity ev, CancellationToken ct = default);
    
    Task<ulong> CountClicksInWindowAsync(Guid mappingId, DateTime since, CancellationToken ct = default);
}
