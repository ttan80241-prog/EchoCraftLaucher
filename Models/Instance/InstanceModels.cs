namespace EchoCL.Models.Instance;

public enum ModLoaderType
{
    Vanilla,
    Fabric,
    Forge,
    NeoForge,
    Quilt,
    LiteLoader
}

public class GameInstance
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string VersionId { get; set; } = string.Empty;
    public ModLoaderType ModLoader { get; set; } = ModLoaderType.Vanilla;
    public string? ModLoaderVersion { get; set; }
    public string GameDir { get; set; } = string.Empty;
    public string? JavaPath { get; set; }
    public string? IconPath { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime LastPlayedAt { get; set; }
    public long PlayTimeSeconds { get; set; }
    public InstanceConfig Config { get; set; } = new();
    public bool IsFavorite { get; set; }
    public string? Group { get; set; }

    public string PlayTimeFormatted
    {
        get
        {
            var ts = TimeSpan.FromSeconds(PlayTimeSeconds);
            return $"{(int)ts.TotalHours}小时{ts.Minutes}分钟";
        }
    }
}

public class InstanceConfig
{
    public int MaxMemory { get; set; } = 4096;
    public int MinMemory { get; set; } = 512;
    public string? GcType { get; set; } = "G1GC";
    public string? CustomJvmArgs { get; set; }
    public string? CustomGameArgs { get; set; }
    public int WindowWidth { get; set; } = 854;
    public int WindowHeight { get; set; } = 480;
    public bool Fullscreen { get; set; }
    public bool Borderless { get; set; }
    public string? ServerAddress { get; set; }
    public int ServerPort { get; set; } = 25565;
    public bool AutoConnectServer { get; set; }
    public string? AccountId { get; set; }
    public bool IsolateGameDir { get; set; } = true;
    public string? NativesDir { get; set; }
    public bool EnableMemoryOptimizer { get; set; }
    public List<JavaAgentConfig> JavaAgents { get; set; } = new();
    public Dictionary<string, string> SystemProperties { get; set; } = new();
}

public class JavaAgentConfig
{
    public string Path { get; set; } = string.Empty;
    public string? Arguments { get; set; }
    public bool Enabled { get; set; } = true;
}

public class SaveInfo
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ModifiedAt { get; set; }
    public long SizeBytes { get; set; }
    public string? IconPath { get; set; }
    public string GameVersion { get; set; } = string.Empty;
    public string? LevelName { get; set; }
    public string? GameMode { get; set; }

    public string SizeFormatted => Helpers.FileHelper.FormatFileSize(SizeBytes);
}

public class ModpackManifest
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string MinecraftVersion { get; set; } = string.Empty;
    public ModLoaderType ModLoader { get; set; }
    public string? ModLoaderVersion { get; set; }
    public string? Description { get; set; }
    public List<ModpackMod> Mods { get; set; } = new();
    public List<ModpackFile> Overrides { get; set; } = new();
}

public class ModpackMod
{
    public string Name { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public string FileId { get; set; } = string.Empty;
    public string? DownloadUrl { get; set; }
    public string? Sha1 { get; set; }
    public string? FileName { get; set; }
    public bool Required { get; set; } = true;
    public bool ClientOnly { get; set; }
    public bool ServerOnly { get; set; }
}

public class ModpackFile
{
    public string Path { get; set; } = string.Empty;
    public string SourcePath { get; set; } = string.Empty;
    public long Size { get; set; }
}
