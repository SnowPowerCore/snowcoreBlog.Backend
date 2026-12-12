using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.UrlShortener.Core.Entities.UrlShortener;
using snowcoreBlog.Backend.UrlShortener.Context;
using snowcoreBlog.Backend.UrlShortener.Delegates;
using snowcoreBlog.Backend.UrlShortener.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.UrlShortener.Steps.Create;

/// <summary>
/// Idempotent create: when an active mapping already points at the same original URL
/// the pipeline switches to "existing mode" — code generation and persistence are
/// skipped downstream and the existing mapping is returned, so repeated creations
/// for one target never pile up distinct codes.
/// </summary>
public sealed class ResolveExistingMappingStep(IUrlMappingRepository repo) : IStep<CreateShortUrlDelegate, CreateShortUrlContext, IMaybe<CreateShortUrlResult>>
{
    public async Task<IMaybe<CreateShortUrlResult>> InvokeAsync(CreateShortUrlContext context, CreateShortUrlDelegate next, CancellationToken token = default)
    {
        var existing = await repo.GetActiveByOriginalUrlAsync(context.Request.OriginalUrl, token);
        if (existing is not default(UrlMappingEntity))
        {
            context.Mapping = existing;
        }

        return await next(context, token);
    }
}
