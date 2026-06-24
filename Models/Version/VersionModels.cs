namespace EchoCL.Models.Version;

public class VersionManifest
{
    public LatestVersionInfo Latest { get; set; } = new();
    public List<VersionItem> Versions { get; set; } = new();
}

public class LatestVersionInfo
{
    public string Release { get; set; } = string.Empty;
    public string Snapshot { get; set; } = string.Empty;
}

public class VersionItem
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public DateTime ReleaseTime { get; set; }
    public DateTime Time { get; set; }
    public string Sha1 { get; set; } = string.Empty;
    public int ComplianceLevel { get; set; }
}

public class VersionInfo
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? InheritsFrom { get; set; }
    public string Jar { get; set; } = string.Empty;
    public string MainClass { get; set; } = string.Empty;
    public string Assets { get; set; } = string.Empty;
    public AssetIndexInfo AssetIndex { get; set; } = new();
    public List<LibraryInfo> Libraries { get; set; } = new();
    public MinecraftArguments Arguments { get; set; } = new();
    public string LoggingFile { get; set; } = string.Empty;
    public string MinimumLauncherVersion { get; set; } = string.Empty;
    public DateTime ReleaseTime { get; set; }
    public DateTime Time { get; set; }
    public VersionDownloads? Downloads { get; set; }
}

public class AssetIndexInfo
{
    public string Id { get; set; } = string.Empty;
    public string Sha1 { get; set; } = string.Empty;
    public long Size { get; set; }
    public long TotalSize { get; set; }
    public string Url { get; set; } = string.Empty;
}

public class LibraryInfo
{
    public string Name { get; set; } = string.Empty;
    public DownloadsInfo Downloads { get; set; } = new();
    public List<RuleInfo>? Rules { get; set; }
    public NativesInfo? Natives { get; set; }
    public ExtractInfo? Extract { get; set; }
    public bool IsNative => Natives != null;

    public string GetArtifactPath()
    {
        var parts = Name.Split(':');
        if (parts.Length < 3) return Name;
        var group = parts[0].Replace('.', '/');
        var artifact = parts[1];
        var version = parts[2];
        return $"{group}/{artifact}/{version}/{artifact}-{version}.jar";
    }

    public string GetNativePath()
    {
        if (Natives == null) return string.Empty;
        var parts = Name.Split(':');
        if (parts.Length < 3) return Name;
        var group = parts[0].Replace('.', '/');
        var artifact = parts[1];
        var version = parts[2];
        var classifier = Natives.Windows?.Replace("${arch}", "64") ?? string.Empty;
        return $"{group}/{artifact}/{version}/{artifact}-{version}-{classifier}.jar";
    }
}

public class DownloadsInfo
{
    public ArtifactInfo? Artifact { get; set; }
    public Dictionary<string, ArtifactInfo>? Classifiers { get; set; }
}

public class ArtifactInfo
{
    public string Path { get; set; } = string.Empty;
    public string Sha1 { get; set; } = string.Empty;
    public long Size { get; set; }
    public string Url { get; set; } = string.Empty;
}

public class RuleInfo
{
    public string Action { get; set; } = string.Empty;
    public OsInfo? Os { get; set; }
    public FeaturesInfo? Features { get; set; }
}

public class OsInfo
{
    public string? Name { get; set; }
    public string? Version { get; set; }
    public string? Arch { get; set; }
}

public class FeaturesInfo
{
    public bool? IsDemoUser { get; set; }
    public bool? HasCustomResolution { get; set; }
}

public class NativesInfo
{
    public string? Linux { get; set; }
    public string? Osx { get; set; }
    public string? Windows { get; set; }
}

public class ExtractInfo
{
    public List<string>? Exclude { get; set; }
}

public class MinecraftArguments
{
    public List<ArgumentEntry> Game { get; set; } = new();
    public List<ArgumentEntry> Jvm { get; set; } = new();
}

public class ArgumentEntry
{
    public string? Value { get; set; }
    public List<string>? Values { get; set; }
    public List<RuleInfo>? Rules { get; set; }

    public bool IsSingleValue => Value != null;
    public bool IsMultiValue => Values != null && Values.Count > 0;
}

public class VersionDownloads
{
    public ArtifactInfo? Client { get; set; }
    public ArtifactInfo? Server { get; set; }
}
