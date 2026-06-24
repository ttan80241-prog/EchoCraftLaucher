using System.IO;

namespace EchoCL.Configs;

public class AppConfig
{
    // 基础设置
    public string Language { get; set; } = "zh-CN";
    public string Theme { get; set; } = "Light";
    public string ThemeColor { get; set; } = "#0078D4";
    public bool FollowSystemTheme { get; set; } = true;
    public bool UiDarkMode { get; set; }

    // 背景设置
    public string? BackgroundImage { get; set; }
    public double BackgroundOpacity { get; set; } = 1.0;
    public double BackgroundBlur { get; set; }
    public bool BackgroundColorful { get; set; }

    // 字体设置
    public string FontFamily { get; set; } = "Segoe UI";
    public double FontSize { get; set; } = 14;
    public string MotdFontFamily { get; set; } = "Segoe UI";

    // 窗口设置
    public double WindowWidth { get; set; } = 1200;
    public double WindowHeight { get; set; } = 720;
    public bool Topmost { get; set; }
    public bool SingleInstance { get; set; } = true;
    public bool MinimizeOnLaunch { get; set; }
    public bool RestoreOnExit { get; set; } = true;
    public bool EnableTrayIcon { get; set; } = true;
    public bool LockWindowSize { get; set; }
    public bool ShowLauncherLogo { get; set; } = true;
    public bool ShowLaunchingHint { get; set; } = true;

    // Logo设置
    public int LogoType { get; set; } = 1;
    public string? LogoText { get; set; } = "EchoCL";
    public string? LogoImage { get; set; }
    public bool LogoLeftAlign { get; set; }

    // 主页设置
    public int HomepageType { get; set; } = 3;
    public string? HomepageCustomUrl { get; set; }
    public string HomepagePreset { get; set; } = "McNews";

    // 高级材质
    public bool UiBlur { get; set; }
    public double UiBlurValue { get; set; } = 20;
    public int UiBlurType { get; set; }
    public double UiBlurSamplingRate { get; set; } = 50;
    public double UiLauncherOpacity { get; set; } = 100;

    // 音乐设置
    public double MusicVolume { get; set; } = 50;
    public bool MusicRandom { get; set; }
    public bool MusicAuto { get; set; }
    public bool MusicStartInGame { get; set; }
    public bool MusicStopInGame { get; set; }
    public bool MusicSMTC { get; set; }
    public string MusicPath { get; set; } = "";

    // 路径设置
    public string GameRootPath { get; set; } = GetDefaultGamePath();
    public string LauncherDataPath { get; set; } = GetDefaultLauncherPath();
    public string JreStoragePath { get; set; } = GetDefaultJrePath();
    public string BackupPath { get; set; } = GetDefaultBackupPath();
    public string InstancePath { get; set; } = GetDefaultInstancePath();
    public string LogPath { get; set; } = GetDefaultLogPath();
    public string DownloadPath { get; set; } = GetDefaultDownloadPath();
    public string ModPath { get; set; } = GetDefaultModPath();
    public string ResourcePackPath { get; set; } = GetDefaultResourcePackPath();
    public string ShaderPackPath { get; set; } = GetDefaultShaderPackPath();
    public string SavesPath { get; set; } = GetDefaultSavesPath();
    public string ScreenshotPath { get; set; } = GetDefaultScreenshotPath();

    // 下载设置
    public string DefaultDownloadMirror { get; set; } = "BMCLAPI";
    public int MaxDownloadThreads { get; set; } = 8;
    public bool EnableBreakpointResume { get; set; } = true;
    public long DownloadSpeedLimit { get; set; }
    public bool AutoCleanCache { get; set; }
    public int CacheCleanDays { get; set; } = 30;

    // 代理设置
    public string? ProxyType { get; set; }
    public string? ProxyHost { get; set; }
    public int ProxyPort { get; set; }
    public string? ProxyUsername { get; set; }
    public string? ProxyPassword { get; set; }

    // 热键设置
    public string HotkeyLaunchGame { get; set; } = "";
    public string HotkeySwitchAccount { get; set; } = "";
    public string HotkeyOpenModPage { get; set; } = "";
    public string HotkeyNewInstance { get; set; } = "";
    public string HotkeyOpenSettings { get; set; } = "";

    // 统计与更新
    public bool EnableAnonymousStats { get; set; } = false;
    public bool EnableCrashReportUpload { get; set; } = false;
    public bool EnableAutoUpdate { get; set; } = true;
    public bool EnableUpdatePreRelease { get; set; } = false;

    // Java设置
    public string? DefaultJavaPath { get; set; }
    public int DefaultMinMemory { get; set; } = 2048;
    public int DefaultMaxMemory { get; set; } = 4096;
    public string? GcType { get; set; } = "G1GC";
    public string? CustomVmArgs { get; set; }
    public string? CustomGameArgs { get; set; }

    // 日志设置
    public int DpiScale { get; set; } = 100;
    public bool EnableLogPanel { get; set; } = true;
    public bool EnableLogColors { get; set; } = true;
    public string? LogLevel { get; set; } = "Info";
    public bool EnableMultiInstance { get; set; } = false;
    public bool AutoUpdate { get; set; } = true;

    // 功能隐藏设置
    public bool HiddenPageDownload { get; set; }
    public bool HiddenPageSetup { get; set; }
    public bool HiddenPageTools { get; set; }
    public bool HiddenSetupLaunch { get; set; }
    public bool HiddenSetupJava { get; set; }
    public bool HiddenSetupGameManage { get; set; }
    public bool HiddenSetupGameLink { get; set; }
    public bool HiddenSetupUI { get; set; }
    public bool HiddenSetupLanguage { get; set; }
    public bool HiddenSetupMisc { get; set; }
    public bool HiddenSetupUpdate { get; set; }
    public bool HiddenSetupAbout { get; set; }
    public bool HiddenSetupFeedback { get; set; }
    public bool HiddenSetupLog { get; set; }
    public bool HiddenToolsGameLink { get; set; }
    public bool HiddenToolsTest { get; set; }
    public bool HiddenVersionEdit { get; set; }
    public bool HiddenVersionExport { get; set; }
    public bool HiddenVersionSave { get; set; }
    public bool HiddenVersionScreenshot { get; set; }
    public bool HiddenVersionMod { get; set; }
    public bool HiddenVersionResourcePack { get; set; }
    public bool HiddenVersionShader { get; set; }
    public bool HiddenVersionSchematic { get; set; }
    public bool HiddenVersionServer { get; set; }
    public bool HiddenFunctionSelect { get; set; }
    public bool HiddenFunctionModUpdate { get; set; }
    public bool HiddenFunctionHidden { get; set; }

    private static string GetDefaultGamePath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
    }

    private static string GetDefaultLauncherPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL");
    }

    private static string GetDefaultJrePath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "jre");
    }

    private static string GetDefaultBackupPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "backup");
    }

    private static string GetDefaultInstancePath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "instances");
    }

    private static string GetDefaultLogPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "logs");
    }

    private static string GetDefaultDownloadPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "downloads");
    }

    private static string GetDefaultModPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "mods");
    }

    private static string GetDefaultResourcePackPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "resourcepacks");
    }

    private static string GetDefaultShaderPackPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "shaderpacks");
    }

    private static string GetDefaultSavesPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "saves");
    }

    private static string GetDefaultScreenshotPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "screenshots");
    }
}

