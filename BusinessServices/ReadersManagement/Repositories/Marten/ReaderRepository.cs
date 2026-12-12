using Marten;
using snowcoreBlog.Backend.ReadersManagement.Core.Entities.Reader;
using snowcoreBlog.Backend.Infrastructure.Repositories.Marten.Base;
using snowcoreBlog.Backend.ReadersManagement.Interfaces.Repositories.Marten;

namespace snowcoreBlog.Backend.ReadersManagement.Repositories.Marten;

public class ReaderRepository(IDocumentSession session) : BaseMartenRepository<ReaderEntity>(session), IReaderRepository
{
    public async Task<ReaderEntity?> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        await session.Query<ReaderEntity>().FirstOrDefaultAsync(r => r.UserId == userId, ct);
}