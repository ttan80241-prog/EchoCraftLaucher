using System.Text.RegularExpressions;
using EchoCL.Models;
using EchoCL.Services.Interfaces;
using Newtonsoft.Json.Linq;

namespace EchoCL.Services;

public class CurseForgeSearchService : IResourceSearchService
{
    public ResourceSource Source => ResourceSource.CurseForge;

    private const string BaseUrl = "https://www.curseforge.com";
    private readonly IHttpClientService _httpClient;

    public CurseForgeSearchService(IHttpClientService httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<SearchResult> SearchAsync(SearchOptions options, CancellationToken cancellationToken = default)
    {
        var result = new SearchResult { Source = ResourceSource.CurseForge };

        try
        {
            var category = options.Category switch
            {
                ResourceCategory.Mod => "mc-mods",
                ResourceCategory.Modpack => "modpacks",
                ResourceCategory.ResourcePack => "texture-packs",
                ResourceCategory.Shader => "customization/shaders",
                ResourceCategory.World => "worlds",
                ResourceCategory.DataPack => "datapacks",
                _ => "mc-mods"
            };

            var query = System.Web.HttpUtility.UrlEncode(options.Query);
            var page = (options.Offset / options.Limit) + 1;
            var url = $"{BaseUrl}/minecraft/{category}/search?search={query}&page={page}";

            var sortBy = options.SortBy switch
            {
                "下载量" => "downloads",
                "最新更新" => "last-update",
                "评分" => "popularity",
                "名称" => "name",
                _ => "relevancy"
            };
            url += $"&sortBy={sortBy}";

            var headers = new Dictionary<string, string>
            {
                ["User-Agent"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36",
                ["Accept"] = "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,*/*;q=0.8",
                ["Accept-Language"] = "zh-CN,zh;q=0.9,en;q=0.8"
            };

            var response = await _httpClient.GetAsync(url, headers, cancellationToken);
            response.EnsureSuccessStatusCode();

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            var items = ParseSearchHtml(html, options.Category ?? ResourceCategory.Mod);

            result.Items = items;
            result.TotalCount = items.Count * 10;
            result.Offset = options.Offset;
            result.Limit = options.Limit;
        }
        catch
        {
        }

        return result;
    }

    public async Task<ResourceItem?> GetDetailAsync(string id, CancellationToken cancellationToken = default)
    {
        return null;
    }

    public async Task<List<ResourceVersion>> GetVersionsAsync(string id, CancellationToken cancellationToken = default)
    {
        return new List<ResourceVersion>();
    }

    private List<ResourceItem> ParseSearchHtml(string html, ResourceCategory category)
    {
        var items = new List<ResourceItem>();

        try
        {
            var projectRegex = new Regex(@"<a[^>]*href=""(/minecraft/[^""]+/[^""]+)""[^>]*class=""[^""]*flex[^""]*""", RegexOptions.Singleline);
            var nameRegex = new Regex(@"<h3[^>]*>([^<]+)</h3>", RegexOptions.Singleline);
            var descRegex = new Regex(@"<p[^>]*class=""[^""]*description[^""]*""[^>]*>([^<]*)</p>", RegexOptions.Singleline);
            var authorRegex = new Regex(@"class=""user[^""]*""[^>]*>([^<]+)<", RegexOptions.Singleline);
            var downloadRegex = new Regex(@"下载[:：]?\s*([\d,.]+[KMB]?)", RegexOptions.IgnoreCase);
            var imgRegex = new Regex(@"<img[^>]*src=""([^""]+)""[^>]*alt=""[^""]*""[^>]*>", RegexOptions.Singleline);
            var versionRegex = new Regex(@"(\d+\.\d+(?:\.\d+)?)", RegexOptions.Singleline);

            var projectMatches = projectRegex.Matches(html);
            var count = 0;

            foreach (Match match in projectMatches)
            {
                if (count >= 20) break;

                var href = match.Groups[1].Value;
                var projectHtml = GetProjectBlock(html, href);

                if (string.IsNullOrEmpty(projectHtml))
                    continue;

                var nameMatch = nameRegex.Match(projectHtml);
                var name = nameMatch.Success ? nameMatch.Groups[1].Value.Trim() : string.Empty;

                if (string.IsNullOrEmpty(name))
                    continue;

                var descMatch = descRegex.Match(projectHtml);
                var description = descMatch.Success ? descMatch.Groups[1].Value.Trim() : string.Empty;

                var authorMatch = authorRegex.Match(projectHtml);
                var author = authorMatch.Success ? authorMatch.Groups[1].Value.Trim() : string.Empty;

                var imgMatch = imgRegex.Match(projectHtml);
                var iconUrl = imgMatch.Success ? imgMatch.Groups[1].Value : string.Empty;
                if (!string.IsNullOrEmpty(iconUrl) && iconUrl.StartsWith("//"))
                    iconUrl = "https:" + iconUrl;

                var downloadMatch = downloadRegex.Match(projectHtml);
                long downloads = 0;
                if (downloadMatch.Success)
                {
                    var downloadStr = downloadMatch.Groups[1].Value.Replace(",", "").Replace(".", "");
                    if (downloadStr.EndsWith("M", StringComparison.OrdinalIgnoreCase))
                        downloads = (long)(double.Parse(downloadStr.TrimEnd('M', 'm')) * 1000000);
                    else if (downloadStr.EndsWith("K", StringComparison.OrdinalIgnoreCase))
                        downloads = (long)(double.Parse(downloadStr.TrimEnd('K', 'k')) * 1000);
                    else if (downloadStr.EndsWith("B", StringComparison.OrdinalIgnoreCase))
                        downloads = (long)(double.Parse(downloadStr.TrimEnd('B', 'b')) * 1000000000);
                    else
                        long.TryParse(downloadStr, out downloads);
                }

                var versions = new List<string>();
                var versionMatches = versionRegex.Matches(projectHtml);
                foreach (Match vMatch in versionMatches)
                {
                    var ver = vMatch.Groups[1].Value;
                    if (ver.StartsWith("1.") && !versions.Contains(ver))
                        versions.Add(ver);
                }

                var slug = href.Split('/').LastOrDefault() ?? string.Empty;

                items.Add(new ResourceItem
                {
                    Id = $"curseforge_{slug}",
                    Name = name,
                    Slug = slug,
                    Summary = description,
                    Description = description,
                    Author = author,
                    IconUrl = iconUrl,
                    Source = ResourceSource.CurseForge,
                    Category = category,
                    Loaders = new List<ModLoader> { ModLoader.Forge, ModLoader.Fabric },
                    GameVersions = versions,
                    Downloads = downloads,
                    Followers = 0,
                    LatestVersion = versions.FirstOrDefault() ?? string.Empty,
                    PageUrl = BaseUrl + href,
                    Categories = new List<string>()
                });

                count++;
            }
        }
        catch
        {
        }

        return items;
    }

    private string GetProjectBlock(string html, string href)
    {
        try
        {
            var index = html.IndexOf(href, StringComparison.Ordinal);
            if (index < 0) return string.Empty;

            var startIndex = html.LastIndexOf("<div", index, StringComparison.Ordinal);
            if (startIndex < 0) startIndex = index - 500;
            if (startIndex < 0) startIndex = 0;

            var endIndex = html.IndexOf("</div>", index + href.Length, StringComparison.Ordinal);
            if (endIndex < 0) endIndex = index + 1000;
            if (endIndex > html.Length) endIndex = html.Length;

            var length = endIndex - startIndex;
            if (length > 3000) length = 3000;
            if (startIndex + length > html.Length) length = html.Length - startIndex;

            return html.Substring(startIndex, length);
        }
        catch
        {
            return string.Empty;
        }
    }
}
