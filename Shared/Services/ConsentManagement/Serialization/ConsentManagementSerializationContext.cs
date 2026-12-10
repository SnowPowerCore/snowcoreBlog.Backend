using System.Text.Json;
using System.Text.Json.Serialization;

namespace snowcoreBlog.Backend.ConsentManagement.Serialization;

/// <summary>
/// Service-owned serialization context. Registers every type this service serializes
/// (entities, DTOs). Shared runtime types live in
/// <see cref="Infrastructure.InfrastructureSerializationContext"/>,
/// which is chained in by <c>SetJsonSerializationContext</c>.
/// </summary>
[JsonSerializable(typeof(List<string>))]
[JsonSerializable(typeof(List<byte>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(List<FluentValidation.Results.ValidationFailure>))]
[JsonSerializable(typeof(PublicApi.Utilities.Api.ApiResponse))]
[JsonSerializable(typeof(Core.Entities.Consent.CookieConsentEntity))]
[JsonSerializable(typeof(Core.Entities.Consent.CookieConsentCategories))]
[JsonSerializable(typeof(PublicApi.BusinessObjects.Dto.CookieConsentDto))]
[JsonSerializable(typeof(PublicApi.BusinessObjects.Dto.CookieConsentCategoriesDto))]
[JsonSerializable(typeof(PublicApi.BusinessObjects.Dto.SaveCookieConsentDto))]
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    UseStringEnumConverter = true,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public partial class ConsentManagementSerializationContext : JsonSerializerContext;