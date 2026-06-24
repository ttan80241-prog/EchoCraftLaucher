using EchoCL.Models;

namespace EchoCL.Services;

public interface IResourceSearchService
{
    ResourceSource Source { get; }
    Task<SearchResult> SearchAsync(SearchOptions options, CancellationToken cancellationToken = default);
    Task<ResourceItem?> GetDetailAsync(string id, CancellationToken cancellationToken = default);
    Task<List<ResourceVersion>> GetVersionsAsync(string id, CancellationToken cancellationToken = default);
}
