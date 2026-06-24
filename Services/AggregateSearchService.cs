using EchoCL.Models;
using EchoCL.Services.Interfaces;

namespace EchoCL.Services;

public interface IAggregateSearchService
{
    Task<List<ResourceItem>> SearchAllAsync(SearchOptions options, CancellationToken cancellationToken = default);
    Task<List<ResourceItem>> SearchBySourceAsync(ResourceSource source, SearchOptions options, CancellationToken cancellationToken = default);
    List<ResourceSource> GetAvailableSources(ResourceCategory? category = null);
    Task<List<ResourceVersion>> GetVersionsAsync(ResourceItem item, CancellationToken cancellationToken = default);
    Task DownloadVersionAsync(ResourceVersion version, string savePath, IProgress<double>? progress = null, CancellationToken cancellationToken = default);
}

public class AggregateSearchService : IAggregateSearchService
{
    private readonly IEnumerable<IResourceSearchService> _searchServices;
    private readonly IHttpClientService _httpClient;

    public AggregateSearchService(IEnumerable<IResourceSearchService> searchServices, IHttpClientService httpClient)
    {
        _searchServices = searchServices;
        _httpClient = httpClient;
    }

    public async Task<List<ResourceItem>> SearchAllAsync(SearchOptions options, CancellationToken cancellationToken = default)
    {
        var allItems = new List<ResourceItem>();
        var tasks = new List<Task<SearchResult>>();

        foreach (var service in _searchServices)
        {
            tasks.Add(SearchWithCatchAsync(service, options, cancellationToken));
        }

        var results = await Task.WhenAll(tasks);

        foreach (var result in results)
        {
            if (result != null && result.Items.Count > 0)
            {
                allItems.AddRange(result.Items);
            }
        }

        if (!string.IsNullOrEmpty(options.SortBy))
        {
            allItems = options.SortBy switch
            {
                "下载量" => allItems.OrderByDescending(x => x.Downloads).ToList(),
                "最新更新" => allItems.OrderByDescending(x => x.UpdatedAt).ToList(),
                "名称" => allItems.OrderBy(x => x.Name).ToList(),
                _ => allItems
            };
        }

        return allItems;
    }

    public async Task<List<ResourceItem>> SearchBySourceAsync(ResourceSource source, SearchOptions options, CancellationToken cancellationToken = default)
    {
        var service = _searchServices.FirstOrDefault(s => s.Source == source);
        if (service == null)
            return new List<ResourceItem>();

        var result = await SearchWithCatchAsync(service, options, cancellationToken);
        return result?.Items ?? new List<ResourceItem>();
    }

    public List<ResourceSource> GetAvailableSources(ResourceCategory? category = null)
    {
        var sources = _searchServices.Select(s => s.Source).ToList();

        if (category.HasValue)
        {
            sources = category.Value switch
            {
                ResourceCategory.Shader => sources.Where(s => s == ResourceSource.Modrinth || s == ResourceSource.CurseForge || s == ResourceSource.ShadersMods).ToList(),
                ResourceCategory.World => sources.Where(s => s == ResourceSource.Modrinth || s == ResourceSource.CurseForge || s == ResourceSource.McSchematic).ToList(),
                _ => sources
            };
        }

        return sources;
    }

    public async Task<List<ResourceVersion>> GetVersionsAsync(ResourceItem item, CancellationToken cancellationToken = default)
    {
        var service = _searchServices.FirstOrDefault(s => s.Source == item.Source);
        if (service == null)
            return new List<ResourceVersion>();

        try
        {
            return await service.GetVersionsAsync(item.Id, cancellationToken);
        }
        catch
        {
            return new List<ResourceVersion>();
        }
    }

    public async Task DownloadVersionAsync(ResourceVersion version, string savePath, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(version.DownloadUrl))
            throw new ArgumentException("下载地址为空", nameof(version));

        var headers = new Dictionary<string, string>
        {
            ["User-Agent"] = "EchoCL/1.0.0"
        };

        await _httpClient.DownloadFileAsync(version.DownloadUrl, savePath, progress, headers, cancellationToken);
    }

    private async Task<SearchResult> SearchWithCatchAsync(IResourceSearchService service, SearchOptions options, CancellationToken cancellationToken)
    {
        try
        {
            return await service.SearchAsync(options, cancellationToken);
        }
        catch
        {
            return new SearchResult { Source = service.Source };
        }
    }
}
