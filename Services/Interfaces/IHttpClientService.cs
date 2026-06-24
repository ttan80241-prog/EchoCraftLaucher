using System.Net.Http;

namespace EchoCL.Services.Interfaces;

public interface IHttpClientService
{
    Task<HttpResponseMessage> GetAsync(string url, Dictionary<string, string>? headers = null, CancellationToken cancellationToken = default, long rangeStart = 0);
    Task<HttpResponseMessage> PostAsync(string url, HttpContent content, CancellationToken cancellationToken = default);
    Task<HttpResponseMessage> PostAsync(string url, HttpContent content, Dictionary<string, string>? headers = null, CancellationToken cancellationToken = default);
    Task DownloadFileAsync(string url, string savePath, IProgress<double>? progress = null, Dictionary<string, string>? headers = null, CancellationToken cancellationToken = default);
}
