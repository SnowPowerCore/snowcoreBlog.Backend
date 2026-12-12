using MassTransit;
using MaybeResults;
using snowcoreBlog.Backend.UrlShortener.Context;
using snowcoreBlog.Backend.UrlShortener.Core.Contracts;
using snowcoreBlog.Backend.UrlShortener.Steps.Create;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Utilities.DataResult;

namespace snowcoreBlog.Backend.UrlShortener.Features;

/// <summary>
/// Serves the EnsureShortUrl request/response contract: other services
/// (e.g. the Documents upload pipeline) obtain a stable short URL for a
/// target URL without going through the HTTP surface. Runs the same step
/// composition as <see cref="Endpoints.UrlShortener.CreateShortUrlEndpoint"/>
/// — keep the chain in sync with its Steps array.
/// </summary>
public class EnsureShortUrlConsumer(
    ValidateOriginalUrlStep validateStep,
    ResolveExistingMappingStep resolveExistingStep,
    GenerateCodeStep generateStep,
    PersistUrlMappingStep persistStep,
    BuildCreateShortUrlResultStep buildStep) : IConsumer<EnsureShortUrl>
{
    public async Task Consume(ConsumeContext<EnsureShortUrl> context)
    {
        var processContext = new CreateShortUrlContext(
            new CreateShortUrlRequest { OriginalUrl = context.Message.OriginalUrl });

        var result = await validateStep.InvokeAsync(processContext,
            (ctx, token) => resolveExistingStep.InvokeAsync(ctx,
                (ctx2, token2) => generateStep.InvokeAsync(ctx2,
                    (ctx3, token3) => persistStep.InvokeAsync(ctx3,
                        (ctx4, token4) => buildStep.InvokeAsync(ctx4, Terminal, token4), token3), token2), token),
            context.CancellationToken);

        if (result is Some<CreateShortUrlResult> created
            && !string.IsNullOrWhiteSpace(created.Value.ShortUrl))
        {
            await context.RespondAsync(
                new DataResult<EnsureShortUrlResult>(new EnsureShortUrlResult { ShortUrl = created.Value.ShortUrl }));
            return;
        }

        await context.RespondAsync(
            new DataResult<EnsureShortUrlResult>(
                Errors: [new NoneDetail(nameof(context.Message.OriginalUrl), "Short URL could not be created for the requested target.")]));
    }

    private static Task<IMaybe<CreateShortUrlResult>> Terminal(
        CreateShortUrlContext context, CancellationToken token = default) =>
        Task.FromResult(Maybe.Create(new CreateShortUrlResult()));
}
