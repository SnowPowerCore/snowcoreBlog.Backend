using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.ConsentManagement.Context;
using snowcoreBlog.Backend.ConsentManagement.Delegates;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;

namespace snowcoreBlog.Backend.ConsentManagement.Steps.Consent.Save;

public class ValidatePolicyVersionStep
    : IStep<SaveCookieConsentDelegate, SaveCookieConsentContext, IMaybe<CookieConsentDto>>
{
    public async Task<IMaybe<CookieConsentDto>> InvokeAsync(
        SaveCookieConsentContext context,
        SaveCookieConsentDelegate next,
        CancellationToken token = default)
    {
        if (context.SaveRequest.PolicyVersion != CookieConsentConstants.CurrentPolicyVersion)
        {
            return SaveCookieConsentError<CookieConsentDto>.Create(
                $"Cookie consent policy version '{context.SaveRequest.PolicyVersion}' is outdated. Refresh the consent banner and retry with the current version '{CookieConsentConstants.CurrentPolicyVersion}'.");
        }

        return await next(context, token);
    }
}