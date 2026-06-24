using System.Text.RegularExpressions;
using EchoCL.Models;
using EchoCL.Services.Interfaces;

namespace EchoCL.Services;

public class McSchematicSearchService : IResourceSearchService
{
    public ResourceSource Source => ResourceSource.McSchematic;

    private const string BaseUrl = "https://www.mcschematic.top";
    private readonly IHttpClientService _httpClient;

    public McSchematicSearchService(IHttpClientService httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<SearchResult> SearchAsync(SearchOptions options, CancellationToken cancellationToken = default)
    {
        var result = new SearchResult { Source = ResourceSource.McSchematic };

        try
        {
            if (options.Category.HasValue && options.Category != ResourceCategory.World && options.Category != ResourceCategory.Mod)
                return result;

            var query = System.Web.HttpUtility.UrlEncode(options.Query);
            var page = (options.Offset / options.Limit) + 1;
            var url = $"{BaseUrl}/search?q={query}&page={page}";

            var headers = new Dictionary<string, string>
            {
                ["User-Agent"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36",
                ["Accept"] = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
                ["Accept-Language"] = "zh-CN,zh;q=0.9,en;q=0.8"
            };

            var response = await _httpClient.GetAsync(url, headers, cancellationToken);
            response.EnsureSuccessStatusCode();

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            result.Items = ParseHtml(html);
            result.TotalCount = result.Items.Count * 5;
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

    private List<ResourceItem> ParseHtml(string html)
    {
        var items = new List<ResourceItem>();

        try
        {
            var cardRegex = new Regex(@"href=""(/[^""]+)""", RegexOptions.Singleline);
            var nameRegex = new Regex(@"<h[2-4][^>]*>([^<]+)</h[2-4]>", RegexOptions.Singleline);
            var descRegex = new Regex(@"<p[^>]*>([^<]{10,200})</p>", RegexOptions.Singleline);
            var imgRegex = new Regex(@"<img[^>]*src=""([^""]+)""", RegexOptions.Singleline);
            var authorRegex = new Regex(@"(?:作者|发布者|Author)[:：]?\s*([^\s<]+)", RegexOptions.IgnoreCase);
            var downloadRegex = new Regex(@"(?:下载|Download|下载量)[:：]?\s*([\d,.]+[KMB]?)", RegexOptions.IgnoreCase);
            var versionRegex = new Regex(@"(\d+\.\d+(?:\.\d+)?)", RegexOptions.Singleline);

            var matches = cardRegex.Matches(html);
            var count = 0;

            foreach (Match match in matches)
            {
                if (count >= 15) break;

                var href = match.Groups[1].Value;
                if (href.Contains("?") || href.Contains("#") || href.EndsWith(".css") || href.EndsWith(".js"))
                    continue;

                if (!href.Contains("/schematic") && !href.Contains("/schematics") && !href.Contains("/mod"))
                    continue;

                var blockStart = html.IndexOf(href, StringComparison.Ordinal);
                if (blockStart < 0) continue;

                var blockEnd = html.IndexOf("</a>", blockStart, StringComparison.Ordinal);
                if (blockEnd < 0) blockEnd = blockStart + 1500;
                if (blockEnd > html.Length) blockEnd = html.Length;

                var block = html.Substring(blockStart, Math.Min(blockEnd - blockStart, 1500));

                var nameMatch = nameRegex.Match(block);
                var name = nameMatch.Success ? nameMatch.Groups[1].Value.Trim() : string.Empty;
                var slugName = href.TrimEnd('/').Split('/').LastOrDefault() ?? string.Empty;
                if (string.IsNullOrEmpty(name))
                {
                    name = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(slugName.Replace("-", " "));
                }

                if (string.IsNullOrWhiteSpace(name) || name.Length < 2)
                    continue;

                var descMatch = descRegex.Match(block);
                var description = descMatch.Success ? descMatch.Groups[1].Value.Trim() : "来自 McSchematic 的建筑/模组资源";

                var imgMatch = imgRegex.Match(block);
                var iconUrl = imgMatch.Success ? imgMatch.Groups[1].Value : string.Empty;
                if (!string.IsNullOrEmpty(iconUrl) && iconUrl.StartsWith("//"))
                    iconUrl = "https:" + iconUrl;
                else if (!string.IsNullOrEmpty(iconUrl) && iconUrl.StartsWith("/"))
                    iconUrl = BaseUrl + iconUrl;

                var authorMatch = authorRegex.Match(block);
                var author = authorMatch.Success ? authorMatch.Groups[1].Value.Trim() : "McSchematic";

                var downloadMatch = downloadRegex.Match(block);
                long downloads = 0;
                if (downloadMatch.Success)
                {
                    var downloadStr = downloadMatch.Groups[1].Value.Replace(",", "").Replace(".", "");
                    if (downloadStr.EndsWith("M", StringComparison.OrdinalIgnoreCase))
                        downloads = (long)(double.Parse(downloadStr.TrimEnd('M', 'm')) * 1000000);
                    else if (downloadStr.EndsWith("K", StringComparison.OrdinalIgnoreCase))
                        downloads = (long)(double.Parse(downloadStr.TrimEnd('K', 'k')) * 1000);
                    else
                        long.TryParse(downloadStr, out downloads);
                }

                var versions = new List<string>();
                var versionMatches = versionRegex.Matches(block);
                foreach (Match vMatch in versionMatches)
                {
                    var ver = vMatch.Groups[1].Value;
                    if (ver.StartsWith("1.") && !versions.Contains(ver))
                        versions.Add(ver);
                }

                var slug = href.TrimEnd('/').Split('/').LastOrDefault() ?? string.Empty;

                items.Add(new ResourceItem
                {
                    Id = $"mcschematic_{slug}",
                    Name = name,
                    Slug = slug,
                    Summary = description,
                    Description = description,
                    Author = author,
                    IconUrl = iconUrl,
                    Source = ResourceSource.McSchematic,
                    Category = ResourceCategory.World,
                    Loaders = new List<ModLoader> { ModLoader.Vanilla },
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
}
