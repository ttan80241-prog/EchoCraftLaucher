namespace EchoCL.Models.Mod;

public enum ModLoaderSide
{
    Universal,
    Client,
    Server
}

public enum ModReleaseType
{
    Release,
    Beta,
    Alpha
}

public class ModInfo
{
    public string ModId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Author { get; set; }
    public string? Website { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public bool Enabled { get; set; } = true;
    public List<string> Dependencies { get; set; } = new();
    public List<string> Conflicts { get; set; } = new();
    public List<string> MixinTargets { get; set; } = new();
    public string? LoadAfter { get; set; }
    public string? LoadBefore { get; set; }
    public int LoadOrder { get; set; }
    public string? Category { get; set; }
    public string? ProjectId { get; set; }
    public ModLoaderSide Side { get; set; } = ModLoaderSide.Universal;
    public bool HasMixins => MixinTargets.Count > 0;

    public string SizeFormatted => Helpers.FileHelper.FormatFileSize(FileSize);
}

public class ModrinthMod
{
    public string Id { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Body { get; set; }
    public string ProjectType { get; set; } = string.Empty;
    public string IconUrl { get; set; } = string.Empty;
    public string Team { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime Published { get; set; }
    public DateTime Updated { get; set; }
    public int Downloads { get; set; }
    public int Followers { get; set; }
    public List<string> Categories { get; set; } = new();
    public List<string> Versions { get; set; } = new();
    public List<string> GameVersions { get; set; } = new();
    public List<string> Loaders { get; set; } = new();
    public LicenseInfo? License { get; set; }
    public List<GalleryItem>? Gallery { get; set; }
}

public class ModrinthVersion
{
    public string Id { get; set; } = string.Empty;
    public string ProjectId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string VersionNumber { get; set; } = string.Empty;
    public string? Changelog { get; set; }
    public ModReleaseType ReleaseType { get; set; } = ModReleaseType.Release;
    public DateTime DatePublished { get; set; }
    public int Downloads { get; set; }
    public List<string> GameVersions { get; set; } = new();
    public List<string> Loaders { get; set; } = new();
    public List<ModFile> Files { get; set; } = new();
    public List<ModDependency> Dependencies { get; set; } = new();
}

public class ModFile
{
    public string Url { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public bool Primary { get; set; }
    public long Size { get; set; }
    public string Sha1 { get; set; } = string.Empty;
    public string Sha512 { get; set; } = string.Empty;
}

public class ModDependency
{
    public string? VersionId { get; set; }
    public string? ProjectId { get; set; }
    public string? FileName { get; set; }
    public string DependencyType { get; set; } = string.Empty;
    public bool Required => DependencyType == "required";
    public bool Optional => DependencyType == "optional";
    public bool Incompatible => DependencyType == "incompatible";
}

public class CurseForgeMod
{
    public int Id { get; set; }
    public int GameId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public int Downloads { get; set; }
    public int PopularityScore { get; set; }
    public long DateCreated { get; set; }
    public long DateModified { get; set; }
    public long DateReleased { get; set; }
    public List<Category> Categories { get; set; } = new();
    public List<GameVersionLatestFile> LatestFilesIndexes { get; set; } = new();
    public Logo? Logo { get; set; }
    public int ClassId { get; set; }
}

public class Category
{
    public int Id { get; set; }
    public int GameId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string IconUrl { get; set; } = string.Empty;
}

public class GameVersionLatestFile
{
    public string GameVersion { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public int FileId { get; set; }
    public string ReleaseType { get; set; } = string.Empty;
    public string GameVersionFlavor { get; set; } = string.Empty;
}

public class Logo
{
    public string Url { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
}

public class ModConflict
{
    public ModInfo ModA { get; set; } = null!;
    public ModInfo ModB { get; set; } = null!;
    public ConflictType Type { get; set; }
    public List<string> Details { get; set; } = new();
    public ConflictSeverity Severity { get; set; }
    public string? SuggestedFix { get; set; }
}

public enum ConflictType
{
    MixinOverlap,
    DuplicateId,
    DependencyMissing,
    VersionMismatch,
    LoadOrderIssue,
    CoreModConflict
}

public enum ConflictSeverity
{
    Low,
    Medium,
    High,
    Critical
}

public class ModCategory
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int ModCount { get; set; }
}

public class LicenseInfo
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public class GalleryItem
{
    public string Url { get; set; } = string.Empty;
    public bool Featured { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
}
