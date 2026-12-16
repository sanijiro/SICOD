using Supabase;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SICOD.Web.Configuration;
using SICOD.Web.Models;

namespace SICOD.Web.Services;

public sealed class DocumentService
{
    private readonly Client? _client;
    private readonly HttpClient _httpClient;
    private readonly SicodOptions _options;

    public DocumentService(IServiceProvider services, HttpClient httpClient, IOptions<SicodOptions> options)
    {
        _client = services.GetService<Client>();
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<DocumentModel> GenerateAsync(string description)
    {
        EnsureClient();
        var token = _client!.Auth.CurrentSession?.AccessToken;
        if (string.IsNullOrWhiteSpace(token)) throw new InvalidOperationException("La sesión Supabase no contiene un access token válido.");

        var url = $"{_options.ResolvedUrl.TrimEnd('/')}/rest/v1/rpc/generate_document";
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("apikey", _options.PublishableKey);
        request.Content = new StringContent(JsonSerializer.Serialize(new { p_description = description }), Encoding.UTF8, "application/json");
        using var response = await _httpClient.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(body);

        var documents = JsonSerializer.Deserialize<List<DocumentModel>>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return documents?.FirstOrDefault() ?? throw new InvalidOperationException("Supabase no devolvió el documento generado.");
    }

    public async Task<IReadOnlyList<DocumentListItem>> GetDocumentsAsync()
    {
        EnsureClient();
        var documents = (await _client!.From<DocumentModel>().Get()).Models;
        var areas = (await _client.From<AreaModel>().Get()).Models.ToDictionary(x => x.Id);
        var users = (await _client.From<AppUserModel>().Get()).Models.ToDictionary(x => x.Id);
        var statuses = (await _client.From<DocumentStatusModel>().Get()).Models.ToDictionary(x => x.Id);
        return documents.OrderByDescending(x => x.CreatedAt).Select(document => new DocumentListItem(
            document.Id, document.Number, document.Description,
            areas.TryGetValue(document.AreaId, out var area) ? area.Name : "Área no disponible",
            users.TryGetValue(document.CreatedBy, out var user) ? user.DisplayName : "Usuario no disponible",
            document.CreatedAt,
            statuses.TryGetValue(document.StatusId, out var status) ? status.Name : "Estado no disponible",
            statuses.TryGetValue(document.StatusId, out var inactive) && inactive.Code == "INACTIVE")).ToArray();
    }

    public async Task<IReadOnlyList<DocumentListItem>> SearchDocumentsAsync(string? number, string? description, int? year)
    {
        EnsureClient();
        var token = _client!.Auth.CurrentSession?.AccessToken;
        if (string.IsNullOrWhiteSpace(token)) throw new InvalidOperationException("La sesión Supabase no contiene un access token válido.");

        var filters = new List<string> { "select=id,number,sequence_value,document_year,description,area_id,created_by,status,created_at" };
        if (!string.IsNullOrWhiteSpace(number)) filters.Add($"number=eq.{Uri.EscapeDataString(number.Trim())}");
        if (!string.IsNullOrWhiteSpace(description)) filters.Add($"description=ilike.*{Uri.EscapeDataString(description.Trim())}*");
        if (year.HasValue) filters.Add($"document_year=eq.{year.Value}");
        filters.Add("order=created_at.desc");
        var url = $"{_options.ResolvedUrl.TrimEnd('/')}/rest/v1/documents?{string.Join('&', filters)}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("apikey", _options.PublishableKey);
        using var response = await _httpClient.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(body);
        var documents = JsonSerializer.Deserialize<List<DocumentModel>>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? new();
        var areas = (await _client.From<AreaModel>().Get()).Models.ToDictionary(x => x.Id);
        var users = (await _client.From<AppUserModel>().Get()).Models.ToDictionary(x => x.Id);
        var statuses = (await _client.From<DocumentStatusModel>().Get()).Models.ToDictionary(x => x.Id);
        return documents.Select(document => new DocumentListItem(
            document.Id, document.Number, document.Description,
            areas.TryGetValue(document.AreaId, out var area) ? area.Name : "Área no disponible",
            users.TryGetValue(document.CreatedBy, out var user) ? user.DisplayName : "Usuario no disponible",
            document.CreatedAt, statuses.TryGetValue(document.StatusId, out var status) ? status.Name : "Estado no disponible",
            statuses.TryGetValue(document.StatusId, out var inactive) && inactive.Code == "INACTIVE")).ToArray();
    }

    public async Task<IReadOnlyList<AreaModel>> GetAreasAsync()
    {
        EnsureClient();
        return (await _client!.From<AreaModel>().Get()).Models
            .OrderBy(area => area.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    public async Task InactivateAsync(Guid documentId, string reason)
    {
        EnsureClient();
        await _client!.Rpc("inactivate_document", new { p_document_id = documentId, p_reason = reason });
    }

    private void EnsureClient()
    {
        if (_client is null) throw new InvalidOperationException("Supabase no está configurado.");
    }
}
