using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EchoCL.Core.Version;

/// <summary>
/// 版本管理核心类
/// 提供版本清单获取、版本信息查询、版本下载和本地版本管理功能
/// </summary>
public static class VersionManager
{
    #region 常量定义

    /// <summary>
    /// 官方版本清单API地址
    /// </summary>
    private const string VersionManifestUrl = "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json";

    /// <summary>
    /// 版本JSON文件下载基础URL
    /// </summary>
    private const string VersionJsonBaseUrl = "https://piston-meta.mojang.com/v1/versions/";

    /// <summary>
    /// 库文件下载基础URL
    /// </summary>
    private const string LibraryBaseUrl = "https://libraries.minecraft.net/";

    /// <summary>
    /// 资源文件下载基础URL
    /// </summary>
    private const string AssetBaseUrl = "https://resources.download.minecraft.net/";

    #endregion

    #region HTTP客户端

    /// <summary>
    /// 共享的HTTP客户端实例
    /// </summary>
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromMinutes(30)
    };

    #endregion

    #region 公共方法

    /// <summary>
    /// 异步获取官方版本清单
    /// </summary>
    /// <returns>版本清单对象</returns>
    /// <exception cref="HttpRequestException">网络请求失败时抛出</exception>
    public static async Task<VersionManifest?> GetVersionManifestAsync()
    {
        try
        {
            var response = await HttpClient.GetStringAsync(VersionManifestUrl);
            return JsonSerializer.Deserialize<VersionManifest>(response, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (Exception ex)
        {
            throw new HttpRequestException($"获取版本清单失败: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 异步获取指定版本的详细信息
    /// </summary>
    /// <param name="versionId">版本ID</param>
    /// <returns>版本详细信息对象</returns>
    /// <exception cref="ArgumentException">版本ID为空时抛出</exception>
    /// <exception cref="HttpRequestException">网络请求失败时抛出</exception>
    public static async Task<VersionInfo?> GetVersionInfoAsync(string versionId)
    {
        if (string.IsNullOrWhiteSpace(versionId))
            throw new ArgumentException("版本ID不能为空", nameof(versionId));

        try
        {
            // 首先从版本清单获取版本URL
            var manifest = await GetVersionManifestAsync();
            var versionEntry = manifest?.Versions.FirstOrDefault(v => v.Id == versionId);

            string versionJsonUrl;
            if (versionEntry?.Url != null)
            {
                versionJsonUrl = versionEntry.Url;
            }
            else
            {
                // 如果版本清单中没有找到，尝试直接构建URL
                versionJsonUrl = $"{VersionJsonBaseUrl}{versionId}.json";
            }

            var response = await HttpClient.GetStringAsync(versionJsonUrl);
            return JsonSerializer.Deserialize<VersionInfo>(response, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (Exception ex)
        {
            throw new HttpRequestException($"获取版本 {versionId} 信息失败: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 获取本地已安装的版本列表
    /// </summary>
    /// <param name="gamePath">游戏根目录路径</param>
    /// <returns>本地版本ID列表</returns>
    /// <exception cref="ArgumentException">游戏路径为空时抛出</exception>
    public static List<string> GetLocalVersions(string gamePath)
    {
        if (string.IsNullOrWhiteSpace(gamePath))
            throw new ArgumentException("游戏路径不能为空", nameof(gamePath));

        var versions = new List<string>();
        var versionsPath = Path.Combine(gamePath, "versions");

        if (!Directory.Exists(versionsPath))
            return versions;

        foreach (var versionDir in Directory.GetDirectories(versionsPath))
        {
            var versionId = Path.GetFileName(versionDir);
            var versionJson = Path.Combine(versionDir, $"{versionId}.json");

            if (File.Exists(versionJson))
            {
                versions.Add(versionId);
            }
        }

        return versions;
    }

    /// <summary>
    /// 检查指定版本是否已安装
    /// </summary>
    /// <param name="versionId">版本ID</param>
    /// <param name="gamePath">游戏根目录路径</param>
    /// <returns>是否已安装</returns>
    public static bool IsVersionInstalled(string versionId, string gamePath)
    {
        if (string.IsNullOrWhiteSpace(versionId) || string.IsNullOrWhiteSpace(gamePath))
            return false;

        var versionJson = Path.Combine(gamePath, "versions", versionId, $"{versionId}.json");
        var versionJar = Path.Combine(gamePath, "versions", versionId, $"{versionId}.jar");

        return File.Exists(versionJson) && File.Exists(versionJar);
    }

    /// <summary>
    /// 从本地JSON文件加载版本信息
    /// </summary>
    /// <param name="jsonPath">版本JSON文件的完整路径</param>
    /// <returns>版本详细信息对象</returns>
    /// <exception cref="FileNotFoundException">文件不存在时抛出</exception>
    /// <exception cref="InvalidOperationException">解析失败时抛出</exception>
    public static async Task<VersionInfo?> LoadVersionInfoAsync(string jsonPath)
    {
        if (!File.Exists(jsonPath))
            throw new FileNotFoundException($"版本JSON文件不存在: {jsonPath}");

        try
        {
            var jsonContent = await File.ReadAllTextAsync(jsonPath);
            return JsonSerializer.Deserialize<VersionInfo>(jsonContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"解析版本JSON文件失败: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// 删除本地版本
    /// </summary>
    /// <param name="versionId">版本ID</param>
    /// <param name="gamePath">游戏根目录路径</param>
    /// <returns>是否删除成功</returns>
    /// <exception cref="ArgumentException">参数为空时抛出</exception>
    public static bool DeleteVersion(string versionId, string gamePath)
    {
        if (string.IsNullOrWhiteSpace(versionId))
            throw new ArgumentException("版本ID不能为空", nameof(versionId));

        if (string.IsNullOrWhiteSpace(gamePath))
            throw new ArgumentException("游戏路径不能为空", nameof(gamePath));

        try
        {
            var versionPath = Path.Combine(gamePath, "versions", versionId);

            if (Directory.Exists(versionPath))
            {
                Directory.Delete(versionPath, recursive: true);
                return true;
            }

            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// 异步下载指定版本（包括客户端jar、依赖库、natives、资源索引）
    /// </summary>
    /// <param name="versionId">版本ID</param>
    /// <param name="gamePath">游戏根目录路径</param>
    /// <param name="progressCallback">进度回调函数（当前步骤，总步骤，当前步骤描述）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <exception cref="ArgumentException">参数无效时抛出</exception>
    /// <exception cref="InvalidOperationException">下载失败时抛出</exception>
    public static async Task DownloadVersionAsync(
        string versionId,
        string gamePath,
        Action<int, int, string>? progressCallback = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(versionId))
            throw new ArgumentException("版本ID不能为空", nameof(versionId));

        if (string.IsNullOrWhiteSpace(gamePath))
            throw new ArgumentException("游戏路径不能为空", nameof(gamePath));

        // 获取版本信息
        progressCallback?.Invoke(0, 5, "正在获取版本信息...");
        var versionInfo = await GetVersionInfoAsync(versionId);

        if (versionInfo == null)
            throw new InvalidOperationException($"无法获取版本 {versionId} 的信息");

        // 创建版本目录
        var versionPath = Path.Combine(gamePath, "versions", versionId);
        Directory.CreateDirectory(versionPath);

        // 步骤1: 下载并保存版本JSON
        progressCallback?.Invoke(1, 5, "正在保存版本配置文件...");
        await SaveVersionJsonAsync(versionInfo, versionPath, cancellationToken);

        // 步骤2: 下载客户端JAR
        progressCallback?.Invoke(2, 5, "正在下载客户端文件...");
        await DownloadClientJarAsync(versionInfo, versionPath, cancellationToken);

        // 步骤3: 下载依赖库和Natives
        progressCallback?.Invoke(3, 5, "正在下载依赖库文件...");
        await DownloadLibrariesAsync(versionInfo, gamePath, cancellationToken);

        // 步骤4: 下载资源索引
        progressCallback?.Invoke(4, 5, "正在下载资源文件索引...");
        await DownloadAssetIndexAsync(versionInfo, gamePath, cancellationToken);

        progressCallback?.Invoke(5, 5, "版本下载完成！");
    }

    #endregion

    #region 私有方法

    /// <summary>
    /// 保存版本JSON文件
    /// </summary>
    private static async Task SaveVersionJsonAsync(VersionInfo versionInfo, string versionPath, CancellationToken cancellationToken)
    {
        var jsonPath = Path.Combine(versionPath, $"{versionInfo.Id}.json");
        var jsonContent = JsonSerializer.Serialize(versionInfo, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        });

        await File.WriteAllTextAsync(jsonPath, jsonContent, cancellationToken);
    }

    /// <summary>
    /// 下载客户端JAR文件
    /// </summary>
    private static async Task DownloadClientJarAsync(VersionInfo versionInfo, string versionPath, CancellationToken cancellationToken)
    {
        if (versionInfo.Downloads?.Client == null)
            throw new InvalidOperationException("版本信息中缺少客户端下载信息");

        var clientDownload = versionInfo.Downloads.Client;
        var jarPath = Path.Combine(versionPath, $"{versionInfo.Id}.jar");

        await DownloadFileAsync(clientDownload.Url!, jarPath, clientDownload.Sha1, cancellationToken);
    }

    /// <summary>
    /// 下载所有依赖库和Natives
    /// </summary>
    private static async Task DownloadLibrariesAsync(VersionInfo versionInfo, string gamePath, CancellationToken cancellationToken)
    {
        var librariesPath = Path.Combine(gamePath, "libraries");
        Directory.CreateDirectory(librariesPath);

        foreach (var library in versionInfo.Libraries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // 检查库是否适用于当前平台
            if (!IsLibraryAllowedForCurrentPlatform(library))
                continue;

            // 下载普通库
            if (library.Downloads?.Artifact != null)
            {
                var artifact = library.Downloads.Artifact;
                var libraryPath = Path.Combine(librariesPath, artifact.Path ?? GetLibraryPath(library.Name!) ?? "");

                if (!string.IsNullOrEmpty(libraryPath) && libraryPath != librariesPath)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(libraryPath)!);
                    await DownloadFileAsync(artifact.Url!, libraryPath, artifact.Sha1, cancellationToken);
                }
            }

            // 下载Native库
            if (library.Natives != null && library.Downloads?.Classifiers != null)
            {
                var nativeKey = GetNativeKey();
                if (nativeKey != null && library.Natives.TryGetValue(nativeKey, out var classifierSuffix))
                {
                    // 处理 ${arch} 占位符
                    classifierSuffix = classifierSuffix.Replace("${arch}", RuntimeInformation.ProcessArchitecture.ToString().ToLower());

                    if (library.Downloads.Classifiers.TryGetValue(classifierSuffix, out var classifier))
                    {
                        var nativePath = Path.Combine(librariesPath, classifier.Path!);
                        Directory.CreateDirectory(Path.GetDirectoryName(nativePath)!);

                        // 下载并解压native库
                        var tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
                        await DownloadFileAsync(classifier.Url!, tempPath, classifier.Sha1, cancellationToken);

                        // 解压native库到版本目录
                        ExtractNatives(tempPath, Path.Combine(gamePath, "versions", versionInfo.Id!));
                        File.Delete(tempPath);
                    }
                }
            }
        }
    }

    /// <summary>
    /// 下载资源索引文件
    /// </summary>
    private static async Task DownloadAssetIndexAsync(VersionInfo versionInfo, string gamePath, CancellationToken cancellationToken)
    {
        if (versionInfo.AssetIndex == null)
            return;

        var assetsPath = Path.Combine(gamePath, "assets", "indexes");
        Directory.CreateDirectory(assetsPath);

        var indexPath = Path.Combine(assetsPath, $"{versionInfo.AssetIndex.Id}.json");
        await DownloadFileAsync(versionInfo.AssetIndex.Url!, indexPath, versionInfo.AssetIndex.Sha1, cancellationToken);
    }

    /// <summary>
    /// 下载文件并验证SHA1
    /// </summary>
    private static async Task DownloadFileAsync(string url, string filePath, string? expectedSha1, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        using var response = await HttpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var fileStream = File.Create(filePath);
        await response.Content.CopyToAsync(fileStream, cancellationToken);
        fileStream.Close();

        // 验证SHA1
        if (!string.IsNullOrEmpty(expectedSha1))
        {
            using var sha1 = System.Security.Cryptography.SHA1.Create();
            using var readStream = File.OpenRead(filePath);
            var hashBytes = await sha1.ComputeHashAsync(readStream, cancellationToken);
            var actualSha1 = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();

            if (!string.Equals(actualSha1, expectedSha1, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(filePath);
                throw new InvalidOperationException($"文件校验失败: 期望 {expectedSha1}, 实际 {actualSha1}");
            }
        }
    }

    /// <summary>
    /// 检查库是否适用于当前平台
    /// </summary>
    private static bool IsLibraryAllowedForCurrentPlatform(LibraryEntry library)
    {
        if (library.Rules == null || library.Rules.Count == 0)
            return true;

        bool allowed = false;
        foreach (var rule in library.Rules)
        {
            bool matchesOs = rule.Os == null || IsCurrentOs(rule.Os);

            if (rule.Action == "allow")
            {
                if (matchesOs)
                    allowed = true;
            }
            else if (rule.Action == "disallow")
            {
                if (matchesOs)
                    allowed = false;
            }
        }

        return allowed;
    }

    /// <summary>
    /// 检查当前操作系统是否匹配规则
    /// </summary>
    private static bool IsCurrentOs(OsRule osRule)
    {
        if (string.IsNullOrEmpty(osRule.Name))
            return true;

        string currentOs = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "windows" :
                           RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "linux" :
                           RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "osx" : "unknown";

        if (!string.Equals(currentOs, osRule.Name, StringComparison.OrdinalIgnoreCase))
            return false;

        // 检查架构
        if (!string.IsNullOrEmpty(osRule.Arch))
        {
            string currentArch = RuntimeInformation.ProcessArchitecture.ToString().ToLower();
            if (!string.Equals(currentArch, osRule.Arch, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    /// <summary>
    /// 获取当前平台的Native键名
    /// </summary>
    private static string? GetNativeKey()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return "windows";
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            return "linux";
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return "osx";
        return null;
    }

    /// <summary>
    /// 根据Maven坐标生成库文件路径
    /// </summary>
    private static string? GetLibraryPath(string mavenName)
    {
        if (string.IsNullOrEmpty(mavenName))
            return null;

        var parts = mavenName.Split(':');
        if (parts.Length < 3)
            return null;

        var group = parts[0].Replace('.', '/');
        var artifact = parts[1];
        var version = parts[2];

        return $"{group}/{artifact}/{version}/{artifact}-{version}.jar";
    }

    /// <summary>
    /// 解压Native库文件
    /// </summary>
    private static void ExtractNatives(string zipPath, string targetPath)
    {
        Directory.CreateDirectory(targetPath);

        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            // 跳过META-INF目录
            if (entry.FullName.StartsWith("META-INF", StringComparison.OrdinalIgnoreCase))
                continue;

            var destinationPath = Path.Combine(targetPath, entry.FullName);

            // 确保目标目录存在
            var directory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            // 如果是文件则解压
            if (!string.IsNullOrEmpty(entry.Name))
            {
                entry.ExtractToFile(destinationPath, overwrite: true);
            }
        }
    }

    #endregion
}