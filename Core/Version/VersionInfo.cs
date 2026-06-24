using System.Text.Json.Serialization;

namespace EchoCL.Core.Version;

/// <summary>
/// 版本详细信息模型类
/// 用于表示单个 Minecraft 版本的完整信息
/// </summary>
public class VersionInfo
{
    /// <summary>
    /// 版本ID
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>
    /// 版本类型（release, snapshot, old_beta, old_alpha 等）
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>
    /// 主类名称（启动时使用的主类）
    /// </summary>
    [JsonPropertyName("mainClass")]
    public string? MainClass { get; set; }

    /// <summary>
    /// 依赖库列表
    /// </summary>
    [JsonPropertyName("libraries")]
    public List<LibraryEntry> Libraries { get; set; } = new();

    /// <summary>
    /// Natives库列表（本地库，如 LWJGL 平台相关库）
    /// </summary>
    public List<LibraryEntry> Natives => Libraries.Where(l => l.IsNative).ToList();

    /// <summary>
    /// 资源索引信息
    /// </summary>
    [JsonPropertyName("assetIndex")]
    public AssetIndexInfo? AssetIndex { get; set; }

    /// <summary>
    /// 资源索引ID
    /// </summary>
    [JsonPropertyName("assets")]
    public string? Assets { get; set; }

    /// <summary>
    /// Java版本要求信息
    /// </summary>
    [JsonPropertyName("javaVersion")]
    public JavaVersionInfo? JavaVersion { get; set; }

    /// <summary>
    /// JVM和游戏参数
    /// </summary>
    [JsonPropertyName("arguments")]
    public ArgumentsInfo? Arguments { get; set; }

    /// <summary>
    /// 旧版Minecraft参数（兼容旧版本格式）
    /// </summary>
    [JsonPropertyName("minecraftArguments")]
    public string? MinecraftArguments { get; set; }

    /// <summary>
    /// 版本发布时间
    /// </summary>
    [JsonPropertyName("releaseTime")]
    public DateTime? ReleaseTime { get; set; }

    /// <summary>
    /// 版本更新时间
    /// </summary>
    [JsonPropertyName("time")]
    public DateTime? Time { get; set; }

    /// <summary>
    /// 客户端下载信息
    /// </summary>
    [JsonPropertyName("downloads")]
    public DownloadsInfo? Downloads { get; set; }

    /// <summary>
    /// 日志配置信息
    /// </summary>
    [JsonPropertyName("logging")]
    public LoggingInfo? Logging { get; set; }
}

/// <summary>
/// 依赖库条目
/// 表示单个库文件的信息
/// </summary>
public class LibraryEntry
{
    /// <summary>
    /// 库名称（Maven坐标格式，如 "com.mojang:authlib:3.11.50"）
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>
    /// 库文件相对路径（根据名称自动生成）
    /// </summary>
    public string? Path
    {
        get
        {
            if (string.IsNullOrEmpty(Name)) return null;
            // 将 Maven 坐标转换为路径
            var parts = Name.Split(':');
            if (parts.Length < 3) return null;
            var group = parts[0].Replace('.', '/');
            var artifact = parts[1];
            var version = parts[2];
            return $"{group}/{artifact}/{version}/{artifact}-{version}.jar";
        }
    }

    /// <summary>
    /// 下载URL
    /// </summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>
    /// SHA1校验值
    /// </summary>
    [JsonPropertyName("sha1")]
    public string? Sha1 { get; set; }

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    [JsonPropertyName("size")]
    public long Size { get; set; }

    /// <summary>
    /// 是否为Native库（平台相关库）
    /// </summary>
    public bool IsNative => Natives != null && Natives.Count > 0;

    /// <summary>
    /// Native库映射（平台 -> 分类器）
    /// </summary>
    [JsonPropertyName("natives")]
    public Dictionary<string, string>? Natives { get; set; }

    /// <summary>
    /// 下载信息（包含各平台的native库）
    /// </summary>
    [JsonPropertyName("downloads")]
    public LibraryDownloads? Downloads { get; set; }

    /// <summary>
    /// 允许的平台规则
    /// </summary>
    [JsonPropertyName("rules")]
    public List<RuleEntry>? Rules { get; set; }

    /// <summary>
    /// 允许的平台列表
    /// </summary>
    public List<string> AllowedPlatforms
    {
        get
        {
            if (Rules == null || Rules.Count == 0)
                return new List<string> { "windows", "linux", "osx" };

            var platforms = new List<string>();
            foreach (var rule in Rules)
            {
                if (rule.Os != null && !string.IsNullOrEmpty(rule.Os.Name))
                {
                    if (rule.Action == "allow")
                        platforms.Add(rule.Os.Name);
                    else if (rule.Action == "disallow")
                    {
                        // 如果是禁止规则，则添加其他平台
                        var allPlatforms = new[] { "windows", "linux", "osx" };
                        platforms.AddRange(allPlatforms.Where(p => p != rule.Os.Name));
                    }
                }
            }
            return platforms.Count > 0 ? platforms : new List<string> { "windows", "linux", "osx" };
        }
    }

    /// <summary>
    /// 提取信息（用于native库解压）
    /// </summary>
    [JsonPropertyName("extract")]
    public ExtractInfo? Extract { get; set; }
}

/// <summary>
/// 规则条目
/// 用于判断库是否在特定平台可用
/// </summary>
public class RuleEntry
{
    /// <summary>
    /// 规则动作（allow 或 disallow）
    /// </summary>
    [JsonPropertyName("action")]
    public string? Action { get; set; }

    /// <summary>
    /// 操作系统限制
    /// </summary>
    [JsonPropertyName("os")]
    public OsRule? Os { get; set; }
}

/// <summary>
/// 操作系统规则
/// </summary>
public class OsRule
{
    /// <summary>
    /// 操作系统名称（windows, linux, osx）
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>
    /// 操作系统版本（正则表达式）
    /// </summary>
    [JsonPropertyName("version")]
    public string? Version { get; set; }

    /// <summary>
    /// CPU架构（x86, x64）
    /// </summary>
    [JsonPropertyName("arch")]
    public string? Arch { get; set; }
}

/// <summary>
/// 库下载信息
/// </summary>
public class LibraryDownloads
{
    /// <summary>
    /// 普通库下载信息
    /// </summary>
    [JsonPropertyName("artifact")]
    public DownloadInfo? Artifact { get; set; }

    /// <summary>
    /// 分类器下载信息（如native库）
    /// </summary>
    [JsonPropertyName("classifiers")]
    public Dictionary<string, DownloadInfo>? Classifiers { get; set; }
}

/// <summary>
/// 下载信息
/// </summary>
public class DownloadInfo
{
    /// <summary>
    /// 下载URL
    /// </summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>
    /// SHA1校验值
    /// </summary>
    [JsonPropertyName("sha1")]
    public string? Sha1 { get; set; }

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    [JsonPropertyName("size")]
    public long Size { get; set; }

    /// <summary>
    /// 相对路径
    /// </summary>
    [JsonPropertyName("path")]
    public string? Path { get; set; }
}

/// <summary>
/// 提取信息
/// </summary>
public class ExtractInfo
{
    /// <summary>
    /// 解压时要排除的文件模式列表
    /// </summary>
    [JsonPropertyName("exclude")]
    public List<string>? Exclude { get; set; }
}

/// <summary>
/// 资源索引信息
/// </summary>
public class AssetIndexInfo
{
    /// <summary>
    /// 资源索引ID
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>
    /// 资源索引文件SHA1
    /// </summary>
    [JsonPropertyName("sha1")]
    public string? Sha1 { get; set; }

    /// <summary>
    /// 资源索引文件大小
    /// </summary>
    [JsonPropertyName("size")]
    public long Size { get; set; }

    /// <summary>
    /// 资源索引下载URL
    /// </summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>
    /// 资源总大小
    /// </summary>
    [JsonPropertyName("totalSize")]
    public long TotalSize { get; set; }
}

/// <summary>
/// Java版本信息
/// </summary>
public class JavaVersionInfo
{
    /// <summary>
    /// Java组件类型（如 jre-legacy, java-runtime-alpha）
    /// </summary>
    [JsonPropertyName("component")]
    public string? Component { get; set; }

    /// <summary>
    /// 主要Java版本号
    /// </summary>
    [JsonPropertyName("majorVersion")]
    public int MajorVersion { get; set; }
}

/// <summary>
/// JVM和游戏参数信息
/// </summary>
public class ArgumentsInfo
{
    /// <summary>
    /// JVM参数列表
    /// </summary>
    [JsonPropertyName("jvm")]
    public List<object>? Jvm { get; set; }

    /// <summary>
    /// 游戏参数列表
    /// </summary>
    [JsonPropertyName("game")]
    public List<object>? Game { get; set; }
}

/// <summary>
/// 参数规则（带条件的参数）
/// </summary>
public class ArgumentRule
{
    /// <summary>
    /// 规则列表
    /// </summary>
    [JsonPropertyName("rules")]
    public List<RuleEntry>? Rules { get; set; }

    /// <summary>
    /// 参数值
    /// </summary>
    [JsonPropertyName("value")]
    public object? Value { get; set; }
}

/// <summary>
/// 下载信息集合
/// </summary>
public class DownloadsInfo
{
    /// <summary>
    /// 客户端下载信息
    /// </summary>
    [JsonPropertyName("client")]
    public DownloadInfo? Client { get; set; }

    /// <summary>
    /// 服务端下载信息
    /// </summary>
    [JsonPropertyName("server")]
    public DownloadInfo? Server { get; set; }
}

/// <summary>
/// 日志配置信息
/// </summary>
public class LoggingInfo
{
    /// <summary>
    /// 客户端日志配置
    /// </summary>
    [JsonPropertyName("client")]
    public ClientLoggingInfo? Client { get; set; }
}

/// <summary>
/// 客户端日志配置
/// </summary>
public class ClientLoggingInfo
{
    /// <summary>
    /// 日志参数
    /// </summary>
    [JsonPropertyName("argument")]
    public string? Argument { get; set; }

    /// <summary>
    /// 日志配置文件信息
    /// </summary>
    [JsonPropertyName("file")]
    public LogFileInfo? File { get; set; }

    /// <summary>
    /// 日志类型
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }
}

/// <summary>
/// 日志文件信息
/// </summary>
public class LogFileInfo
{
    /// <summary>
    /// 日志配置文件ID
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>
    /// 文件SHA1
    /// </summary>
    [JsonPropertyName("sha1")]
    public string? Sha1 { get; set; }

    /// <summary>
    /// 文件大小
    /// </summary>
    [JsonPropertyName("size")]
    public long Size { get; set; }

    /// <summary>
    /// 下载URL
    /// </summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }
}