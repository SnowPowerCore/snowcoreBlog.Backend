using System.Net;
using System.Net.Mime;
using FastEndpoints;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using MaybeResults;
using MinimalStepifiedSystem.Attributes;
using snowcoreBlog.Backend.ConsentManagement.Context;
using snowcoreBlog.Backend.ConsentManagement.Delegates;
using snowcoreBlog.Backend.ConsentManagement.Extensions;
using snowcoreBlog.Backend.ConsentManagement.Serialization;
using snowcoreBlog.Backend.ConsentManagement.Steps.Consent.Save;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;
using snowcoreBlog.PublicApi.Extensions;
using snowcoreBlog.PublicApi.Utilities.Api;

namespace snowcoreBlog.Backend.ConsentManagement.Endpoints.Consent;

public class SaveCookieConsentEndpoint : Endpoint<SaveCookieConsentDto, ApiResponse?>
{
    public required IOptions<JsonOptions> JsonOptions { get; set; }

    [StepifiedProcess(Steps = [
        typeof(ValidatePolicyVersionStep),
        typeof(ResolveExistingConsentStep),
        typeof(PersistCookieConsentStep),
    ])]
    protected SaveCookieConsentDelegate SaveCookieConsent { get; } = default!;

    public override void Configure()
    {
        Post(string.Empty);
        Version(1);
        SerializerContext(ConsentManagementSerializationContext.Default);
        AllowAnonymous();
        Description(b => b
            .WithTags(ApiTagConstants.Consent)
            .Accepts<SaveCookieConsentDto>(MediaTypeNames.Application.Json)
            .Produces<ApiResponseForOpenApi<CookieConsentDto>>((int)HttpStatusCode.OK, MediaTypeNames.Application.Json)
            .ProducesProblemFE((int)HttpStatusCode.BadRequest));
    }

    public override async Task HandleAsync(SaveCookieConsentDto req, CancellationToken ct)
    {
        // TODO: add rate limiting — the endpoint is anonymous and writes consent
        // records; forgery impact is limited to preference noise (the consent
        // cookie is HttpOnly + Strict, so it cannot be read or ridden cross-site).
        var context = new SaveCookieConsentContext(req)
        {
            CookieConsentId = HttpContext.Request.Cookies.ReadConsentId()
        };

        var result = await SaveCookieConsent(context, ct);

        if (result is Some<CookieConsentDto> consent)
        {
            HttpContext.Response.SetConsentCookie(consent.Value.ConsentId);
        }

        await Send.ResponseAsync(
            result?.ToApiResponse(serializerOptions: JsonOptions.Value.SerializerOptions),
            result?.ToStatusCode() ?? (int)HttpStatusCode.InternalServerError,
            ct);
    }
}