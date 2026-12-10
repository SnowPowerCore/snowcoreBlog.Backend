using MinimalStepifiedSystem.Base;
using snowcoreBlog.Backend.ConsentManagement.Core.Entities.Consent;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.ConsentManagement.Context;

public class SaveCookieConsentContext(SaveCookieConsentDto request) : BaseGenericContext
{
    public SaveCookieConsentDto SaveRequest { get; } = request;

    /// <summary>Pseudonymous consent id carried by the consent cookie; <c>null</c> on a first decision.</summary>
    public Guid? CookieConsentId { get; set; }

    public CookieConsentEntity? ExistingConsent { get; set; }
}