using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EchoCL.Core.Version;

/// <summary>
/// 资源索引文件模型
/// </summary>
public class AssetIndex
{
    [JsonPropertyName("objects")]
    public Dictionary<string, AssetObject> Objects { get; set; } = new();
}

/// <summary>
/// 资源对象
/// </summary>
public class AssetObject
{
    [JsonPropertyName("hash")]
    public string? Hash { get; set; }

    [JsonPropertyName("size")]
    public long Size { get; set; }
}

/// <summary>
/// 资源下载进度信息
/// </summary>
public class AssetDownloadProgress
{
    public int DownloadedCount { get; init; }
    public int TotalCount { get; init; }
    public long DownloadedBytes { get; init; }
    public long TotalBytes { get; init; }
    public string? CurrentFile { get; init; }
    public double ProgressPercentage { get; init; }
}

/// <summary>
/// 资源管理器
/// 负责资源索引的加载、资源文件的下载和验证
/// </summary>
public static class AssetManager
{
    private const string AssetBaseUrl = "https://resources.download.minecraft.net/";
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromMinutes(30)
    };

    /// <summary>
    /// 从本地文件加载资源索引
    /// </summary>
    public static async Task<AssetIndex?> LoadAssetIndexAsync(string indexPath)
    {
        if (!File.Exists(indexPath))
            return null;

        try
        {
            var json = await File.ReadAllTextAsync(indexPath);
            return JsonSerializer.Deserialize<AssetIndex>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 获取资源对象的本地路径
    /// </summary>
    public static string GetAssetPath(string assetsPath, string hash)
    {
        if (string.IsNullOrEmpty(hash) || hash.Length < 2)
            return string.Empty;

        var prefix = hash.Substring(0, 2);
        return Path.Combine(assetsPath, "objects", prefix, hash);
    }

    /// <summary>
    /// 获取资源对象的下载URL
    /// </summary>
    public static string GetAssetUrl(string hash)
    {
        if (string.IsNullOrEmpty(hash) || hash.Length < 2)
            return string.Empty;

        var prefix = hash.Substring(0, 2);
        return $"{AssetBaseUrl}{prefix}/{hash}";
    }

    /// <summary>
    /// 检查资源文件是否存在且完整
    /// </summary>
    public static bool IsAssetValid(string assetsPath, AssetObject asset)
    {
        if (asset.Hash == null)
            return false;

        var filePath = GetAssetPath(assetsPath, asset.Hash);
        if (!File.Exists(filePath))
            return false;

        var fileInfo = new FileInfo(filePath);
        return fileInfo.Length == asset.Size;
    }

    /// <summary>
    /// 下载所有缺失的资源文件
    /// </summary>
    public static async Task DownloadAssetsAsync(
        string assetsPath,
        AssetIndex assetIndex,
        Action<AssetDownloadProgress>? progressCallback = null,
        int maxConcurrency = 8,
        CancellationToken cancellationToken = default)
    {
        var objectsPath = Path.Combine(assetsPath, "objects");
        Directory.CreateDirectory(objectsPath);

        var allAssets = assetIndex.Objects.Values.ToList();
        var totalCount = allAssets.Count;
        var totalBytes = allAssets.Sum(a => a.Size);

        var missingAssets = allAssets.Where(a => !IsAssetValid(assetsPath, a)).ToList();
        var downloadedCount = totalCount - missingAssets.Count;
        var downloadedBytes = allAssets.Where(a => IsAssetValid(assetsPath, a)).Sum(a => a.Size);

        if (missingAssets.Count == 0)
        {
            progressCallback?.Invoke(new AssetDownloadProgress
            {
                DownloadedCount = totalCount,
                TotalCount = totalCount,
                DownloadedBytes = totalBytes,
                TotalBytes = totalBytes,
                ProgressPercentage = 100
            });
            return;
        }

        var lockObj = new object();
        var currentIndex = 0;

        var tasks = Enumerable.Range(0, maxConcurrency).Select(async _ =>
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                AssetObject? currentAsset = null;
                int localIndex = 0;

                lock (lockObj)
                {
                    if (currentIndex < missingAssets.Count)
                    {
                        currentAsset = missingAssets[currentIndex];
                        localIndex = currentIndex;
                        currentIndex++;
                    }
                }

                if (currentAsset == null || currentAsset.Hash == null)
                    break;

                try
                {
                    var filePath = GetAssetPath(assetsPath, currentAsset.Hash);
                    var url = GetAssetUrl(currentAsset.Hash);

                    var fileDir = Path.GetDirectoryName(filePath);
                    if (!string.IsNullOrEmpty(fileDir))
                        Directory.CreateDirectory(fileDir);

                    using var response = await HttpClient.GetAsync(url, cancellationToken);
                    response.EnsureSuccessStatusCode();

                    await using var fileStream = File.Create(filePath);
                    await response.Content.CopyToAsync(fileStream, cancellationToken);
                    fileStream.Close();

                    lock (lockObj)
                    {
                        downloadedCount++;
                        downloadedBytes += currentAsset.Size;

                        progressCallback?.Invoke(new AssetDownloadProgress
                        {
                            DownloadedCount = downloadedCount,
                            TotalCount = totalCount,
                            DownloadedBytes = downloadedBytes,
                            TotalBytes = totalBytes,
                            CurrentFile = currentAsset.Hash,
                            ProgressPercentage = (double)downloadedBytes / totalBytes * 100
                        });
                    }
                }
                catch
                {
                    // 忽略单个文件下载失败，继续下载其他文件
                }
            }
        });

        await Task.WhenAll(tasks);

        progressCallback?.Invoke(new AssetDownloadProgress
        {
            DownloadedCount = downloadedCount,
            TotalCount = totalCount,
            DownloadedBytes = downloadedBytes,
            TotalBytes = totalBytes,
            ProgressPercentage = 100
        });
    }

    /// <summary>
    /// 计算资源总大小
    /// </summary>
    public static long GetTotalSize(AssetIndex assetIndex)
    {
        return assetIndex.Objects.Values.Sum(a => a.Size);
    }

    /// <summary>
    /// 计算已下载的资源大小
    /// </summary>
    public static long GetDownloadedSize(string assetsPath, AssetIndex assetIndex)
    {
        return assetIndex.Objects.Values
            .Where(a => IsAssetValid(assetsPath, a))
            .Sum(a => a.Size);
    }
}
