using System.IO;
using System.Net.Http;

namespace EchoCL.Core.Utilities;

/// <summary>
/// 下载进度信息
/// </summary>
public class DownloadProgress
{
    /// <summary>
    /// 已下载的字节数
    /// </summary>
    public long BytesDownloaded { get; init; }

    /// <summary>
    /// 总字节数（如果服务器未提供则为-1）
    /// </summary>
    public long TotalBytes { get; init; }

    /// <summary>
    /// 下载进度百分比（0-100），如果总字节数未知则为-1
    /// </summary>
    public double ProgressPercentage { get; init; }

    /// <summary>
    /// 下载速度（字节/秒）
    /// </summary>
    public long BytesPerSecond { get; init; }

    /// <summary>
    /// 剩余时间估计
    /// </summary>
    public TimeSpan? EstimatedTimeRemaining { get; init; }
}

/// <summary>
/// 多线程断点续传下载工具类
/// 支持断点续传、多线程分片下载、进度回调和取消操作
/// </summary>
public class DownloadHelper : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly int _maxConcurrency;
    private readonly int _chunkSize;
    private readonly int _bufferSize;
    private bool _disposed;

    /// <summary>
    /// 创建下载工具实例
    /// </summary>
    /// <param name="maxConcurrency">最大并发线程数，默认为4</param>
    /// <param name="chunkSize">分片大小（字节），默认为1MB</param>
    /// <param name="bufferSize">缓冲区大小（字节），默认为8KB</param>
    public DownloadHelper(int maxConcurrency = 4, int chunkSize = 1024 * 1024, int bufferSize = 8192)
    {
        _maxConcurrency = maxConcurrency;
        _chunkSize = chunkSize;
        _bufferSize = bufferSize;
        _httpClient = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = true,
            MaxConnectionsPerServer = maxConcurrency
        });
    }

    /// <summary>
    /// 使用自定义HttpClient创建下载工具实例
    /// </summary>
    /// <param name="httpClient">自定义HttpClient实例</param>
    /// <param name="maxConcurrency">最大并发线程数，默认为4</param>
    /// <param name="chunkSize">分片大小（字节），默认为1MB</param>
    /// <param name="bufferSize">缓冲区大小（字节），默认为8KB</param>
    public DownloadHelper(HttpClient httpClient, int maxConcurrency = 4, int chunkSize = 1024 * 1024, int bufferSize = 8192)
    {
        _httpClient = httpClient;
        _maxConcurrency = maxConcurrency;
        _chunkSize = chunkSize;
        _bufferSize = bufferSize;
    }

    /// <summary>
    /// 异步下载文件（支持断点续传和多线程分片下载）
    /// </summary>
    /// <param name="url">下载URL</param>
    /// <param name="destPath">目标文件路径</param>
    /// <param name="progressCallback">进度回调函数</param>
    /// <param name="cancellationToken">取消令牌</param>
    public async Task DownloadFileAsync(
        string url,
        string destPath,
        Action<DownloadProgress>? progressCallback = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new ArgumentException("URL不能为空", nameof(url));
        }

        if (string.IsNullOrWhiteSpace(destPath))
        {
            throw new ArgumentException("目标路径不能为空", nameof(destPath));
        }

        // 确保目标目录存在
        var directory = Path.GetDirectoryName(destPath);
        if (!string.IsNullOrEmpty(directory))
        {
            FileHelper.EnsureDirectoryExists(directory);
        }

        // 获取文件信息
        var (supportsRange, totalLength) = await GetFileInfoAsync(url, cancellationToken);

        // 检查是否支持断点续传
        var tempFilePath = destPath + ".downloading";
        var tempInfoPath = destPath + ".info";
        long existingBytes = 0;

        if (supportsRange && File.Exists(tempFilePath) && File.Exists(tempInfoPath))
        {
            // 读取已下载信息
            var info = await ReadDownloadInfoAsync(tempInfoPath);
            if (info.Url == url)
            {
                existingBytes = new FileInfo(tempFilePath).Length;
                if (existingBytes >= totalLength && totalLength > 0)
                {
                    // 文件已下载完成，直接重命名
                    File.Move(tempFilePath, destPath, true);
                    File.Delete(tempInfoPath);
                    progressCallback?.Invoke(new DownloadProgress
                    {
                        BytesDownloaded = totalLength,
                        TotalBytes = totalLength,
                        ProgressPercentage = 100
                    });
                    return;
                }
            }
        }

        if (supportsRange && totalLength > _chunkSize * 2)
        {
            // 大文件使用多线程分片下载
            await DownloadWithChunksAsync(url, destPath, tempFilePath, tempInfoPath, totalLength, existingBytes, progressCallback, cancellationToken);
        }
        else
        {
            // 小文件或不支持分片下载，使用单线程下载
            await DownloadSingleThreadAsync(url, destPath, tempFilePath, tempInfoPath, totalLength, existingBytes, progressCallback, cancellationToken);
        }
    }

    /// <summary>
    /// 获取远程文件信息
    /// </summary>
    private async Task<(bool SupportsRange, long TotalLength)> GetFileInfoAsync(string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Head, url);
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var supportsRange = response.Headers.AcceptRanges.Contains("bytes");
        var totalLength = response.Content.Headers.ContentLength ?? -1;

        return (supportsRange, totalLength);
    }

    /// <summary>
    /// 多线程分片下载
    /// </summary>
    private async Task DownloadWithChunksAsync(
        string url,
        string destPath,
        string tempFilePath,
        string tempInfoPath,
        long totalLength,
        long existingBytes,
        Action<DownloadProgress>? progressCallback,
        CancellationToken cancellationToken)
    {
        // 保存下载信息
        await SaveDownloadInfoAsync(tempInfoPath, url, totalLength);

        // 计算分片
        var chunkCount = Math.Min(_maxConcurrency, (int)Math.Ceiling((double)(totalLength - existingBytes) / _chunkSize));
        var chunks = CalculateChunks(totalLength, existingBytes, chunkCount);

        // 创建临时文件
        await using var fileStream = new FileStream(tempFilePath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        fileStream.SetLength(totalLength);

        // 下载统计
        var downloadedBytes = existingBytes;
        var startTime = DateTime.Now;
        var lastReportTime = startTime;
        var lastReportBytes = existingBytes;
        var lockObj = new object();

        // 并行下载各分片
        var tasks = chunks.Select(async chunk =>
        {
            await DownloadChunkAsync(url, fileStream, chunk, cancellationToken, bytesDownloaded =>
            {
                lock (lockObj)
                {
                    downloadedBytes += bytesDownloaded;
                    var now = DateTime.Now;
                    var elapsed = now - lastReportTime;

                    // 每100ms报告一次进度
                    if (elapsed.TotalMilliseconds >= 100)
                    {
                        var bytesPerSecond = (long)((downloadedBytes - lastReportBytes) / elapsed.TotalSeconds);
                        var remaining = totalLength - downloadedBytes;
                        var estimatedTime = bytesPerSecond > 0 ? (TimeSpan?)TimeSpan.FromSeconds((double)remaining / bytesPerSecond) : null;

                        progressCallback?.Invoke(new DownloadProgress
                        {
                            BytesDownloaded = downloadedBytes,
                            TotalBytes = totalLength,
                            ProgressPercentage = (double)downloadedBytes / totalLength * 100,
                            BytesPerSecond = bytesPerSecond,
                            EstimatedTimeRemaining = estimatedTime
                        });

                        lastReportTime = now;
                        lastReportBytes = downloadedBytes;
                    }
                }
            });
        }).ToList();

        await Task.WhenAll(tasks);

        // 下载完成，重命名文件
        fileStream.Close();
        File.Move(tempFilePath, destPath, true);
        File.Delete(tempInfoPath);

        // 最终进度报告
        progressCallback?.Invoke(new DownloadProgress
        {
            BytesDownloaded = totalLength,
            TotalBytes = totalLength,
            ProgressPercentage = 100
        });
    }

    /// <summary>
    /// 计算下载分片
    /// </summary>
    private List<(long Start, long End)> CalculateChunks(long totalLength, long existingBytes, int chunkCount)
    {
        var chunks = new List<(long Start, long End)>();
        var remainingBytes = totalLength - existingBytes;
        var chunkSize = remainingBytes / chunkCount;

        for (int i = 0; i < chunkCount; i++)
        {
            var start = existingBytes + i * chunkSize;
            var end = i == chunkCount - 1 ? totalLength - 1 : start + chunkSize - 1;
            chunks.Add((start, end));
        }

        return chunks;
    }

    /// <summary>
    /// 下载单个分片
    /// </summary>
    private async Task DownloadChunkAsync(
        string url,
        FileStream fileStream,
        (long Start, long End) chunk,
        CancellationToken cancellationToken,
        Action<int> onBytesDownloaded)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(chunk.Start, chunk.End);

        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[_bufferSize];

        // 移动到正确位置
        fileStream.Position = chunk.Start;

        int bytesRead;
        while ((bytesRead = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            onBytesDownloaded(bytesRead);
        }
    }

    /// <summary>
    /// 单线程下载
    /// </summary>
    private async Task DownloadSingleThreadAsync(
        string url,
        string destPath,
        string tempFilePath,
        string tempInfoPath,
        long totalLength,
        long existingBytes,
        Action<DownloadProgress>? progressCallback,
        CancellationToken cancellationToken)
    {
        // 保存下载信息
        if (totalLength > 0)
        {
            await SaveDownloadInfoAsync(tempInfoPath, url, totalLength);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (existingBytes > 0)
        {
            request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(existingBytes, null);
        }

        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var contentLength = response.Content.Headers.ContentLength ?? 0;
        if (totalLength <= 0)
        {
            totalLength = existingBytes + contentLength;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var fileStream = new FileStream(tempFilePath, FileMode.Append, FileAccess.Write, FileShare.None);

        var buffer = new byte[_bufferSize];
        var downloadedBytes = existingBytes;
        var startTime = DateTime.Now;
        var lastReportTime = startTime;
        var lastReportBytes = existingBytes;

        int bytesRead;
        while ((bytesRead = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            downloadedBytes += bytesRead;

            var now = DateTime.Now;
            var elapsed = now - lastReportTime;

            // 每100ms报告一次进度
            if (elapsed.TotalMilliseconds >= 100)
            {
                var bytesPerSecond = (long)((downloadedBytes - lastReportBytes) / elapsed.TotalSeconds);
                var remaining = totalLength - downloadedBytes;
                var estimatedTime = bytesPerSecond > 0 && totalLength > 0 ? (TimeSpan?)TimeSpan.FromSeconds((double)remaining / bytesPerSecond) : null;

                progressCallback?.Invoke(new DownloadProgress
                {
                    BytesDownloaded = downloadedBytes,
                    TotalBytes = totalLength,
                    ProgressPercentage = totalLength > 0 ? (double)downloadedBytes / totalLength * 100 : -1,
                    BytesPerSecond = bytesPerSecond,
                    EstimatedTimeRemaining = estimatedTime
                });

                lastReportTime = now;
                lastReportBytes = downloadedBytes;
            }
        }

        // 下载完成，重命名文件
        fileStream.Close();
        File.Move(tempFilePath, destPath, true);
        if (File.Exists(tempInfoPath))
        {
            File.Delete(tempInfoPath);
        }

        // 最终进度报告
        progressCallback?.Invoke(new DownloadProgress
        {
            BytesDownloaded = downloadedBytes,
            TotalBytes = totalLength > 0 ? totalLength : downloadedBytes,
            ProgressPercentage = 100
        });
    }

    /// <summary>
    /// 保存下载信息
    /// </summary>
    private static async Task SaveDownloadInfoAsync(string infoPath, string url, long totalLength)
    {
        var info = $"{url}|{totalLength}";
        await File.WriteAllTextAsync(infoPath, info);
    }

    /// <summary>
    /// 读取下载信息
    /// </summary>
    private static async Task<(string Url, long TotalLength)> ReadDownloadInfoAsync(string infoPath)
    {
        var info = await File.ReadAllTextAsync(infoPath);
        var parts = info.Split('|');
        return (parts[0], long.Parse(parts[1]));
    }

    /// <summary>
    /// 清理未完成的下载临时文件
    /// </summary>
    /// <param name="destPath">目标文件路径</param>
    public static void CleanupTempFiles(string destPath)
    {
        var tempFilePath = destPath + ".downloading";
        var tempInfoPath = destPath + ".info";

        if (File.Exists(tempFilePath))
        {
            File.Delete(tempFilePath);
        }

        if (File.Exists(tempInfoPath))
        {
            File.Delete(tempInfoPath);
        }
    }

    /// <summary>
    /// 检查是否存在未完成的下载
    /// </summary>
    /// <param name="destPath">目标文件路径</param>
    /// <returns>如果存在未完成的下载返回true，否则返回false</returns>
    public static bool HasIncompleteDownload(string destPath)
    {
        var tempFilePath = destPath + ".downloading";
        var tempInfoPath = destPath + ".info";
        return File.Exists(tempFilePath) && File.Exists(tempInfoPath);
    }

    /// <summary>
    /// 获取已下载的字节数
    /// </summary>
    /// <param name="destPath">目标文件路径</param>
    /// <returns>已下载的字节数，如果没有未完成的下载则返回0</returns>
    public static long GetDownloadedBytes(string destPath)
    {
        var tempFilePath = destPath + ".downloading";
        if (File.Exists(tempFilePath))
        {
            return new FileInfo(tempFilePath).Length;
        }
        return 0;
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _httpClient.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}