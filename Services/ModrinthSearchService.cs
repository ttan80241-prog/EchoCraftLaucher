using EchoCL.Models;
using EchoCL.Services.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EchoCL.Services;

public class ModrinthSearchService : IResourceSearchService
{
    public ResourceSource Source => ResourceSource.Modrinth;

    private const string BaseUrl = "https://api.modrinth.com/v2";
    private readonly IHttpClientService _httpClient;

    public ModrinthSearchService(IHttpClientService httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<SearchResult> SearchAsync(SearchOptions options, CancellationToken cancellationToken = default)
    {
        var result = new SearchResult { Source = ResourceSource.Modrinth };

        try
        {
            var facets = BuildFacets(options);
            var query = System.Web.HttpUtility.UrlEncode(options.Query);
            var url = $"{BaseUrl}/search?query={query}&offset={options.Offset}&limit={options.Limit}";

            if (!string.IsNullOrEmpty(options.SortBy))
            {
                var sortIndex = options.SortBy switch
                {
                    "下载量" => "downloads",
                    "最新更新" => "updated",
                    "评分" => "follows",
                    "名称" => "title",
                    _ => "relevance"
                };
                url += $"&index={sortIndex}";
            }

            if (!string.IsNullOrEmpty(facets))
            {
                url += $"&facets={System.Web.HttpUtility.UrlEncode(facets)}";
            }

            var response = await _httpClient.GetAsync(url, cancellationToken: cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var data = JsonConvert.DeserializeObject<JObject>(json);

            if (data == null)
                return result;

            result.TotalCount = data["total_hits"]?.Value<int>() ?? 0;
            result.Offset = options.Offset;
            result.Limit = options.Limit;

            var hits = data["hits"] as JArray;
            if (hits != null)
            {
                foreach (var hit in hits)
                {
                    var item = ParseSearchHit(hit);
                    if (item != null)
                        result.Items.Add(item);
                }
            }
        }
        catch
        {
        }

        return result;
    }

    public async Task<ResourceItem?> GetDetailAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"{BaseUrl}/project/{id}";
            var response = await _httpClient.GetAsync(url, cancellationToken: cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var data = JsonConvert.DeserializeObject<JObject>(json);

            if (data == null)
                return null;

            return ParseProjectDetail(data);
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<ResourceVersion>> GetVersionsAsync(string id, CancellationToken cancellationToken = default)
    {
        var versions = new List<ResourceVersion>();

        try
        {
            var url = $"{BaseUrl}/project/{id}/version";
            var response = await _httpClient.GetAsync(url, cancellationToken: cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var data = JsonConvert.DeserializeObject<JArray>(json);

            if (data == null)
                return versions;

            foreach (var item in data)
            {
                var version = ParseVersion(item);
                if (version != null)
                    versions.Add(version);
            }
        }
        catch
        {
        }

        return versions;
    }

    private string BuildFacets(SearchOptions options)
    {
        var facetsList = new List<string>();

        if (options.Category.HasValue)
        {
            var projectType = options.Category.Value switch
            {
                ResourceCategory.Mod => "mod",
                ResourceCategory.Modpack => "modpack",
                ResourceCategory.ResourcePack => "resourcepack",
                ResourceCategory.Shader => "shader",
                ResourceCategory.World => "world",
                ResourceCategory.DataPack => "datapack",
                _ => null
            };

            if (projectType != null)
                facetsList.Add($"[\"project_type:{projectType}\"]");
        }

        if (options.Loaders != null && options.Loaders.Count > 0)
        {
            var loaderFacets = options.Loaders
                .Where(l => l != ModLoader.Unknown)
                .Select(l => $"\"categories:{l.ToString().ToLower()}\"")
                .ToList();
            if (loaderFacets.Count > 0)
                facetsList.Add($"[{string.Join(",", loaderFacets)}]");
        }

        if (options.GameVersions != null && options.GameVersions.Count > 0)
        {
            var versionFacets = options.GameVersions
                .Select(v => $"\"versions:{v}\"")
                .ToList();
            if (versionFacets.Count > 0)
                facetsList.Add($"[{string.Join(",", versionFacets)}]");
        }

        return facetsList.Count > 0 ? $"[{string.Join(",", facetsList)}]" : string.Empty;
    }

    private ResourceItem? ParseSearchHit(JToken hit)
    {
        try
        {
            var projectType = hit["project_type"]?.Value<string>() ?? "mod";
            var category = projectType switch
            {
                "mod" => ResourceCategory.Mod,
                "modpack" => ResourceCategory.Modpack,
                "resourcepack" => ResourceCategory.ResourcePack,
                "shader" => ResourceCategory.Shader,
                "world" => ResourceCategory.World,
                "datapack" => ResourceCategory.DataPack,
                _ => ResourceCategory.Mod
            };

            var loaders = new List<ModLoader>();
            var loaderArray = hit["loader_data"]?["loaders"] as JArray;
            if (loaderArray != null)
            {
                foreach (var loader in loaderArray)
                {
                    var loaderStr = loader.Value<string>()?.ToLower();
                    if (Enum.TryParse<ModLoader>(loaderStr, true, out var modLoader))
                        loaders.Add(modLoader);
                }
            }

            var gameVersions = new List<string>();
            var versionsArray = hit["versions"] as JArray;
            if (versionsArray != null)
            {
                foreach (var v in versionsArray)
                    gameVersions.Add(v.Value<string>() ?? string.Empty);
            }

            var categories = new List<string>();
            var catArray = hit["display_categories"] as JArray;
            if (catArray != null)
            {
                foreach (var c in catArray)
                    categories.Add(c.Value<string>() ?? string.Empty);
            }

            return new ResourceItem
            {
                Id = hit["project_id"]?.Value<string>() ?? string.Empty,
                Name = hit["title"]?.Value<string>() ?? string.Empty,
                Slug = hit["slug"]?.Value<string>() ?? string.Empty,
                Summary = hit["description"]?.Value<string>() ?? string.Empty,
                Description = hit["description"]?.Value<string>() ?? string.Empty,
                Author = hit["author"]?.Value<string>() ?? string.Empty,
                IconUrl = hit["icon_url"]?.Value<string>() ?? string.Empty,
                Source = ResourceSource.Modrinth,
                Category = category,
                Loaders = loaders,
                GameVersions = gameVersions,
                Downloads = hit["downloads"]?.Value<long>() ?? 0,
                Followers = hit["follows"]?.Value<long>() ?? 0,
                LatestVersion = hit["latest_version"]?.Value<string>() ?? string.Empty,
                CreatedAt = hit["date_created"]?.Value<DateTime>() ?? DateTime.MinValue,
                UpdatedAt = hit["date_modified"]?.Value<DateTime>() ?? DateTime.MinValue,
                PageUrl = $"https://modrinth.com/{projectType}/{hit["slug"]?.Value<string>()}",
                Categories = categories
            };
        }
        catch
        {
            return null;
        }
    }

    private ResourceItem? ParseProjectDetail(JToken data)
    {
        try
        {
            var projectType = data["project_type"]?.Value<string>() ?? "mod";
            var category = projectType switch
            {
                "mod" => ResourceCategory.Mod,
                "modpack" => ResourceCategory.Modpack,
                "resourcepack" => ResourceCategory.ResourcePack,
                "shader" => ResourceCategory.Shader,
                "world" => ResourceCategory.World,
                "datapack" => ResourceCategory.DataPack,
                _ => ResourceCategory.Mod
            };

            var loaders = new List<ModLoader>();
            var loaderArray = data["loaders"] as JArray;
            if (loaderArray != null)
            {
                foreach (var loader in loaderArray)
                {
                    var loaderStr = loader.Value<string>()?.ToLower();
                    if (Enum.TryParse<ModLoader>(loaderStr, true, out var modLoader))
                        loaders.Add(modLoader);
                }
            }

            var gameVersions = new List<string>();
            var versionsArray = data["game_versions"] as JArray;
            if (versionsArray != null)
            {
                foreach (var v in versionsArray)
                    gameVersions.Add(v.Value<string>() ?? string.Empty);
            }

            var categories = new List<string>();
            var catArray = data["categories"] as JArray;
            if (catArray != null)
            {
                foreach (var c in catArray)
                    categories.Add(c.Value<string>() ?? string.Empty);
            }

            var gallery = new List<string>();
            var galleryArray = data["gallery"] as JArray;
            if (galleryArray != null)
            {
                foreach (var g in galleryArray)
                {
                    var url = g["url"]?.Value<string>();
                    if (!string.IsNullOrEmpty(url))
                        gallery.Add(url);
                }
            }

            return new ResourceItem
            {
                Id = data["id"]?.Value<string>() ?? string.Empty,
                Name = data["title"]?.Value<string>() ?? string.Empty,
                Slug = data["slug"]?.Value<string>() ?? string.Empty,
                Summary = data["summary"]?.Value<string>() ?? string.Empty,
                Description = data["body"]?.Value<string>() ?? string.Empty,
                Author = data["team"]?.Value<string>() ?? string.Empty,
                IconUrl = data["icon_url"]?.Value<string>() ?? string.Empty,
                GalleryUrls = gallery,
                Source = ResourceSource.Modrinth,
                Category = category,
                Loaders = loaders,
                GameVersions = gameVersions,
                Downloads = data["downloads"]?.Value<long>() ?? 0,
                Followers = data["followers"]?.Value<long>() ?? 0,
                LatestVersion = data["version"]?.Value<string>() ?? string.Empty,
                License = data["license"]?["id"]?.Value<string>() ?? string.Empty,
                CreatedAt = data["published"]?.Value<DateTime>() ?? DateTime.MinValue,
                UpdatedAt = data["updated"]?.Value<DateTime>() ?? DateTime.MinValue,
                PageUrl = $"https://modrinth.com/{projectType}/{data["slug"]?.Value<string>()}",
                Categories = categories
            };
        }
        catch
        {
            return null;
        }
    }

    private ResourceVersion? ParseVersion(JToken data)
    {
        try
        {
            var loaders = new List<ModLoader>();
            var loaderArray = data["loaders"] as JArray;
            if (loaderArray != null)
            {
                foreach (var loader in loaderArray)
                {
                    var loaderStr = loader.Value<string>()?.ToLower();
                    if (Enum.TryParse<ModLoader>(loaderStr, true, out var modLoader))
                        loaders.Add(modLoader);
                }
            }

            var gameVersions = new List<string>();
            var versionsArray = data["game_versions"] as JArray;
            if (versionsArray != null)
            {
                foreach (var v in versionsArray)
                    gameVersions.Add(v.Value<string>() ?? string.Empty);
            }

            var files = data["files"] as JArray;
            var primaryFile = files?.FirstOrDefault(f => f["primary"]?.Value<bool>() == true) ?? files?.First;

            return new ResourceVersion
            {
                Id = data["id"]?.Value<string>() ?? string.Empty,
                Name = data["name"]?.Value<string>() ?? string.Empty,
                VersionNumber = data["version_number"]?.Value<string>() ?? string.Empty,
                Loaders = loaders,
                GameVersions = gameVersions,
                ReleaseDate = data["date_published"]?.Value<DateTime>() ?? DateTime.MinValue,
                FileSize = primaryFile?["size"]?.Value<long>() ?? 0,
                DownloadUrl = primaryFile?["url"]?.Value<string>() ?? string.Empty,
                FileName = primaryFile?["filename"]?.Value<string>() ?? string.Empty,
                Changelog = data["changelog"]?.Value<string>() ?? string.Empty
            };
        }
        catch
        {
            return null;
        }
    }
}
