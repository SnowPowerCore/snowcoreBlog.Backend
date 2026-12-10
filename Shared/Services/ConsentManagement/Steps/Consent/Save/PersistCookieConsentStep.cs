using MaybeResults;
using MinimalStepifiedSystem.Interfaces;
using snowcoreBlog.Backend.ConsentManagement.Context;
using snowcoreBlog.Backend.ConsentManagement.Core.Entities.Consent;
using snowcoreBlog.Backend.ConsentManagement.Delegates;
using snowcoreBlog.Backend.ConsentManagement.Extensions;
using snowcoreBlog.Backend.ConsentManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;

namespace snowcoreBlog.Backend.ConsentManagement.Steps.Consent.Save;

public class PersistCookieConsentStep(ICookieConsentRepository consentRepository)
    : IStep<SaveCookieConsentDelegate, SaveCookieConsentContext, IMaybe<CookieConsentDto>>
{
    public async Task<IMaybe<CookieConsentDto>> InvokeAsync(
        SaveCookieConsentContext context,
        SaveCookieConsentDelegate next,
        CancellationToken token = default)
    {
        var now = DateTimeOffset.UtcNow;
        var categories = context.SaveRequest.Categories.ToCategories();

        var entity = context.ExistingConsent is default(CookieConsentEntity)
            ? new CookieConsentEntity
            {
                ConsentId = Guid.NewGuid(),
                Categories = categories,
                PolicyVersion = CookieConsentConstants.CurrentPolicyVersion,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            }
            : context.ExistingConsent with
            {
                Categories = categories,
                PolicyVersion = CookieConsentConstants.CurrentPolicyVersion,
                UpdatedAtUtc = now
            };

        var persisted = await consentRepository.AddOrUpdateAsync(entity, token: token);

        return Maybe.Create(persisted.ToDto());
    }
}