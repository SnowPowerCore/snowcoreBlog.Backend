namespace snowcoreBlog.Backend.ConsentManagement.Core.Entities.Consent;

/// <summary>
/// User choice per optional cookie category. Strictly necessary cookies are
/// always enabled and are not modeled here.
/// </summary>
public record CookieConsentCategories
{
    public bool Functional { get; init; }

    public bool Analytics { get; init; }

    public bool Marketing { get; init; }
}