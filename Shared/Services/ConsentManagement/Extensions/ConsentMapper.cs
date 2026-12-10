using Riok.Mapperly.Abstractions;
using snowcoreBlog.Backend.ConsentManagement.Core.Entities.Consent;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.ConsentManagement.Extensions;

[Mapper]
public static partial class ConsentMapper
{
    public static partial CookieConsentDto ToDto(this CookieConsentEntity entity);

    public static partial CookieConsentCategoriesDto ToCategoriesDto(this CookieConsentCategories categories);

    public static partial CookieConsentCategories ToCategories(this CookieConsentCategoriesDto dto);
}