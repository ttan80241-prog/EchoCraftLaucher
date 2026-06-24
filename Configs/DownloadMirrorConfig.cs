namespace EchoCL.Configs;

public class DownloadMirrorConfig
{
    public string Name { get; set; } = string.Empty;
    public string VersionManifestUrl { get; set; } = string.Empty;
    public string VersionJsonUrl { get; set; } = string.Empty;
    public string MavenRepoUrl { get; set; } = string.Empty;
    public string ResourcesUrl { get; set; } = string.Empty;
    public string LibrariesUrl { get; set; } = string.Empty;

    public static readonly DownloadMirrorConfig Official = new()
    {
        Name = "官方源",
        VersionManifestUrl = "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json",
        VersionJsonUrl = "https://piston-meta.mojang.com/v1/packages/{0}/{1}.json",
        MavenRepoUrl = "https://libraries.minecraft.net/",
        ResourcesUrl = "https://resources.download.minecraft.net/",
        LibrariesUrl = "https://libraries.minecraft.net/"
    };

    public static readonly DownloadMirrorConfig Bmclapi = new()
    {
        Name = "BMCLAPI",
        VersionManifestUrl = "https://bmclapi2.bangbang93.com/mc/game/version_manifest_v2.json",
        VersionJsonUrl = "https://bmclapi2.bangbang93.com/v1/packages/{0}/{1}.json",
        MavenRepoUrl = "https://bmclapi2.bangbang93.com/maven/",
        ResourcesUrl = "https://bmclapi2.bangbang93.com/assets/",
        LibrariesUrl = "https://bmclapi2.bangbang93.com/maven/"
    };

    public static readonly DownloadMirrorConfig Mcbbs = new()
    {
        Name = "MCBBS",
        VersionManifestUrl = "https://download.mcbbs.net/mc/game/version_manifest_v2.json",
        VersionJsonUrl = "https://download.mcbbs.net/v1/packages/{0}/{1}.json",
        MavenRepoUrl = "https://download.mcbbs.net/maven/",
        ResourcesUrl = "https://download.mcbbs.net/assets/",
        LibrariesUrl = "https://download.mcbbs.net/maven/"
    };

    public static Dictionary<string, DownloadMirrorConfig> AllMirrors { get; } = new()
    {
        ["Official"] = Official,
        ["BMCLAPI"] = Bmclapi,
        ["MCBBS"] = Mcbbs
    };

    public static DownloadMirrorConfig GetMirror(string name)
    {
        return AllMirrors.TryGetValue(name, out var mirror) ? mirror : Bmclapi;
    }
}
