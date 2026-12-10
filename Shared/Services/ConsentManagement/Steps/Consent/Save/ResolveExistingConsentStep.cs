using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.ConsentManagement.Context;
using snowcoreBlog.Backend.ConsentManagement.Delegates;
using snowcoreBlog.Backend.ConsentManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.ConsentManagement.Steps.Consent.Save;

public class ResolveExistingConsentStep(ICookieConsentRepository consentRepository)
    : IStep<SaveCookieConsentDelegate, SaveCookieConsentContext, IMaybe<CookieConsentDto>>
{
    public async Task<IMaybe<CookieConsentDto>> InvokeAsync(
        SaveCookieConsentContext context,
        SaveCookieConsentDelegate next,
        CancellationToken token = default)
    {
        context.ExistingConsent = context.CookieConsentId is not null
            ? await consentRepository.GetByConsentIdAsync(context.CookieConsentId.Value, token)
            : default;

        return await next(context, token);
    }
}