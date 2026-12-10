```instructions
This is the Backend ConsentManagement microservice.

What it does:
- GDPR cookie consent storage for anonymous (non-logged) visitors: create the
  pseudonymous consent record on the FIRST user decision, update categories on
  later decisions (Marten), fetch the current decision by the consent cookie,
  retire records past their retention window (TickerQ daily job).

GDPR invariants (do not break):
- The consent cookie (`CookieConsentConstants.CookieName`) carries a random
  pseudonymous id ONLY. Never store IP addresses, identity data or profiling
  input on `CookieConsentEntity`, and never reuse ConsentId for analytics.
- Consent records are created only on an explicit user decision — never
  proactively on first visit. Before any decision, all optional categories
  are treated as disabled.
- Records not refreshed within `CookieConsentConstants.CookieMaxAgeDays` are
  hard-deleted by `RetireStaleConsentJob` (storage limitation; no tombstones).

Key wiring (read `Program.cs` and `Extensions/Startup/*`):
- FastEndpoints, Marten (`db-consent-entities`), TickerQ (in-memory persistence,
  retention job seeded daily). No Redis, no MassTransit, no JWT bearer — the
  whole surface is anonymous.
- Serialization: `Serialization/ConsentManagementSerializationContext` — every
  wire type gets a `[JsonSerializable]` entry there.

Patterns (gold = UrlShortener for the stepified anonymous write flow):
- `Steps/Consent/Save`: validate policy version → resolve existing by cookie →
  persist (create with new GUID or update-in-place preserving ConsentId/CreatedAt).
- Errors as `[None]` partial records in `ErrorResults/`.
- GET current uses the manual 404 envelope pattern (no 404 in `ToStatusCode`).
- Cookie helpers (read id / issue HttpOnly+Strict cookie) live in
  `Extensions/ConsentCookieExtensions`.

When editing:
- Consent DTOs/constants live in `snowcoreBlog.Universal/PublicApi` (duplicated
  into frontend/console copies — update all three via the universal-submodule-sync
  skill) and build repo-wide.
```