using System.Text.Json.Serialization;

namespace EchoCL.Core.Version;

/// <summary>
/// 版本清单模型类
/// 用于表示 Minecraft 官方版本清单数据
/// </summary>
public class VersionManifest
{
    /// <summary>
    /// 最新正式版本信息
    /// </summary>
    [JsonPropertyName("latest")]
    public LatestVersionInfo? Latest { get; set; }

    /// <summary>
    /// 所有可用版本列表
    /// </summary>
    [JsonPropertyName("versions")]
    public List<VersionEntry> Versions { get; set; } = new();

    /// <summary>
    /// 最新正式版本ID
    /// </summary>
    public string? LatestReleaseId => Latest?.Release;

    /// <summary>
    /// 最新快照版本ID
    /// </summary>
    public string? LatestSnapshotId => Latest?.Snapshot;
}

/// <summary>
/// 最新版本信息
/// 包含最新正式版和快照版的ID
/// </summary>
public class LatestVersionInfo
{
    /// <summary>
    /// 最新正式版本ID
    /// </summary>
    [JsonPropertyName("release")]
    public string? Release { get; set; }

    /// <summary>
    /// 最新快照版本ID
    /// </summary>
    [JsonPropertyName("snapshot")]
    public string? Snapshot { get; set; }
}

/// <summary>
/// 版本条目
/// 表示版本清单中的单个版本信息
/// </summary>
public class VersionEntry
{
    /// <summary>
    /// 版本ID（如 "1.20.4", "23w51b" 等）
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>
    /// 版本类型（release, snapshot, old_beta, old_alpha 等）
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>
    /// 版本JSON文件的下载URL
    /// </summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>
    /// 版本发布时间（ISO 8601格式）
    /// </summary>
    [JsonPropertyName("time")]
    public DateTime? Time { get; set; }

    /// <summary>
    /// 版本实际发布时间（ISO 8601格式）
    /// </summary>
    [JsonPropertyName("releaseTime")]
    public DateTime? ReleaseTime { get; set; }

    /// <summary>
    /// 版本JSON文件的SHA1校验值
    /// </summary>
    [JsonPropertyName("sha1")]
    public string? Sha1 { get; set; }

    /// <summary>
    /// 版本合规性级别（用于判断版本是否可用）
    /// </summary>
    [JsonPropertyName("complianceLevel")]
    public int ComplianceLevel { get; set; }
}