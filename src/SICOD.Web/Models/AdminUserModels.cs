using System.Text.Json.Serialization;

namespace SICOD.Web.Models;

public sealed record CreateGeneratorRequest(
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("cedula")] string Cedula,
    [property: JsonPropertyName("display_name")] string DisplayName,
    [property: JsonPropertyName("profile_code")] string ProfileCode,
    [property: JsonPropertyName("area_code")] string AreaCode);

public sealed class AdminUserFunctionResponse
{
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}

public sealed record CreateAreaRequest(string Code, string Name);

public sealed class AreaCatalogRow
{
    [JsonPropertyName("id")] public Guid Id { get; set; }
    [JsonPropertyName("code")] public string Code { get; set; } = string.Empty;
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("is_active")] public bool IsActive { get; set; }
}

public sealed class AdminAreaFunctionResponse
{
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}

public sealed record AdminUserListItem(
    Guid Id,
    string DisplayName,
    string Cedula,
    string ProfileName,
    string AreaName,
    bool IsActive);
