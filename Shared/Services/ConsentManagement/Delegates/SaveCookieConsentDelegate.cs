using MaybeResults;
using snowcoreBlog.Backend.ConsentManagement.Context;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.ConsentManagement.Delegates;

public delegate Task<IMaybe<CookieConsentDto>> SaveCookieConsentDelegate(SaveCookieConsentContext context, CancellationToken token = default);