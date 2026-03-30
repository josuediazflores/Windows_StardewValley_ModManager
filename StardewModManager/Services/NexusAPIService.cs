using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using StardewModManager.Models;

namespace StardewModManager.Services;

public class NexusAPIService
{
    private const string BaseUrl = "https://api.nexusmods.com/v1";
    private const string GraphQLUrl = "https://api.nexusmods.com/v2/graphql";
    private const string GameDomain = "stardewvalley";
    private const string UserAgent = "StardewModManager/1.0.0 (Windows)";
    private const string SmapiUpdateUrl = "https://smapi.io/api/v3.0/mods";

    private readonly HttpClient _httpClient;
    private string? _apiKey;

    public int HourlyRemaining { get; private set; } = -1;
    public int DailyRemaining { get; private set; } = -1;

    public NexusAPIService()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("User-Agent", UserAgent);
    }

    public void SetAPIKey(string apiKey)
    {
        _apiKey = apiKey;
        _httpClient.DefaultRequestHeaders.Remove("apikey");
        _httpClient.DefaultRequestHeaders.Add("apikey", apiKey);
    }

    private void UpdateRateLimits(HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues("X-RL-Hourly-Remaining", out var hourly))
        {
            if (int.TryParse(hourly.FirstOrDefault(), out var h))
                HourlyRemaining = h;
        }

        if (response.Headers.TryGetValues("X-RL-Daily-Remaining", out var daily))
        {
            if (int.TryParse(daily.FirstOrDefault(), out var d))
                DailyRemaining = d;
        }
    }

    private void EnforceRateLimits()
    {
        if (HourlyRemaining == 0)
            throw new InvalidOperationException("Nexus Mods hourly API rate limit reached. Please wait before making more requests.");
        if (DailyRemaining == 0)
            throw new InvalidOperationException("Nexus Mods daily API rate limit reached. Please try again tomorrow.");
    }

    private async Task<JsonElement> GetAsync(string url)
    {
        EnforceRateLimits();

        var response = await _httpClient.GetAsync(url);
        UpdateRateLimits(response);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<JsonElement>(json);
    }

    private async Task<JsonElement> PostGraphQLAsync(string query, object? variables = null)
    {
        EnforceRateLimits();

        var body = new { query, variables };
        var content = new StringContent(
            JsonSerializer.Serialize(body),
            Encoding.UTF8,
            "application/json"
        );

        var request = new HttpRequestMessage(HttpMethod.Post, GraphQLUrl)
        {
            Content = content
        };

        var response = await _httpClient.SendAsync(request);
        UpdateRateLimits(response);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<JsonElement>(json);
    }

    public async Task<NexusUser?> ValidateKey()
    {
        try
        {
            var result = await GetAsync($"{BaseUrl}/users/validate.json");
            return JsonSerializer.Deserialize<NexusUser>(result.GetRawText());
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<NexusModInfo>> TrendingMods()
    {
        var result = await GetAsync($"{BaseUrl}/games/{GameDomain}/mods/trending.json");
        return DeserializeModList(result);
    }

    public async Task<List<NexusModInfo>> LatestAddedMods()
    {
        var result = await GetAsync($"{BaseUrl}/games/{GameDomain}/mods/latest_added.json");
        return DeserializeModList(result);
    }

    public async Task<List<NexusModInfo>> LatestUpdatedMods()
    {
        var result = await GetAsync($"{BaseUrl}/games/{GameDomain}/mods/latest_updated.json");
        return DeserializeModList(result);
    }

    public async Task<NexusModInfo?> ModDetails(int modId)
    {
        var result = await GetAsync($"{BaseUrl}/games/{GameDomain}/mods/{modId}.json");
        return JsonSerializer.Deserialize<NexusModInfo>(result.GetRawText());
    }

    public async Task<List<NexusModFileInfo>> ModFiles(int modId)
    {
        var result = await GetAsync($"{BaseUrl}/games/{GameDomain}/mods/{modId}/files.json");
        var filesResponse = JsonSerializer.Deserialize<NexusModFilesResponse>(result.GetRawText());
        return filesResponse?.Files ?? new();
    }

    public async Task<List<NexusDownloadLink>> DownloadLinks(int modId, int fileId)
    {
        var result = await GetAsync(
            $"{BaseUrl}/games/{GameDomain}/mods/{modId}/files/{fileId}/download_link.json"
        );
        return JsonSerializer.Deserialize<List<NexusDownloadLink>>(result.GetRawText()) ?? new();
    }

    public async Task<List<NexusDownloadLink>> DownloadLinks(int modId, int fileId, string nxmKey, int expires)
    {
        var result = await GetAsync(
            $"{BaseUrl}/games/{GameDomain}/mods/{modId}/files/{fileId}/download_link.json?key={nxmKey}&expires={expires}"
        );
        return JsonSerializer.Deserialize<List<NexusDownloadLink>>(result.GetRawText()) ?? new();
    }

    public async Task<string> DownloadFile(string url, string destinationDirectory)
    {
        EnforceRateLimits();

        var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        var fileName = response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                       ?? Path.GetFileName(new Uri(url).LocalPath)
                       ?? "download.zip";

        var filePath = Path.Combine(destinationDirectory, fileName);
        Directory.CreateDirectory(destinationDirectory);

        using var stream = await response.Content.ReadAsStreamAsync();
        using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        await stream.CopyToAsync(fileStream);

        return filePath;
    }

    public async Task<List<NexusModInfo>> SearchMods(string searchText)
    {
        var query = @"
            query SearchMods($searchText: String!) {
                mods(
                    filter: {
                        gameDomainName: { value: ""stardewvalley"" }
                        searchText: { value: $searchText }
                    }
                    sort: [{ downloads: { direction: DESC } }]
                ) {
                    nodes {
                        modId
                        name
                        summary
                        version
                        author
                        pictureUrl
                        downloads
                        endorsements
                    }
                }
            }";

        var variables = new { searchText };
        var result = await PostGraphQLAsync(query, variables);

        return ParseGraphQLMods(result);
    }

    public async Task<List<NexusModInfo>> BrowseMods(string sortField = "downloads", int offset = 0, int count = 20, string? searchText = null)
    {
        var filterClause = @"filter: { gameDomainName: { value: ""stardewvalley"" } }";
        if (!string.IsNullOrEmpty(searchText))
        {
            filterClause = $@"filter: {{ gameDomainName: {{ value: ""stardewvalley"" }}, searchText: {{ value: ""{EscapeGraphQL(searchText)}"" }} }}";
        }

        var query = $@"
            query BrowseMods {{
                mods(
                    {filterClause}
                    sort: [{{ {sortField}: {{ direction: DESC }} }}]
                    offset: {offset}
                    count: {count}
                ) {{
                    nodes {{
                        modId
                        name
                        summary
                        version
                        author
                        pictureUrl
                        downloads
                        endorsements
                    }}
                }}
            }}";

        var result = await PostGraphQLAsync(query);
        return ParseGraphQLMods(result);
    }

    public async Task<Dictionary<string, ModUpdateInfo>> CheckForUpdates(List<Mod> mods)
    {
        var updates = new Dictionary<string, ModUpdateInfo>();

        var modRequests = mods
            .Where(m => m.Manifest.UpdateKeys != null && m.Manifest.UpdateKeys.Count > 0)
            .Select(m => new
            {
                id = m.Manifest.UniqueID,
                updateKeys = m.Manifest.UpdateKeys,
                installedVersion = m.Manifest.Version
            })
            .ToList();

        if (modRequests.Count == 0)
            return updates;

        var requestBody = new StringContent(
            JsonSerializer.Serialize(modRequests),
            Encoding.UTF8,
            "application/json"
        );

        var response = await _httpClient.PostAsync(SmapiUpdateUrl, requestBody);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        var results = JsonSerializer.Deserialize<List<SmapiUpdateResult>>(json);

        if (results != null)
        {
            foreach (var result in results)
            {
                if (result.SuggestedUpdate != null)
                {
                    updates[result.Id] = new ModUpdateInfo
                    {
                        ModID = result.Id,
                        CurrentVersion = result.SuggestedUpdate.InstalledVersion ?? "",
                        NewVersion = result.SuggestedUpdate.Version ?? "",
                        UpdateURL = result.SuggestedUpdate.Url
                    };
                }
            }
        }

        return updates;
    }

    public async Task<NexusCollectionInfo?> CollectionDetails(string slug)
    {
        var query = @"
            query CollectionDetails($slug: String!) {
                collection(
                    slug: $slug
                    gameDomainName: ""stardewvalley""
                ) {
                    id
                    slug
                    name
                    summary
                    author
                    endorsements
                    imageUrl
                    modCount
                }
            }";

        var variables = new { slug };
        var result = await PostGraphQLAsync(query, variables);

        if (result.TryGetProperty("data", out var data) &&
            data.TryGetProperty("collection", out var collection))
        {
            return JsonSerializer.Deserialize<NexusCollectionInfo>(collection.GetRawText());
        }

        return null;
    }

    public async Task<List<NexusCollectionMod>> CollectionMods(string slug)
    {
        var query = @"
            query CollectionMods($slug: String!) {
                collection(
                    slug: $slug
                    gameDomainName: ""stardewvalley""
                ) {
                    mods {
                        modId
                        name
                        version
                        fileId
                        optional
                    }
                }
            }";

        var variables = new { slug };
        var result = await PostGraphQLAsync(query, variables);

        if (result.TryGetProperty("data", out var data) &&
            data.TryGetProperty("collection", out var collection) &&
            collection.TryGetProperty("mods", out var modsElement))
        {
            return JsonSerializer.Deserialize<List<NexusCollectionMod>>(modsElement.GetRawText()) ?? new();
        }

        return new();
    }

    private List<NexusModInfo> ParseGraphQLMods(JsonElement result)
    {
        if (result.TryGetProperty("data", out var data) &&
            data.TryGetProperty("mods", out var mods) &&
            mods.TryGetProperty("nodes", out var nodes))
        {
            return ParseGraphQLModNodes(nodes);
        }

        return new();
    }

    private List<NexusModInfo> ParseGraphQLModNodes(JsonElement nodes)
    {
        var list = new List<NexusModInfo>();

        foreach (var node in nodes.EnumerateArray())
        {
            var mod = new NexusModInfo
            {
                ModId = node.TryGetProperty("modId", out var id) ? id.GetInt32() : 0,
                Name = node.TryGetProperty("name", out var name) ? name.GetString() : null,
                Summary = node.TryGetProperty("summary", out var summary) ? summary.GetString() : null,
                Version = node.TryGetProperty("version", out var version) ? version.GetString() : null,
                Author = node.TryGetProperty("author", out var author) ? author.GetString() : null,
                PictureUrl = node.TryGetProperty("pictureUrl", out var pic) ? pic.GetString() : null,
                ModDownloads = node.TryGetProperty("downloads", out var dl) ? dl.GetInt32() : 0,
                EndorsementCount = node.TryGetProperty("endorsements", out var ec) ? ec.GetInt32() : 0
            };
            list.Add(mod);
        }

        return list;
    }

    private static List<NexusModInfo> DeserializeModList(JsonElement element)
    {
        return JsonSerializer.Deserialize<List<NexusModInfo>>(element.GetRawText()) ?? new();
    }

    private static string EscapeGraphQL(string value)
    {
        return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}

public class SmapiUpdateResult
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("suggestedUpdate")]
    public SmapiSuggestedUpdate? SuggestedUpdate { get; set; }
}

public class SmapiSuggestedUpdate
{
    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("installedVersion")]
    public string? InstalledVersion { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }
}
