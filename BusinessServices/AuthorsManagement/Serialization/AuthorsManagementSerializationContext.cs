using System.Text.Json;
using System.Text.Json.Serialization;

namespace snowcoreBlog.Backend.AuthorsManagement;

/// <summary>
/// Service-owned serialization context. Registers every type this service serializes
/// (entities, contracts, DTOs, MassTransit envelopes). Shared runtime types live in
/// <see cref="Infrastructure.InfrastructureSerializationContext"/>,
/// which is chained in by <c>SetJsonSerializationContext</c>.
/// </summary>
[JsonSerializable(typeof(List<string>))]
[JsonSerializable(typeof(List<byte>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(List<FluentValidation.Results.ValidationFailure>))]
[JsonSerializable(typeof(PublicApi.Utilities.Api.ApiResponse))]
[JsonSerializable(typeof(PublicApi.Utilities.Sse.StepProgressEvent))]
[JsonSerializable(typeof(PublicApi.Utilities.Sse.StepProgressFinalEvent))]
[JsonSerializable(typeof(PublicApi.BusinessObjects.Dto.AuthorDto))]
[JsonSerializable(typeof(PublicApi.BusinessObjects.Dto.AuthorAccountAdminDto))]
[JsonSerializable(typeof(List<PublicApi.BusinessObjects.Dto.AuthorAccountAdminDto>))]
[JsonSerializable(typeof(PublicApi.BusinessObjects.Dto.BecomeAuthorAccountRequestDto))]
[JsonSerializable(typeof(PublicApi.BusinessObjects.Dto.AntiforgeryResultDto))]
[JsonSerializable(typeof(AspireYarpGateway.Core.Contracts.RequestReaderClaims))]
[JsonSerializable(typeof(AspireYarpGateway.Core.Contracts.ReaderClaimsResponse))]
[JsonSerializable(typeof(Core.Entities.Author.AuthorEntity))]
[JsonSerializable(typeof(PublicApi.BusinessObjects.Dto.AuthorDisplayNameAvailability))]
[JsonSerializable(typeof(PublicApi.BusinessObjects.Dto.AuthorProfileDto))]
[JsonSerializable(typeof(PublicApi.BusinessObjects.Dto.UpdateAuthorDisplayNameDto))]
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    UseStringEnumConverter = true,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
public partial class AuthorsManagementSerializationContext : JsonSerializerContext;
