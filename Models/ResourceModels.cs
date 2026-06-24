namespace EchoCL.Models;

public enum ResourceSource
{
    Modrinth,
    CurseForge,
    RedenMC,
    McSchematic,
    ShadersMods
}

public enum ModLoader
{
    Unknown,
    Forge,
    Fabric,
    Quilt,
    NeoForge,
    Rift,
    LiteLoader,
    Vanilla
}

public enum ResourceCategory
{
    Mod,
    Modpack,
    ResourcePack,
    Shader,
    World,
    DataPack
}

public class ResourceVersion
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string VersionNumber { get; set; } = string.Empty;
    public List<ModLoader> Loaders { get; set; } = new();
    public List<string> GameVersions { get; set; } = new();
    public DateTime ReleaseDate { get; set; }
    public long FileSize { get; set; }
    public string DownloadUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Changelog { get; set; } = string.Empty;
}

public class ResourceItem
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string AuthorId { get; set; } = string.Empty;
    public string IconUrl { get; set; } = string.Empty;
    public List<string> GalleryUrls { get; set; } = new();
    public ResourceSource Source { get; set; }
    public ResourceCategory Category { get; set; }
    public List<ModLoader> Loaders { get; set; } = new();
    public List<string> GameVersions { get; set; } = new();
    public long Downloads { get; set; }
    public long Followers { get; set; }
    public string LatestVersion { get; set; } = string.Empty;
    public string License { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string PageUrl { get; set; } = string.Empty;
    public List<ResourceVersion> Versions { get; set; } = new();
    public List<string> Categories { get; set; } = new();
}

public class SearchResult
{
    public List<ResourceItem> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Offset { get; set; }
    public int Limit { get; set; }
    public ResourceSource Source { get; set; }
}

public class SearchOptions
{
    public string Query { get; set; } = string.Empty;
    public ResourceCategory? Category { get; set; }
    public List<ModLoader>? Loaders { get; set; }
    public List<string>? GameVersions { get; set; }
    public string? SortBy { get; set; }
    public int Offset { get; set; } = 0;
    public int Limit { get; set; } = 20;
}
