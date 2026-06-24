using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace EchoCL.Core.Mod;

/// <summary>
/// NeoForge模组适配类
/// 提供NeoForge模组加载器的版本获取、安装和配置功能
/// </summary>
public class NeoForgeAdapter
{
    /// <summary>
    /// NeoForge Maven API地址，用于获取版本列表
    /// </summary>
    private const string NeoForgeMavenApiUrl = "https://maven.neoforged.net/api/maven/versions/releases/neoforge";

    /// <summary>
    /// NeoForge Maven仓库基础URL
    /// </summary>
    private const string MavenBaseUrl = "https://maven.neoforged.net/releases";

    /// <summary>
    /// NeoForge官方API地址，用于获取版本元数据
    /// </summary>
    private const string NeoForgeApiUrl = "https://maven.neoforged.net/api/maven/details/releases/neoforge";

    /// <summary>
    /// HTTP客户端实例，用于发送API请求
    /// </summary>
    private readonly HttpClient _httpClient;

    /// <summary>
    /// 构造函数，初始化HTTP客户端
    /// </summary>
    public NeoForgeAdapter()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "EchoCL/1.0");
    }

    /// <summary>
    /// 构造函数，使用指定的HTTP客户端
    /// </summary>
    /// <param name="httpClient">自定义HTTP客户端实例</param>
    public NeoForgeAdapter(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// 异步获取指定Minecraft版本的NeoForge版本列表
    /// 从Maven API获取版本信息并筛选匹配指定MC版本的版本
    /// </summary>
    /// <param name="minecraftVersion">Minecraft版本号，如"1.20.1"</param>
    /// <returns>匹配的NeoForge版本列表</returns>
    /// <exception cref="HttpRequestException">当网络请求失败时抛出</exception>
    public async Task<List<NeoForgeVersion>> GetNeoForgeVersionsAsync(string minecraftVersion)
    {
        // 发送GET请求获取版本列表
        var response = await _httpClient.GetAsync(NeoForgeMavenApiUrl);
        response.EnsureSuccessStatusCode();

        // 读取并解析JSON响应
        var jsonContent = await response.Content.ReadAsStringAsync();
        var versionResponse = JsonSerializer.Deserialize<NeoForgeVersionResponse>(jsonContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (versionResponse?.Versions == null)
        {
            return new List<NeoForgeVersion>();
        }

        // 筛选匹配指定MC版本的NeoForge版本
        var result = new List<NeoForgeVersion>();
        foreach (var version in versionResponse.Versions)
        {
            // NeoForge版本格式: 1.20.1-47.1.70 或 47.1.70
            // 需要解析并匹配MC版本
            var neoForgeVersion = ParseNeoForgeVersion(version, minecraftVersion);
            if (neoForgeVersion != null)
            {
                result.Add(neoForgeVersion);
            }
        }

        // 按版本号降序排序
        return result.OrderByDescending(v => v.VersionNumber).ToList();
    }

    /// <summary>
    /// 解析NeoForge版本字符串，提取版本信息
    /// </summary>
    /// <param name="versionString">版本字符串</param>
    /// <param name="minecraftVersion">目标Minecraft版本</param>
    /// <returns>解析后的NeoForge版本信息，如果不匹配则返回null</returns>
    private NeoForgeVersion? ParseNeoForgeVersion(string versionString, string minecraftVersion)
    {
        // 格式1: 1.20.1-47.1.70 (新格式，包含MC版本)
        // 格式2: 47.1.70 (旧格式，需要额外判断)
        var parts = versionString.Split('-');

        if (parts.Length == 2)
        {
            // 新格式: MC版本-NeoForge版本
            if (parts[0] == minecraftVersion)
            {
                return new NeoForgeVersion
                {
                    Version = versionString,
                    MinecraftVersion = parts[0],
                    NeoForgeVersionNumber = parts[1],
                    VersionNumber = ParseVersionNumber(parts[1])
                };
            }
        }
        else if (parts.Length == 1)
        {
            // 旧格式: 仅NeoForge版本号
            // 需要根据版本号推断MC版本
            var mcVersion = InferMinecraftVersion(versionString);
            if (mcVersion == minecraftVersion)
            {
                return new NeoForgeVersion
                {
                    Version = versionString,
                    MinecraftVersion = mcVersion,
                    NeoForgeVersionNumber = versionString,
                    VersionNumber = ParseVersionNumber(versionString)
                };
            }
        }

        return null;
    }

    /// <summary>
    /// 根据NeoForge版本号推断对应的Minecraft版本
    /// </summary>
    /// <param name="neoForgeVersion">NeoForge版本号</param>
    /// <returns>推断的Minecraft版本</returns>
    private string InferMinecraftVersion(string neoForgeVersion)
    {
        // NeoForge版本号与MC版本的对应关系
        // 47.x.x -> 1.20.1
        // 46.x.x -> 1.20
        // 45.x.x -> 1.19.4
        // 44.x.x -> 1.19.3
        // 43.x.x -> 1.19.2
        // 42.x.x -> 1.19.1
        // 41.x.x -> 1.19
        var majorVersion = neoForgeVersion.Split('.').FirstOrDefault();
        if (int.TryParse(majorVersion, out var major))
        {
            return major switch
            {
                >= 47 and < 50 => "1.20.1",
                >= 45 and < 47 => "1.19.4",
                >= 44 and < 45 => "1.19.3",
                >= 43 and < 44 => "1.19.2",
                >= 42 and < 43 => "1.19.1",
                >= 41 and < 42 => "1.19",
                _ => string.Empty
            };
        }

        return string.Empty;
    }

    /// <summary>
    /// 将版本字符串解析为可比较的版本号
    /// </summary>
    /// <param name="version">版本字符串</param>
    /// <returns>版本号数组</returns>
    private int[] ParseVersionNumber(string version)
    {
        var parts = version.Split('.');
        var result = new int[4];
        for (var i = 0; i < Math.Min(parts.Length, 4); i++)
        {
            if (int.TryParse(parts[i], out var num))
            {
                result[i] = num;
            }
        }
        return result;
    }

    /// <summary>
    /// 异步安装NeoForge模组加载器到指定游戏目录
    /// 包括下载安装程序、解析依赖库、生成版本JSON等步骤
    /// </summary>
    /// <param name="gamePath">游戏根目录路径</param>
    /// <param name="minecraftVersion">Minecraft版本号</param>
    /// <param name="neoForgeVersion">NeoForge版本号</param>
    /// <param name="progressCallback">安装进度回调函数，参数为进度百分比(0-100)和状态描述</param>
    /// <returns>安装是否成功</returns>
    /// <exception cref="ArgumentException">当参数无效时抛出</exception>
    /// <exception cref="HttpRequestException">当网络请求失败时抛出</exception>
    public async Task<bool> InstallNeoForgeAsync(
        string gamePath,
        string minecraftVersion,
        string neoForgeVersion,
        Action<int, string>? progressCallback = null)
    {
        // 参数验证
        ArgumentException.ThrowIfNullOrEmpty(gamePath, nameof(gamePath));
        ArgumentException.ThrowIfNullOrEmpty(minecraftVersion, nameof(minecraftVersion));
        ArgumentException.ThrowIfNullOrEmpty(neoForgeVersion, nameof(neoForgeVersion));

        try
        {
            // 步骤1: 获取版本JSON (10%)
            progressCallback?.Invoke(10, "正在获取NeoForge版本配置...");
            var versionJson = await GetNeoForgeVersionJsonAsync(minecraftVersion, neoForgeVersion);

            // 步骤2: 解析依赖库 (30%)
            progressCallback?.Invoke(30, "正在解析依赖库...");
            var libraries = ParseNeoForgeLibraries(versionJson);

            // 步骤3: 下载依赖库 (30%-90%)
            progressCallback?.Invoke(30, "正在下载NeoForge依赖库...");
            await DownloadNeoForgeLibrariesAsync(gamePath, libraries, (progress, status) =>
            {
                // 将下载进度映射到30%-90%范围
                progressCallback?.Invoke(30 + (int)(progress * 0.6), status);
            });

            // 步骤4: 保存版本JSON (95%)
            progressCallback?.Invoke(95, "正在保存版本配置...");
            var versionName = BuildVersionName(minecraftVersion, neoForgeVersion);
            var versionDir = Path.Combine(gamePath, "versions", versionName);
            Directory.CreateDirectory(versionDir);

            var versionJsonPath = Path.Combine(versionDir, $"{versionName}.json");
            await File.WriteAllTextAsync(versionJsonPath, versionJson);

            // 完成 (100%)
            progressCallback?.Invoke(100, "NeoForge安装完成！");
            return true;
        }
        catch (Exception ex)
        {
            progressCallback?.Invoke(-1, $"安装失败: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 构建版本名称
    /// </summary>
    /// <param name="minecraftVersion">Minecraft版本</param>
    /// <param name="neoForgeVersion">NeoForge版本</param>
    /// <returns>版本名称</returns>
    private string BuildVersionName(string minecraftVersion, string neoForgeVersion)
    {
        // 如果版本字符串已包含MC版本，直接使用
        if (neoForgeVersion.Contains('-'))
        {
            return $"neoforge-{neoForgeVersion}";
        }
        return $"neoforge-{minecraftVersion}-{neoForgeVersion}";
    }

    /// <summary>
    /// 从NeoForge API获取版本JSON配置
    /// </summary>
    /// <param name="minecraftVersion">Minecraft版本号</param>
    /// <param name="neoForgeVersion">NeoForge版本号</param>
    /// <returns>版本JSON字符串</returns>
    private async Task<string> GetNeoForgeVersionJsonAsync(string minecraftVersion, string neoForgeVersion)
    {
        // 构建版本JSON URL
        // NeoForge的版本JSON存储在Maven仓库中
        var versionName = neoForgeVersion.Contains('-') ? neoForgeVersion : $"{minecraftVersion}-{neoForgeVersion}";
        var url = $"{MavenBaseUrl}/neoforge/{versionName}/neoforge-{versionName}.json";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    /// <summary>
    /// 解析NeoForge版本JSON中的依赖库信息
    /// 提取所有需要下载的库文件信息
    /// </summary>
    /// <param name="versionJson">版本JSON字符串</param>
    /// <returns>依赖库信息列表</returns>
    public List<NeoForgeLibrary> ParseNeoForgeLibraries(string versionJson)
    {
        var libraries = new List<NeoForgeLibrary>();

        using var jsonDoc = JsonDocument.Parse(versionJson);
        var root = jsonDoc.RootElement;

        if (root.TryGetProperty("libraries", out var librariesElement))
        {
            foreach (var libraryElement in librariesElement.EnumerateArray())
            {
                var library = new NeoForgeLibrary();

                // 解析库名称
                if (libraryElement.TryGetProperty("name", out var nameElement))
                {
                    library.Name = nameElement.GetString() ?? string.Empty;
                }

                // 解析下载信息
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

                // 解析Maven下载信息（备用）
                if (string.IsNullOrEmpty(library.Url) &&
                    libraryElement.TryGetProperty("url", out var directUrlElement))
                {
                    library.Url = directUrlElement.GetString() ?? string.Empty;
                }

                libraries.Add(library);
            }
        }

        return libraries;
    }

    /// <summary>
    /// 获取NeoForge的主启动类名称
    /// NeoForge使用特定的启动类进行游戏启动
    /// </summary>
    /// <returns>NeoForge客户端主类全限定名</returns>
    public string GetNeoForgeMainClass()
    {
        // NeoForge 1.20.2+ 使用新的启动类
        return "net.neoforged.neoforge.client.Main";
    }

    /// <summary>
    /// 构建NeoForge启动所需的ClassPath
    /// 包括所有依赖库的JAR文件路径
    /// </summary>
    /// <param name="gamePath">游戏根目录路径</param>
    /// <param name="version">版本名称</param>
    /// <returns>ClassPath字符串，各路径以系统路径分隔符连接</returns>
    public string BuildNeoForgeClassPath(string gamePath, string version)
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
        var libraries = ParseNeoForgeLibraries(versionJson);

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

        // 处理classifier（如果存在）
        var fileName = parts.Length > 3
            ? $"{artifact}-{version}-{parts[3]}.jar"
            : $"{artifact}-{version}.jar";

        return Path.Combine(gamePath, "libraries", group, artifact, version, fileName);
    }

    /// <summary>
    /// 异步下载NeoForge所需的所有依赖库文件
    /// </summary>
    /// <param name="gamePath">游戏根目录</param>
    /// <param name="libraries">依赖库列表</param>
    /// <param name="progressCallback">下载进度回调</param>
    private async Task DownloadNeoForgeLibrariesAsync(
        string gamePath,
        List<NeoForgeLibrary> libraries,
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

                    try
                    {
                        var fileBytes = await _httpClient.GetByteArrayAsync(library.Url);
                        await File.WriteAllBytesAsync(libraryPath, fileBytes);
                    }
                    catch (Exception ex)
                    {
                        // 记录下载失败但继续处理其他库
                        progressCallback?.Invoke(-1, $"下载失败: {library.Name} - {ex.Message}");
                    }
                }

                downloadedCount++;
            }
        }

        progressCallback?.Invoke(100, "依赖库下载完成");
    }
}

/// <summary>
/// NeoForge版本信息
/// 包含版本号、对应的Minecraft版本等信息
/// </summary>
public class NeoForgeVersion
{
    /// <summary>
    /// 完整版本字符串
    /// </summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// 对应的Minecraft版本
    /// </summary>
    public string MinecraftVersion { get; set; } = string.Empty;

    /// <summary>
    /// NeoForge版本号（不含MC版本）
    /// </summary>
    public string NeoForgeVersionNumber { get; set; } = string.Empty;

    /// <summary>
    /// 解析后的版本号数组，用于版本比较
    /// </summary>
    public int[] VersionNumber { get; set; } = Array.Empty<int>();
}

/// <summary>
/// NeoForge依赖库信息
/// 包含库的名称、下载URL、校验和和文件大小
/// </summary>
public class NeoForgeLibrary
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

/// <summary>
/// NeoForge版本API响应结构
/// 用于反序列化Maven API返回的版本列表
/// </summary>
internal class NeoForgeVersionResponse
{
    /// <summary>
    /// 版本号列表
    /// </summary>
    [JsonPropertyName("versions")]
    public List<string>? Versions { get; set; }
}