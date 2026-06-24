using System.Text.RegularExpressions;
using EchoCL.Models;
using EchoCL.Services.Interfaces;

namespace EchoCL.Services;

public class ShadersModsSearchService : IResourceSearchService
{
    public ResourceSource Source => ResourceSource.ShadersMods;

    private const string BaseUrl = "https://shadersmods.com";
    private readonly IHttpClientService _httpClient;

    public ShadersModsSearchService(IHttpClientService httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<SearchResult> SearchAsync(SearchOptions options, CancellationToken cancellationToken = default)
    {
        var result = new SearchResult { Source = ResourceSource.ShadersMods };

        try
        {
            if (options.Category.HasValue && options.Category != ResourceCategory.Shader && options.Category != ResourceCategory.Mod)
                return result;

            var query = System.Web.HttpUtility.UrlEncode(options.Query);
            var url = $"{BaseUrl}/?s={query}";

            var headers = new Dictionary<string, string>
            {
                ["User-Agent"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36",
                ["Accept"] = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
                ["Accept-Language"] = "zh-CN,zh;q=0.9,en;q=0.8"
            };

            var response = await _httpClient.GetAsync(url, headers, cancellationToken);
            response.EnsureSuccessStatusCode();

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            result.Items = ParseHtml(html, options.Category ?? ResourceCategory.Shader);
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

    private List<ResourceItem> ParseHtml(string html, ResourceCategory category)
    {
        var items = new List<ResourceItem>();

        try
        {
            var articleRegex = new Regex(@"<article[^>]*>.*?</article>", RegexOptions.Singleline);
            var linkRegex = new Regex(@"href=""(https?://[^""]+)""", RegexOptions.Singleline);
            var nameRegex = new Regex(@"<h[2-3][^>]*>([^<]+)</h[2-3]>", RegexOptions.Singleline);
            var descRegex = new Regex(@"<p[^>]*>([^<]{10,300})</p>", RegexOptions.Singleline);
            var imgRegex = new Regex(@"<img[^>]*src=""([^""]+)""", RegexOptions.Singleline);
            var authorRegex = new Regex(@"(?:作者|发布者|by|Author)\s*[:：]?\s*([^\s<]+)", RegexOptions.IgnoreCase);
            var downloadRegex = new Regex(@"(?:下载|Download|下载量)[:：]?\s*([\d,.]+[KMB]?)", RegexOptions.IgnoreCase);
            var versionRegex = new Regex(@"(\d+\.\d+(?:\.\d+)?)", RegexOptions.Singleline);

            var articles = articleRegex.Matches(html);
            var count = 0;

            foreach (Match articleMatch in articles)
            {
                if (count >= 15) break;

                var article = articleMatch.Value;

                var linkMatch = linkRegex.Match(article);
                var href = linkMatch.Success ? linkMatch.Groups[1].Value : string.Empty;
                if (string.IsNullOrEmpty(href) || !href.Contains("shadersmods.com"))
                    continue;

                var nameMatch = nameRegex.Match(article);
                var name = nameMatch.Success ? nameMatch.Groups[1].Value.Trim() : string.Empty;
                var slugName = href.TrimEnd('/').Split('/').LastOrDefault() ?? string.Empty;
                if (string.IsNullOrEmpty(name))
                {
                    name = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(slugName.Replace("-", " "));
                }

                if (string.IsNullOrWhiteSpace(name) || name.Length < 2)
                    continue;

                var descMatch = descRegex.Match(article);
                var description = descMatch.Success ? descMatch.Groups[1].Value.Trim() : "来自 ShadersMods 的光影/模组资源";

                var imgMatch = imgRegex.Match(article);
                var iconUrl = imgMatch.Success ? imgMatch.Groups[1].Value : string.Empty;
                if (!string.IsNullOrEmpty(iconUrl) && iconUrl.StartsWith("//"))
                    iconUrl = "https:" + iconUrl;

                var authorMatch = authorRegex.Match(article);
                var author = authorMatch.Success ? authorMatch.Groups[1].Value.Trim() : "ShadersMods";

                var downloadMatch = downloadRegex.Match(article);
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
                var versionMatches = versionRegex.Matches(article);
                foreach (Match vMatch in versionMatches)
                {
                    var ver = vMatch.Groups[1].Value;
                    if (ver.StartsWith("1.") && !versions.Contains(ver))
                        versions.Add(ver);
                }

                var slug = href.TrimEnd('/').Split('/').LastOrDefault() ?? string.Empty;

                items.Add(new ResourceItem
                {
                    Id = $"shadersmods_{slug}",
                    Name = name,
                    Slug = slug,
                    Summary = description,
                    Description = description,
                    Author = author,
                    IconUrl = iconUrl,
                    Source = ResourceSource.ShadersMods,
                    Category = category,
                    Loaders = new List<ModLoader> { ModLoader.Forge, ModLoader.Fabric },
                    GameVersions = versions,
                    Downloads = downloads,
                    Followers = 0,
                    LatestVersion = versions.FirstOrDefault() ?? string.Empty,
                    PageUrl = href,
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
