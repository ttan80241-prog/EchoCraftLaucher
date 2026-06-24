namespace EchoCL.Models.Launch;

public class LaunchSettings
{
    public string VersionId { get; set; } = string.Empty;
    public string GameDir { get; set; } = string.Empty;
    public string AssetsDir { get; set; } = string.Empty;
    public string JavaPath { get; set; } = string.Empty;
    public string? NativesDir { get; set; }
    public int MaxMemory { get; set; } = 4096;
    public int MinMemory { get; set; } = 512;
    public string PlayerName { get; set; } = string.Empty;
    public string PlayerUuid { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public string UserType { get; set; } = "mojang";
    public string AssetIndex { get; set; } = string.Empty;
    public string MainClass { get; set; } = string.Empty;
    public List<string> ClassPath { get; set; } = new();
    public int WindowWidth { get; set; } = 854;
    public int WindowHeight { get; set; } = 480;
    public bool Fullscreen { get; set; }
    public bool Borderless { get; set; }
    public string? ServerAddress { get; set; }
    public int ServerPort { get; set; } = 25565;
    public string? CustomJvmArgs { get; set; }
    public string? CustomGameArgs { get; set; }
    public string LauncherName { get; set; } = "EchoCL";
    public string LauncherVersion { get; set; } = "1.0.0";
    public string GcType { get; set; } = "G1GC";
    public Dictionary<string, string> SystemProperties { get; set; } = new();
    public List<JavaAgentConfig> JavaAgents { get; set; } = new();
    public bool IsDemo { get; set; }
}

public class JavaAgentConfig
{
    public string Path { get; set; } = string.Empty;
    public string? Arguments { get; set; }
    public bool Enabled { get; set; } = true;
}

public class GameProcessInfo
{
    public int ProcessId { get; set; }
    public string VersionId { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public TimeSpan RunTime => DateTime.Now - StartTime;
    public bool IsRunning { get; set; }
    public string? LogFile { get; set; }
    public string GameDir { get; set; } = string.Empty;

    public string RunTimeFormatted
    {
        get
        {
            var ts = RunTime;
            return $"{ts.Hours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
        }
    }
}

public enum LogLevel
{
    Info,
    Warn,
    Error,
    Debug,
    Fatal
}

public class LogMessage
{
    public DateTime Time { get; set; } = DateTime.Now;
    public LogLevel Level { get; set; } = LogLevel.Info;
    public string Message { get; set; } = string.Empty;
    public string? Source { get; set; }
    public string? ThreadName { get; set; }
    public string TimeFormatted => Time.ToString("HH:mm:ss");
}

public class CrashReport
{
    public string Version { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string FullLog { get; set; } = string.Empty;
    public DateTime CrashTime { get; set; } = DateTime.Now;
    public List<string> SuspiciousMods { get; set; } = new();
    public string? SuspectedCause { get; set; }
    public string? SuggestedFix { get; set; }
    public string? StackTraceSummary { get; set; }
}
