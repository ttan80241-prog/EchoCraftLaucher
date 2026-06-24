using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EchoCL.Core.Mod;

/// <summary>
/// Fabric模组适配类
/// 提供Fabric模组加载器的版本获取、安装和配置功能
/// </summary>
public class FabricAdapter
{
    /// <summary>
    /// Fabric官方Meta API地址
    /// </summary>
    private const string FabricMetaApiUrl = "https://meta.fabricmc.net/v2/versions/loader";

    /// <summary>
    /// Maven仓库基础URL
    /// </summary>
    private const string MavenBaseUrl = "https://maven.fabricmc.net";

    /// <summary>
    /// HTTP客户端实例，用于发送API请求
    /// </summary>
    private readonly HttpClient _httpClient;

    /// <summary>
    /// 构造函数，初始化HTTP客户端
    /// </summary>
    public FabricAdapter()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "EchoCL/1.0");
    }

    /// <summary>
    /// 构造函数，使用指定的HTTP客户端
    /// </summary>
    /// <param name="httpClient">自定义HTTP客户端实例</param>
    public FabricAdapter(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// 异步获取Fabric Loader版本列表
    /// 从Fabric官方Meta API获取所有可用的Loader版本信息
    /// </summary>
    /// <returns>Fabric Loader版本信息列表</returns>
    /// <exception cref="HttpRequestException">当网络请求失败时抛出</exception>
    public async Task<List<FabricLoaderVersion>> GetFabricLoaderVersionsAsync()
    {
        // 发送GET请求获取版本列表
        var response = await _httpClient.GetAsync(FabricMetaApiUrl);
        response.EnsureSuccessStatusCode();

        // 读取并解析JSON响应
        var jsonContent = await response.Content.ReadAsStringAsync();
        var versions = JsonSerializer.Deserialize<List<FabricLoaderVersion>>(jsonContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        return versions ?? new List<FabricLoaderVersion>();
    }

    /// <summary>
    /// 异步获取最新的稳定版Fabric Loader版本
    /// 从版本列表中筛选稳定版本并返回最新一个
    /// </summary>
    /// <returns>最新的稳定版Loader版本信息，如果没有稳定版本则返回null</returns>
    public async Task<FabricLoaderVersion?> GetLatestLoaderVersionAsync()
    {
        // 获取所有版本
        var versions = await GetFabricLoaderVersionsAsync();

        // 筛选稳定版本并返回最新的
        return versions.FirstOrDefault(v => v.Stable);
    }

    /// <summary>
    /// 异步安装Fabric模组加载器到指定游戏目录
    /// 包括下载Loader JAR文件、解析依赖库、生成版本JSON等步骤
    /// </summary>
    /// <param name="gamePath">游戏根目录路径</param>
    /// <param name="minecraftVersion">Minecraft版本号</param>
    /// <param name="loaderVersion">Fabric Loader版本号</param>
    /// <param name="progressCallback">安装进度回调函数，参数为进度百分比(0-100)和状态描述</param>
    /// <returns>安装是否成功</returns>
    /// <exception cref="ArgumentException">当参数无效时抛出</exception>
    /// <exception cref="HttpRequestException">当网络请求失败时抛出</exception>
    public async Task<bool> InstallFabricAsync(
        string gamePath,
        string minecraftVersion,
        string loaderVersion,
        Action<int, string>? progressCallback = null)
    {
        // 参数验证
        ArgumentException.ThrowIfNullOrEmpty(gamePath, nameof(gamePath));
        ArgumentException.ThrowIfNullOrEmpty(minecraftVersion, nameof(minecraftVersion));
        ArgumentException.ThrowIfNullOrEmpty(loaderVersion, nameof(loaderVersion));

        try
        {
            // 步骤1: 获取版本JSON (10%)
            progressCallback?.Invoke(10, "正在获取Fabric版本配置...");
            var versionJson = await GetFabricVersionJsonAsync(minecraftVersion, loaderVersion);

            // 步骤2: 解析依赖库 (30%)
            progressCallback?.Invoke(30, "正在解析依赖库...");
            var libraries = ParseFabricLibraries(versionJson);

            // 步骤3: 下载Loader JAR和依赖库 (30%-90%)
            progressCallback?.Invoke(30, "正在下载Fabric Loader文件...");
            await DownloadFabricLibrariesAsync(gamePath, libraries, (progress, status) =>
            {
                // 将下载进度映射到30%-90%范围
                progressCallback?.Invoke(30 + (int)(progress * 0.6), status);
            });

            // 步骤4: 保存版本JSON (95%)
            progressCallback?.Invoke(95, "正在保存版本配置...");
            var versionDir = Path.Combine(gamePath, "versions", $"fabric-loader-{loaderVersion}-{minecraftVersion}");
            Directory.CreateDirectory(versionDir);

            var versionJsonPath = Path.Combine(versionDir, $"fabric-loader-{loaderVersion}-{minecraftVersion}.json");
            await File.WriteAllTextAsync(versionJsonPath, versionJson);

            // 完成 (100%)
            progressCallback?.Invoke(100, "Fabric安装完成！");
            return true;
        }
        catch (Exception ex)
        {
            progressCallback?.Invoke(-1, $"安装失败: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 从Fabric API获取指定Minecraft版本和Loader版本的版本JSON配置
    /// </summary>
    /// <param name="minecraftVersion">Minecraft版本号</param>
    /// <param name="loaderVersion">Fabric Loader版本号</param>
    /// <returns>版本JSON字符串</returns>
    private async Task<string> GetFabricVersionJsonAsync(string minecraftVersion, string loaderVersion)
    {
        // 构建版本JSON API URL
        var url = $"{FabricMetaApiUrl}/{minecraftVersion}/{loaderVersion}/profile/json";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    /// <summary>
    /// 解析Fabric版本JSON中的依赖库信息
    /// 提取所有需要下载的库文件信息
    /// </summary>
    /// <param name="versionJson">版本JSON字符串</param>
    /// <returns>依赖库信息列表</returns>
    public List<FabricLibrary> ParseFabricLibraries(string versionJson)
    {
        var libraries = new List<FabricLibrary>();

        using var jsonDoc = JsonDocument.Parse(versionJson);
        var root = jsonDoc.RootElement;

        if (root.TryGetProperty("libraries", out var librariesElement))
        {
            foreach (var libraryElement in librariesElement.EnumerateArray())
            {
                var library = new FabricLibrary();

                // 解析库名称
                if (libraryElement.TryGetProperty("name", out var nameElement))
                {
                    library.Name = nameElement.GetString() ?? string.Empty;
                }

                // 解析下载URL
                if (libraryElement.TryGetProperty("downloads", out var downloadsElement))
                {
                    if (downloadsElement.TryGetProperty("artifact", out var artifactElement))
                    {
                        if (artifactElement.TryGetProperty("url", out var urlElement))
                        {
                            library.Url = urlElement.GetString() ?? string.Empty;
                        }
                        if (artifactElement.TryGetProperty("sha1", out var sha1Element))
                        {
                            library.Sha1 = sha1Element.GetString() ?? string.Empty;
                        }
                        if (artifactElement.TryGetProperty("size", out var sizeElement))
                        {
                            library.Size = sizeElement.GetInt64();
                        }
                    }
                }

                libraries.Add(library);
            }
        }

        return libraries;
    }

    /// <summary>
    /// 获取Fabric的主启动类名称
    /// Fabric使用Knot作为启动类
    /// </summary>
    /// <returns>Fabric客户端主类全限定名</returns>
    public string GetFabricMainClass()
    {
        return "net.fabricmc.loader.impl.launch.knot.KnotClient";
    }

    /// <summary>
    /// 构建Fabric启动所需的ClassPath
    /// 包括所有依赖库的JAR文件路径
    /// </summary>
    /// <param name="gamePath">游戏根目录路径</param>
    /// <param name="version">版本名称</param>
    /// <returns>ClassPath字符串，各路径以系统路径分隔符连接</returns>
    public string BuildFabricClassPath(string gamePath, string version)
    {
        var classPath = new List<string>();

        // 构建版本目录路径
        var versionDir = Path.Combine(gamePath, "versions", version);
        var versionJsonPath = Path.Combine(versionDir, $"{version}.json");

        if (!File.Exists(versionJsonPath))
        {
            throw new FileNotFoundException($"版本配置文件不存在: {versionJsonPath}");
        }

        // 读取版本JSON
        var versionJson = File.ReadAllText(versionJsonPath);
        var libraries = ParseFabricLibraries(versionJson);

        // 添加所有库文件到ClassPath
        foreach (var library in libraries)
        {
            if (!string.IsNullOrEmpty(library.Name))
            {
                // 根据Maven坐标构建本地路径
                var libraryPath = BuildLibraryPath(gamePath, library.Name);
                if (File.Exists(libraryPath))
                {
                    classPath.Add(libraryPath);
                }
            }
        }

        // 添加版本JAR文件
        var versionJarPath = Path.Combine(versionDir, $"{version}.jar");
        if (File.Exists(versionJarPath))
        {
            classPath.Add(versionJarPath);
        }

        return string.Join(Path.PathSeparator, classPath);
    }

    /// <summary>
    /// 根据Maven坐标构建库文件的本地存储路径
    /// </summary>
    /// <param name="gamePath">游戏根目录</param>
    /// <param name="mavenName">Maven坐标，格式为 group:artifact:version</param>
    /// <returns>本地库文件路径</returns>
    private string BuildLibraryPath(string gamePath, string mavenName)
    {
        var parts = mavenName.Split(':');
        if (parts.Length < 3) return string.Empty;

        var group = parts[0].Replace('.', Path.DirectorySeparatorChar);
        var artifact = parts[1];
        var version = parts[2];

        var fileName = $"{artifact}-{version}.jar";
        return Path.Combine(gamePath, "libraries", group, artifact, version, fileName);
    }

    /// <summary>
    /// 异步下载Fabric所需的所有依赖库文件
    /// </summary>
    /// <param name="gamePath">游戏根目录</param>
    /// <param name="libraries">依赖库列表</param>
    /// <param name="progressCallback">下载进度回调</param>
    private async Task DownloadFabricLibrariesAsync(
        string gamePath,
        List<FabricLibrary> libraries,
        Action<int, string>? progressCallback = null)
    {
        var totalLibraries = libraries.Count;
        var downloadedCount = 0;

        foreach (var library in libraries)
        {
            if (!string.IsNullOrEmpty(library.Name))
            {
                var libraryPath = BuildLibraryPath(gamePath, library.Name);

                // 确保目录存在
                var directory = Path.GetDirectoryName(libraryPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // 如果文件不存在，则下载
                if (!File.Exists(libraryPath) && !string.IsNullOrEmpty(library.Url))
                {
                    progressCallback?.Invoke(
                        (int)((double)downloadedCount / totalLibraries * 100),
                        $"正在下载: {library.Name}");

                    var fileBytes = await _httpClient.GetByteArrayAsync(library.Url);
                    await File.WriteAllBytesAsync(libraryPath, fileBytes);
                }

                downloadedCount++;
            }
        }

        progressCallback?.Invoke(100, "依赖库下载完成");
    }
}

/// <summary>
/// Fabric Loader版本信息
/// 包含版本号、稳定性和其他元数据
/// </summary>
public class FabricLoaderVersion
{
    /// <summary>
    /// Loader版本号
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// 是否为稳定版本
    /// </summary>
    [JsonPropertyName("stable")]
    public bool Stable { get; set; }
}

/// <summary>
/// Fabric依赖库信息
/// 包含库的名称、下载URL、校验和和文件大小
/// </summary>
public class FabricLibrary
{
    /// <summary>
    /// Maven坐标名称，格式为 group:artifact:version
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 下载URL地址
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// 文件SHA1校验和
    /// </summary>
    public string Sha1 { get; set; } = string.Empty;

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    public long Size { get; set; }
}