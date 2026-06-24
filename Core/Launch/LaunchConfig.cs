using EchoCL.Core.Auth;

namespace EchoCL.Core.Launch;

/// <summary>
/// 启动配置模型类
/// 包含游戏启动所需的所有配置信息
/// </summary>
public class LaunchConfig
{
    /// <summary>
    /// 游戏根路径（.minecraft目录）
    /// 包含游戏的所有资源、版本、库文件等
    /// </summary>
    public string GamePath { get; set; } = string.Empty;

    /// <summary>
    /// 版本ID
    /// 指定要启动的Minecraft版本，如 "1.20.1" 或 "1.20.1-Fabric"
    /// </summary>
    public string VersionId { get; set; } = string.Empty;

    /// <summary>
    /// Java可执行文件路径
    /// 指定用于启动游戏的Java虚拟机路径，如 "C:\Program Files\Java\bin\java.exe"
    /// </summary>
    public string JavaPath { get; set; } = string.Empty;

    /// <summary>
    /// 最小内存（MB）
    /// JVM启动时的最小堆内存大小，默认为512MB
    /// </summary>
    public int MinMemory { get; set; } = 512;

    /// <summary>
    /// 最大内存（MB）
    /// JVM可使用的最大堆内存大小，默认为2048MB
    /// </summary>
    public int MaxMemory { get; set; } = 2048;

    /// <summary>
    /// 游戏窗口宽度
    /// 游戏启动时的窗口宽度（像素），默认为854
    /// </summary>
    public int Width { get; set; } = 854;

    /// <summary>
    /// 游戏窗口高度
    /// 游戏启动时的窗口高度（像素），默认为480
    /// </summary>
    public int Height { get; set; } = 480;

    /// <summary>
    /// 是否全屏
    /// 游戏是否以全屏模式启动，默认为false
    /// </summary>
    public bool IsFullscreen { get; set; } = false;

    /// <summary>
    /// 账号信息
    /// 用于游戏启动时的身份验证，包含用户名、UUID、访问令牌等
    /// </summary>
    public Account Account { get; set; } = new Account();

    /// <summary>
    /// 自动连接服务器地址（可选）
    /// 游戏启动后自动连接的服务器地址，如 "mc.example.com:25565"
    /// 如果为空则不自动连接
    /// </summary>
    public string? ServerAddress { get; set; }

    /// <summary>
    /// 自定义JVM参数列表
    /// 除标准参数外额外添加的JVM参数，如 "-Dfile.encoding=UTF-8"
    /// </summary>
    public List<string> JvmArguments { get; set; } = new();

    /// <summary>
    /// Natives库路径（可选）
    /// 本地库（如LWJGL）的存放目录
    /// 如果为空，默认使用版本目录下的natives子目录
    /// </summary>
    public string? NativesPath { get; set; }

    /// <summary>
    /// 是否启用演示模式
    /// 演示模式下游戏会有时间限制和功能限制，默认为false
    /// </summary>
    public bool EnableDemo { get; set; } = false;

    /// <summary>
    /// 获取版本目录路径
    /// 根据游戏根路径和版本ID计算版本目录的完整路径
    /// </summary>
    /// <returns>版本目录路径</returns>
    public string GetVersionPath()
    {
        return System.IO.Path.Combine(GamePath, "versions", VersionId);
    }

    /// <summary>
    /// 获取版本JSON文件路径
    /// 根据游戏根路径和版本ID计算版本JSON文件的完整路径
    /// </summary>
    /// <returns>版本JSON文件路径</returns>
    public string GetVersionJsonPath()
    {
        return System.IO.Path.Combine(GetVersionPath(), $"{VersionId}.json");
    }

    /// <summary>
    /// 获取客户端JAR文件路径
    /// 根据游戏根路径和版本ID计算客户端JAR文件的完整路径
    /// </summary>
    /// <returns>客户端JAR文件路径</returns>
    public string GetClientJarPath()
    {
        return System.IO.Path.Combine(GetVersionPath(), $"{VersionId}.jar");
    }

    /// <summary>
    /// 获取库文件目录路径
    /// 库文件存放的根目录，包含所有依赖库
    /// </summary>
    /// <returns>库文件目录路径</returns>
    public string GetLibrariesPath()
    {
        return System.IO.Path.Combine(GamePath, "libraries");
    }

    /// <summary>
    /// 获取资源目录路径
    /// 游戏资源文件（如纹理、声音等）存放的目录
    /// </summary>
    /// <returns>资源目录路径</returns>
    public string GetAssetsPath()
    {
        return System.IO.Path.Combine(GamePath, "assets");
    }
}