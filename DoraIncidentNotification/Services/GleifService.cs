using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DoraIncidentNotification.Models;

namespace DoraIncidentNotification.Services;

public static class GleifService
{
    private static readonly HttpClient _http = new()
    {
        Timeout = TimeSpan.FromSeconds(10),
    };

    static GleifService()
    {
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.api+json");
    }

    public static async Task<IReadOnlyList<GleifResult>> SearchByNameAsync(
        string name, CancellationToken ct = default)
    {
        var url = $"https://api.gleif.org/api/v1/lei-records" +
                  $"?filter[entity.names]={Uri.EscapeDataString(name)}&page[size]=10";

        var response = await _http.GetFromJsonAsync<GleifApiResponse>(url, ct);
        if (response?.Data is null) return [];

        return response.Data
            .Select(d => new GleifResult(
                Lei: d.Id ?? string.Empty,
                LegalName: d.Attributes?.Entity?.LegalName?.Name ?? string.Empty,
                OtherNames: d.Attributes?.Entity?.OtherNames?
                    .Where(n => !string.IsNullOrWhiteSpace(n.Name))
                    .Select(n => n.Name!)
                    .ToList() ?? []))
            .Where(r => !string.IsNullOrEmpty(r.LegalName))
            .ToList();
    }

    // ── JSON API deserialization models ──────────────────────────────────────

    private sealed class GleifApiResponse
    {
        [JsonPropertyName("data")]
        public GleifApiRecord[]? Data { get; set; }
    }

    private sealed class GleifApiRecord
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("attributes")]
        public GleifApiAttributes? Attributes { get; set; }
    }

    private sealed class GleifApiAttributes
    {
        [JsonPropertyName("entity")]
        public GleifApiEntity? Entity { get; set; }
    }

    private sealed class GleifApiEntity
    {
        [JsonPropertyName("legalName")]
        public GleifApiName? LegalName { get; set; }

        [JsonPropertyName("otherNames")]
        public GleifApiName[]? OtherNames { get; set; }
    }

    private sealed class GleifApiName
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }
}
