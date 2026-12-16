using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Supabase;
using SICOD.Web.Configuration;
using SICOD.Web.Models;

namespace SICOD.Web.Services;

public sealed class AdminUserService
{
    private readonly Client? _client;
    private readonly HttpClient _httpClient;
    private readonly SicodOptions _options;

    public AdminUserService(IServiceProvider services, HttpClient httpClient, IOptions<SicodOptions> options)
    {
        _client = services.GetService<Client>();
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<AreaModel>> GetActiveAreasAsync()
    {
        EnsureClient();
        var accessToken = RequireAccessToken();
        var url = $"{_options.ResolvedUrl.TrimEnd('/')}/rest/v1/areas?select=id,code,name,is_active&is_active=eq.true&order=code.asc";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("apikey", _options.PublishableKey);
        using var response = await _httpClient.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"No fue posible consultar las áreas activas (HTTP {(int)response.StatusCode}).");
        }

        var rows = ReadAreaRows(body);
        var areas = rows
            .Where(area => !string.IsNullOrWhiteSpace(area.Code) && !string.IsNullOrWhiteSpace(area.Name))
            .Select(area => new AreaModel { Id = area.Id, Code = area.Code, Name = area.Name, IsActive = true })
            .OrderBy(area => area.Code)
            .ToArray();
        if (areas.Length > 0) return areas;

        var sdkAreas = (await _client!.From<AreaModel>().Get()).Models
            .Where(area => area.IsActive && !string.IsNullOrWhiteSpace(area.Code) && !string.IsNullOrWhiteSpace(area.Name))
            .OrderBy(area => area.Code)
            .ToArray();
        if (sdkAreas.Length > 0) return sdkAreas;

        // Fallback administrativo: mantiene la consulta protegida por JWT y evita
        // que una política RLS específica del catálogo deje el formulario vacío.
        var functionUrl = $"{_options.ResolvedUrl.TrimEnd('/')}/functions/v1/admin-areas";
        using var functionRequest = new HttpRequestMessage(HttpMethod.Post, functionUrl);
        functionRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        functionRequest.Headers.Add("apikey", _options.PublishableKey);
        functionRequest.Content = new StringContent("{\"action\":\"list\"}", Encoding.UTF8, "application/json");
        using var functionResponse = await _httpClient.SendAsync(functionRequest);
        var functionBody = await functionResponse.Content.ReadAsStringAsync();
        if (!functionResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"No fue posible consultar las áreas activas mediante la función administrativa (HTTP {(int)functionResponse.StatusCode}).");
        }
        var functionRows = ReadAreaRows(functionBody);
        areas = functionRows.Where(area => area.Id != Guid.Empty && !string.IsNullOrWhiteSpace(area.Code) && !string.IsNullOrWhiteSpace(area.Name))
            .Select(area => new AreaModel { Id = area.Id, Code = area.Code, Name = area.Name, IsActive = true })
            .OrderBy(area => area.Code).ToArray();
        if (areas.Length == 0) throw new InvalidOperationException("Supabase no devolvió áreas activas para el Administrador.");
        return areas;
    }

    private static List<AreaCatalogRow> ReadAreaRows(string body)
    {
        using var document = JsonDocument.Parse(body);
        var source = document.RootElement.ValueKind == JsonValueKind.Array
            ? document.RootElement
            : document.RootElement.TryGetProperty("areas", out var areas) ? areas : default;
        if (source.ValueKind != JsonValueKind.Array) return new();

        return source.EnumerateArray().Select(row => new AreaCatalogRow
        {
            Id = Guid.TryParse(row.TryGetProperty("id", out var id) ? id.GetString() : null, out var parsedId) ? parsedId : Guid.Empty,
            Code = row.TryGetProperty("code", out var code) ? code.GetString() ?? string.Empty : string.Empty,
            Name = row.TryGetProperty("name", out var name) ? name.GetString() ?? string.Empty : string.Empty,
            IsActive = !row.TryGetProperty("is_active", out var active) || active.ValueKind != JsonValueKind.False
        }).ToList();
    }

    public async Task<IReadOnlyList<AreaModel>> GetAllAreasAsync()
    {
        EnsureClient();
        var accessToken = RequireAccessToken();
        var url = $"{_options.ResolvedUrl.TrimEnd('/')}/rest/v1/areas?select=id,code,name,is_active&order=code.asc";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("apikey", _options.PublishableKey);
        using var response = await _httpClient.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"No fue posible consultar las áreas (HTTP {(int)response.StatusCode}).");
        }

        var rows = ReadAreaRows(body);
        return rows
            .Where(area => area.Id != Guid.Empty && !string.IsNullOrWhiteSpace(area.Code) && !string.IsNullOrWhiteSpace(area.Name))
            .Select(area => new AreaModel { Id = area.Id, Code = area.Code, Name = area.Name, IsActive = area.IsActive })
            .OrderBy(area => area.Code)
            .ToArray();
    }

    public async Task<IReadOnlyList<AreaModel>> GetActiveAreasViaSdkAsync()
    {
        EnsureClient();
        var areas = (await GetAllAreasAsync())
            .Where(area => !string.IsNullOrWhiteSpace(area.Code) && !string.IsNullOrWhiteSpace(area.Name))
            .Select(area => new AreaModel { Id = area.Id, Code = area.Code, Name = area.Name, IsActive = true })
            .OrderBy(area => area.Code)
            .ToArray();
        if (areas.Length == 0)
        {
            throw new InvalidOperationException("Supabase no devolvió áreas activas para el Administrador.");
        }
        return areas;
    }

    public async Task<string> CreateAreaAsync(CreateAreaRequest request)
    {
        EnsureClient();
        var accessToken = RequireAccessToken();
        var functionUrl = $"{_options.ResolvedUrl.TrimEnd('/')}/functions/v1/admin-areas";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, functionUrl);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        httpRequest.Headers.Add("apikey", _options.PublishableKey);
        httpRequest.Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                code = request.Code.Trim().ToUpperInvariant(),
                name = request.Name.Trim()
            }),
            Encoding.UTF8,
            "application/json");

        using var response = await _httpClient.SendAsync(httpRequest);
        var responseBody = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new AdminAreaFunctionException(response.StatusCode, responseBody);
        }

        var result = JsonSerializer.Deserialize<AdminAreaFunctionResponse>(responseBody);
        return result?.Message ?? "Área creada correctamente.";
    }

    public async Task<IReadOnlyList<AdminUserListItem>> GetUsersAsync()
    {
        EnsureClient();

        var users = (await _client!.From<AppUserModel>().Get()).Models;
        var profiles = (await _client.From<ProfileModel>().Get()).Models
            .ToDictionary(profile => profile.Id);
        var assignments = (await _client.From<UserAreaAssignmentModel>().Get()).Models
            .Where(assignment => assignment.ValidTo is null)
            .ToDictionary(assignment => assignment.UserId);
        var areas = (await _client.From<AreaModel>().Get()).Models
            .ToDictionary(area => area.Id);

        return users
            .Select(user =>
            {
                profiles.TryGetValue(user.ProfileId, out var profile);
                var areaName = "Todas las áreas";
                if (assignments.TryGetValue(user.Id, out var assignment) &&
                    areas.TryGetValue(assignment.AreaId, out var area))
                {
                    areaName = area.Name;
                }

                return new AdminUserListItem(
                    user.Id,
                    user.DisplayName,
                    user.Cedula,
                    profile?.Name ?? "Perfil no disponible",
                    areaName,
                    user.IsActive);
            })
            .OrderBy(user => user.DisplayName)
            .ToArray();
    }

    public async Task<string> CreateGeneratorAsync(CreateGeneratorRequest request, string redirectUrl)
    {
        EnsureClient();
        var accessToken = RequireAccessToken();
        var functionUrl = $"{_options.ResolvedUrl.TrimEnd('/')}/functions/v1/admin-users";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, functionUrl);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        httpRequest.Headers.Add("apikey", _options.PublishableKey);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(new
        {
            email = request.Email.Trim(), cedula = request.Cedula.Trim(),
            display_name = request.DisplayName.Trim(), profile_code = "GENERATOR",
            area_code = request.AreaCode.Trim().ToUpperInvariant(), redirect_to = redirectUrl
        }), Encoding.UTF8, "application/json");
        using var httpResponse = await _httpClient.SendAsync(httpRequest);
        var responseBody = await httpResponse.Content.ReadAsStringAsync();
        if (!httpResponse.IsSuccessStatusCode) throw new AdminUserFunctionException(httpResponse.StatusCode, responseBody);
        var directResult = JsonSerializer.Deserialize<AdminUserFunctionResponse>(responseBody, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return directResult?.Message ?? "Invitación enviada y usuario creado correctamente.";

        /* var options = new Supabase.Functions.Client.InvokeFunctionOptions
        {
            Headers = new Dictionary<string, string>
            {
                ["Authorization"] = $"Bearer {accessToken}"
            },
            Body = new Dictionary<string, object>
            {
                ["email"] = request.Email,
                ["cedula"] = request.Cedula,
                ["display_name"] = request.DisplayName,
                ["profile_code"] = "GENERATOR",
                ["area_code"] = request.AreaCode,
                ["redirect_to"] = redirectUrl
            }
        };

        var response = await _client!.Functions.Invoke<AdminUserFunctionResponse>(
            "admin-users",
            options: options);
        return response?.Message ?? "Invitación enviada y usuario creado correctamente."; */
    }

    private void EnsureClient()
    {
        if (_client is null)
        {
            throw new InvalidOperationException("Supabase no está configurado en la aplicación.");
        }
    }

    private string RequireAccessToken()
    {
        var accessToken = _client?.Auth.CurrentSession?.AccessToken;
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new InvalidOperationException("La sesión ADMIN no contiene un access token válido. Inicie sesión nuevamente.");
        }

        return accessToken;
    }
}

public sealed class AdminAreaFunctionException : Exception
{
    public AdminAreaFunctionException(System.Net.HttpStatusCode statusCode, string responseBody)
        : base($"La función admin-areas respondió HTTP {(int)statusCode}.")
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }

    public System.Net.HttpStatusCode StatusCode { get; }
    public string ResponseBody { get; }
}

public sealed class AdminUserFunctionException : Exception
{
    public AdminUserFunctionException(System.Net.HttpStatusCode statusCode, string responseBody)
        : base($"La función admin-users respondió HTTP {(int)statusCode}.")
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }

    public System.Net.HttpStatusCode StatusCode { get; }
    public string ResponseBody { get; }
}
