using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using EchoCL.Configs;
using EchoCL.Services.Interfaces;

namespace EchoCL.Services;

public class HttpClientService : IHttpClientService
{
    private readonly HttpClient _httpClient;

    public HttpClientService(ConfigManager configManager)
    {
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromMinutes(5);
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("EchoCL/1.0.0");

        if (!string.IsNullOrEmpty(configManager.Current.ProxyHost) && configManager.Current.ProxyPort > 0)
        {
            var proxy = new WebProxy(configManager.Current.ProxyHost, configManager.Current.ProxyPort);
            if (!string.IsNullOrEmpty(configManager.Current.ProxyUsername))
            {
                proxy.Credentials = new NetworkCredential(
                    configManager.Current.ProxyUsername,
                    configManager.Current.ProxyPassword);
            }
            HttpClient.DefaultProxy = proxy;
        }
    }

    public async Task<HttpResponseMessage> GetAsync(string url, Dictionary<string, string>? headers = null, CancellationToken cancellationToken = default, long rangeStart = 0)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);

        if (headers != null)
        {
            foreach (var (key, value) in headers)
            {
                request.Headers.TryAddWithoutValidation(key, value);
            }
        }

        if (rangeStart > 0)
        {
            request.Headers.Range = new RangeHeaderValue(rangeStart, null);
        }

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> PostAsync(string url, HttpContent content, CancellationToken cancellationToken = default)
    {
        return await _httpClient.PostAsync(url, content, cancellationToken);
    }

    public async Task<HttpResponseMessage> PostAsync(string url, HttpContent content, Dictionary<string, string>? headers = null, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Content = content;

        if (headers != null)
        {
            foreach (var (key, value) in headers)
            {
                request.Headers.TryAddWithoutValidation(key, value);
            }
        }

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task DownloadFileAsync(string url, string savePath, IProgress<double>? progress = null, Dictionary<string, string>? headers = null, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);

        if (headers != null)
        {
            foreach (var (key, value) in headers)
            {
                request.Headers.TryAddWithoutValidation(key, value);
            }
        }

        var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var totalBytes = response.Content.Headers.ContentLength ?? 0L;
        var canReportProgress = totalBytes > 0 && progress != null;

        await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var fileStream = new FileStream(savePath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);

        var buffer = new byte[81920];
        long totalRead = 0;
        int bytesRead;

        while ((bytesRead = await contentStream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            totalRead += bytesRead;

            if (canReportProgress)
            {
                progress?.Report((double)totalRead / totalBytes * 100);
            }
        }

        if (canReportProgress)
        {
            progress?.Report(100);
        }
    }
}
