namespace EchoCL.Core.Mod;

/// <summary>
/// 模组加载器类型枚举
/// 定义支持的Minecraft模组加载器类型
/// </summary>
public enum ModLoaderType
{
    /// <summary>
    /// 原版Minecraft，无模组加载器
    /// </summary>
    Vanilla,

    /// <summary>
    /// Fabric模组加载器
    /// 轻量级、现代化的模组加载器，支持最新版本Minecraft
    /// </summary>
    Fabric,

    /// <summary>
    /// NeoForge模组加载器
    /// Forge的分支版本，提供更好的性能和现代化API
    /// </summary>
    NeoForge,

    /// <summary>
    /// Forge模组加载器
    /// 经典的模组加载器，拥有庞大的模组生态系统
    /// </summary>
    Forge,

    /// <summary>
    /// Quilt模组加载器
    /// Fabric的分支版本，提供更多功能和改进
    /// </summary>
    Quilt
}