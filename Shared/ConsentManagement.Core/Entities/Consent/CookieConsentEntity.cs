using snowcoreBlog.Backend.Shared.Core.Base;

namespace snowcoreBlog.Backend.ConsentManagement.Core.Entities.Consent;

/// <summary>
/// Persisted GDPR consent decision of an anonymous visitor, keyed by a random
/// pseudonymous <see cref="ConsentId"/> carried by the consent cookie. The
/// record exists solely as consent evidence (GDPR Art. 7(1)) and update
/// channel — it never stores IP addresses, identity data or profiling input.
/// </summary>
public record CookieConsentEntity : BaseEntity
{
    public required Guid ConsentId { get; init; }

    public required CookieConsentCategories Categories { get; init; }

    /// <summary>Version of the cookie policy this decision was made against.</summary>
    public required int PolicyVersion { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}