using System.Collections.Concurrent;
using System.IO;
using EchoCL.Configs;
using EchoCL.Helpers;
using EchoCL.Models.Download;
using EchoCL.Models.Version;
using EchoCL.Services.Interfaces;

namespace EchoCL.Services;

public interface IVersionDownloadService
{
    Task<VersionManifest?> FetchVersionManifestAsync(CancellationToken cancellationToken = default);
    Task<VersionInfo?> FetchVersionInfoAsync(string versionId, CancellationToken cancellationToken = default);
    Task<bool> DownloadVersionAsync(string versionId, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> DownloadAssetsAsync(string assetIndexId, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> DownloadLibrariesAsync(List<LibraryInfo> libraries, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> DownloadSingleFileAsync(string url, string destination, string? expectedSha1 = null, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
    
    Task<List<LoaderVersion>> FetchFabricVersionsAsync(string mcVersion, CancellationToken cancellationToken = default);
    Task<List<LoaderVersion>> FetchQuiltVersionsAsync(string mcVersion, CancellationToken cancellationToken = default);
    Task<List<LoaderVersion>> FetchNeoForgeVersionsAsync(string mcVersion, CancellationToken cancellationToken = default);
    Task<List<LoaderVersion>> FetchForgeVersionsAsync(string mcVersion, CancellationToken cancellationToken = default);
    Task<List<LoaderVersion>> FetchOptiFineVersionsAsync(CancellationToken cancellationToken = default);
    
    Task<bool> InstallFabricAsync(string mcVersion, string loaderVersion, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> InstallQuiltAsync(string mcVersion, string loaderVersion, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> InstallNeoForgeAsync(string mcVersion, string loaderVersion, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> InstallForgeAsync(string mcVersion, string loaderVersion, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> InstallOptiFineAsync(string mcVersion, string optifineVersion, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
    
    Task<bool> DownloadNativesAsync(List<LibraryInfo> libraries, string nativesDir, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default);
    
    event Action<DownloadProgress>? DownloadProgressChanged;
    event Action<bool>? DownloadCompleted;
}

public class VersionDownloadService : IVersionDownloadService
{
    private readonly IHttpClientService _httpClientService;
    private readonly ConfigManager _configManager;
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _downloadCancellations = new();

    public event Action<DownloadProgress>? DownloadProgressChanged;
    public event Action<bool>? DownloadCompleted;

    public VersionDownloadService(IHttpClientService httpClientService, ConfigManager configManager)
    {
        _httpClientService = httpClientService;
        _configManager = configManager;
    }

    public async Task<VersionManifest?> FetchVersionManifestAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var url = GetManifestUrl();
            var response = await _httpClientService.GetAsync(url, cancellationToken: cancellationToken);

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            return System.Text.Json.JsonSerializer.Deserialize<VersionManifest>(json);
        }
        catch
        {
            return null;
        }
    }

    public async Task<VersionInfo?> FetchVersionInfoAsync(string versionId, CancellationToken cancellationToken = default)
    {
        var manifest = await FetchVersionManifestAsync(cancellationToken);
        if (manifest == null) return null;

        var versionItem = manifest.Versions.FirstOrDefault(v => v.Id == versionId);
        if (versionItem == null) return null;

        try
        {
            var response = await _httpClientService.GetAsync(versionItem.Url, cancellationToken: cancellationToken);
            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            return System.Text.Json.JsonSerializer.Deserialize<VersionInfo>(json);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> DownloadVersionAsync(string versionId, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var versionInfo = await FetchVersionInfoAsync(versionId, cancellationToken);
        if (versionInfo == null) return false;

        var versionsDir = Path.Combine(_configManager.Current.GameRootPath, "versions", versionId);
        FileHelper.EnsureDirectoryExists(versionsDir);

        var jsonPath = Path.Combine(versionsDir, $"{versionId}.json");
        if (!File.Exists(jsonPath))
        {
            var manifest = await FetchVersionManifestAsync(cancellationToken);
            var versionItem = manifest?.Versions.FirstOrDefault(v => v.Id == versionId);
            if (versionItem != null)
            {
                if (!await DownloadSingleFileAsync(versionItem.Url, jsonPath, versionItem.Sha1, null, cancellationToken))
                    return false;
            }
        }

        var jarPath = Path.Combine(versionsDir, $"{versionId}.jar");
        if (versionInfo.Downloads?.Client != null && !File.Exists(jarPath))
        {
            if (!await DownloadSingleFileAsync(
                GetDownloadUrl(versionInfo.Downloads.Client.Url),
                jarPath,
                versionInfo.Downloads.Client.Sha1,
                null,
                cancellationToken))
                return false;
        }

        if (!await DownloadLibrariesAsync(versionInfo.Libraries, progress, cancellationToken))
            return false;

        if (!await DownloadAssetsAsync(versionInfo.AssetIndex.Id, progress, cancellationToken))
            return false;

        return true;
    }

    public async Task<bool> DownloadAssetsAsync(string assetIndexId, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var indexPath = Path.Combine(_configManager.Current.GameRootPath, "assets", "indexes", $"{assetIndexId}.json");

        if (!File.Exists(indexPath))
        {
            var url = GetAssetIndexUrl(assetIndexId);
            if (!await DownloadSingleFileAsync(url, indexPath, null, null, cancellationToken))
                return false;
        }

        var json = await File.ReadAllTextAsync(indexPath);
        var assetIndex = System.Text.Json.JsonSerializer.Deserialize<AssetIndex>(json);
        if (assetIndex == null) return false;

        var totalFiles = assetIndex.Objects.Count;
        var downloaded = 0;
        var tasks = new List<Task>();

        foreach (var (path, obj) in assetIndex.Objects)
        {
            if (cancellationToken.IsCancellationRequested)
                return false;

            var hash = obj.Hash;
            var objectPath = Path.Combine(_configManager.Current.GameRootPath, "assets", "objects", hash.Substring(0, 2), hash);

            if (File.Exists(objectPath))
            {
                downloaded++;
                progress?.Report(new DownloadProgress { Progress = (double)downloaded / totalFiles, Status = DownloadStatus.Completed });
                continue;
            }

            var url = $"https://resources.download.minecraft.net/{hash.Substring(0, 2)}/{hash}";
            var objPath = Path.Combine(_configManager.Current.GameRootPath, "assets", "objects", hash.Substring(0, 2));
            FileHelper.EnsureDirectoryExists(objPath);

            tasks.Add(DownloadSingleFileAsync(url, objectPath, hash, null, cancellationToken).ContinueWith(t =>
            {
                downloaded++;
                progress?.Report(new DownloadProgress { Progress = (double)downloaded / totalFiles, Status = DownloadStatus.Downloading });
            }));

            if (tasks.Count >= _configManager.Current.MaxDownloadThreads)
            {
                await Task.WhenAny(tasks);
                tasks.RemoveAll(t => t.IsCompleted);
            }
        }

        await Task.WhenAll(tasks);
        return true;
    }

    public async Task<bool> DownloadLibrariesAsync(List<LibraryInfo> libraries, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var totalLibraries = libraries.Count;
        var downloaded = 0;
        var tasks = new List<Task>();

        foreach (var lib in libraries)
        {
            if (cancellationToken.IsCancellationRequested)
                return false;

            if (!CheckLibraryRules(lib.Rules))
            {
                downloaded++;
                continue;
            }

            if (lib.Downloads.Artifact == null)
            {
                downloaded++;
                continue;
            }

            var libPath = Path.Combine(_configManager.Current.GameRootPath, "libraries", lib.Downloads.Artifact.Path);

            if (File.Exists(libPath))
            {
                if (!string.IsNullOrEmpty(lib.Downloads.Artifact.Sha1))
                {
                    var actualHash = await HashHelper.ComputeSha1Async(libPath);
                    if (actualHash == lib.Downloads.Artifact.Sha1.ToLower())
                    {
                        downloaded++;
                        progress?.Report(new DownloadProgress { Progress = (double)downloaded / totalLibraries, Status = DownloadStatus.Completed });
                        continue;
                    }
                }
                else
                {
                    downloaded++;
                    continue;
                }
            }

            var url = GetDownloadUrl(lib.Downloads.Artifact.Url);
            var dirPath = Path.GetDirectoryName(libPath);
            if (!string.IsNullOrEmpty(dirPath))
                FileHelper.EnsureDirectoryExists(dirPath);

            tasks.Add(DownloadSingleFileAsync(url, libPath, lib.Downloads.Artifact.Sha1, null, cancellationToken).ContinueWith(t =>
            {
                downloaded++;
                progress?.Report(new DownloadProgress { Progress = (double)downloaded / totalLibraries, Status = DownloadStatus.Downloading });
            }));

            if (tasks.Count >= _configManager.Current.MaxDownloadThreads)
            {
                await Task.WhenAny(tasks);
                tasks.RemoveAll(t => t.IsCompleted);
            }
        }

        await Task.WhenAll(tasks);
        return true;
    }

    public async Task<bool> DownloadSingleFileAsync(string url, string destination, string? expectedSha1 = null, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var tempPath = destination + ".tmp";

            var existingSize = 0L;
            if (_configManager.Current.EnableBreakpointResume && File.Exists(tempPath))
            {
                existingSize = new FileInfo(tempPath).Length;
            }

            var response = await _httpClientService.GetAsync(url, null, cancellationToken, existingSize);

            if (response.StatusCode == System.Net.HttpStatusCode.RequestedRangeNotSatisfiable)
            {
                existingSize = 0;
                response = await _httpClientService.GetAsync(url, null, cancellationToken);
            }

            if (!response.IsSuccessStatusCode)
                return false;

            var totalSize = response.Content.Headers.ContentLength ?? -1;

            using var stream = await response.Content.ReadAsStreamAsync();
            using var fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None);

            var buffer = new byte[8192];
            var bytesRead = 0;
            var totalRead = existingSize;

            while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
            {
                await fileStream.WriteAsync(buffer, 0, bytesRead, cancellationToken);
                totalRead += bytesRead;

                if (totalSize > 0 && progress != null)
                {
                    progress.Report(new DownloadProgress
                    {
                        Progress = (double)totalRead / totalSize,
                        Status = DownloadStatus.Downloading
                    });
                }
            }

            fileStream.Close();

            if (!string.IsNullOrEmpty(expectedSha1))
            {
                var actualHash = await HashHelper.ComputeSha1Async(tempPath);
                if (actualHash != expectedSha1.ToLower())
                {
                    File.Delete(tempPath);
                    return false;
                }
            }

            if (File.Exists(destination))
                File.Delete(destination);

            File.Move(tempPath, destination);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private string GetManifestUrl()
    {
        return _configManager.Current.DefaultDownloadMirror == "BMCLAPI"
            ? "https://bmclapi2.bangbang93.com/mc/game/version_manifest.json"
            : "https://piston-meta.mojang.com/mc/game/version_manifest.json";
    }

    private string GetDownloadUrl(string originalUrl)
    {
        if (_configManager.Current.DefaultDownloadMirror != "BMCLAPI")
            return originalUrl;

        return originalUrl.Replace("https://libraries.minecraft.net/", "https://bmclapi2.bangbang93.com/maven/")
                          .Replace("https://launcher.mojang.com/", "https://bmclapi2.bangbang93.com/");
    }

    private string GetAssetIndexUrl(string assetIndexId)
    {
        return _configManager.Current.DefaultDownloadMirror == "BMCLAPI"
            ? $"https://bmclapi2.bangbang93.com/assets/indexes/{assetIndexId}.json"
            : $"https://piston-meta.mojang.com/v1/packages/assets/{assetIndexId}/index.json";
    }

    private bool CheckLibraryRules(List<RuleInfo>? rules)
    {
        if (rules == null || rules.Count == 0)
            return true;

        foreach (var rule in rules)
        {
            bool applies = true;

            if (rule.Os != null)
            {
                var osName = Environment.OSVersion.Platform switch
                {
                    PlatformID.Win32NT => "windows",
                    PlatformID.Unix => "linux",
                    PlatformID.MacOSX => "osx",
                    _ => "windows"
                };

                if (!string.IsNullOrEmpty(rule.Os.Name) && rule.Os.Name != osName)
                    applies = false;

                if (!string.IsNullOrEmpty(rule.Os.Arch) && !Environment.Is64BitOperatingSystem && rule.Os.Arch == "64")
                    applies = false;
            }

            if (applies)
                return rule.Action == "allow";
        }

        return true;
    }

    public async Task<List<LoaderVersion>> FetchFabricVersionsAsync(string mcVersion, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = string.IsNullOrEmpty(mcVersion) 
                ? "https://meta.fabricmc.net/v2/versions/loader"
                : $"https://meta.fabricmc.net/v2/versions/loader/{mcVersion}";
            
            var response = await _httpClientService.GetAsync(url, cancellationToken: cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new List<LoaderVersion>();

            var json = await response.Content.ReadAsStringAsync();
            var fabricVersions = System.Text.Json.JsonSerializer.Deserialize<List<FabricVersionResponse>>(json);
            
            var result = new List<LoaderVersion>();
            if (fabricVersions != null)
            {
                foreach (var version in fabricVersions)
                {
                    if (!string.IsNullOrEmpty(mcVersion) || version.Intermediary != null)
                    {
                        var mcVer = string.IsNullOrEmpty(mcVersion) ? version.Intermediary?.Version : mcVersion;
                        result.Add(new LoaderVersion
                        {
                            Version = version.Loader.Version,
                            MinecraftVersion = mcVer!,
                            Stable = version.Loader.Stable,
                            Type = "Fabric"
                        });
                    }
                }
            }
            return result;
        }
        catch
        {
            return new List<LoaderVersion>();
        }
    }

    public async Task<List<LoaderVersion>> FetchQuiltVersionsAsync(string mcVersion, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = string.IsNullOrEmpty(mcVersion)
                ? "https://meta.quiltmc.org/v3/versions/loader"
                : $"https://meta.quiltmc.org/v3/versions/loader/{mcVersion}";
            
            var response = await _httpClientService.GetAsync(url, cancellationToken: cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new List<LoaderVersion>();

            var json = await response.Content.ReadAsStringAsync();
            var quiltVersions = System.Text.Json.JsonSerializer.Deserialize<List<QuiltVersionResponse>>(json);
            
            var result = new List<LoaderVersion>();
            if (quiltVersions != null)
            {
                foreach (var version in quiltVersions)
                {
                    result.Add(new LoaderVersion
                    {
                        Version = version.Loader.Version,
                        MinecraftVersion = version.Game.Version,
                        Stable = version.Loader.Stable,
                        Type = "Quilt"
                    });
                }
            }
            return result;
        }
        catch
        {
            return new List<LoaderVersion>();
        }
    }

    public async Task<List<LoaderVersion>> FetchNeoForgeVersionsAsync(string mcVersion, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = "https://maven.neoforged.net/releases/net/neoforged/neoforge/maven-metadata.xml";
            var response = await _httpClientService.GetAsync(url, cancellationToken: cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new List<LoaderVersion>();

            var xml = await response.Content.ReadAsStringAsync();
            var versions = ParseMavenMetadata(xml);
            var result = new List<LoaderVersion>();
            
            foreach (var version in versions)
            {
                if (string.IsNullOrEmpty(mcVersion) || version.StartsWith(mcVersion.Split('.').Take(2).Aggregate((a, b) => $"{a}.{b}")))
                {
                    var mcVer = ExtractMcVersionFromNeoForge(version);
                    result.Add(new LoaderVersion
                    {
                        Version = version,
                        MinecraftVersion = mcVer ?? mcVersion,
                        Stable = !version.Contains("-beta"),
                        Type = "NeoForge"
                    });
                }
            }
            return result;
        }
        catch
        {
            return new List<LoaderVersion>();
        }
    }

    public async Task<List<LoaderVersion>> FetchForgeVersionsAsync(string mcVersion, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"https://files.minecraftforge.net/maven/net/minecraftforge/forge/promotions_slim.json";
            var response = await _httpClientService.GetAsync(url, cancellationToken: cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new List<LoaderVersion>();

            var json = await response.Content.ReadAsStringAsync();
            var forgePromotions = System.Text.Json.JsonSerializer.Deserialize<ForgePromotionsResponse>(json);
            
            var result = new List<LoaderVersion>();
            if (forgePromotions != null && forgePromotions.Promos != null)
            {
                foreach (var promo in forgePromotions.Promos)
                {
                    if (promo.Key.EndsWith("-recommended") || promo.Key.EndsWith("-latest"))
                    {
                        var mcVer = promo.Key.Replace("-recommended", "").Replace("-latest", "");
                        if (string.IsNullOrEmpty(mcVersion) || mcVer == mcVersion)
                        {
                            result.Add(new LoaderVersion
                            {
                                Version = promo.Value,
                                MinecraftVersion = mcVer,
                                Stable = promo.Key.EndsWith("-recommended"),
                                Type = "Forge"
                            });
                        }
                    }
                }
            }
            return result;
        }
        catch
        {
            return new List<LoaderVersion>();
        }
    }

    public async Task<List<LoaderVersion>> FetchOptiFineVersionsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var url = "https://bmclapi2.bangbang93.com/optifine/versionList";
            var response = await _httpClientService.GetAsync(url, cancellationToken: cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new List<LoaderVersion>();

            var json = await response.Content.ReadAsStringAsync();
            var optifineVersions = System.Text.Json.JsonSerializer.Deserialize<List<OptiFineVersionResponse>>(json);
            
            var result = new List<LoaderVersion>();
            if (optifineVersions != null)
            {
                foreach (var version in optifineVersions)
                {
                    result.Add(new LoaderVersion
                    {
                        Version = version.Type,
                        MinecraftVersion = version.Mcversion,
                        Stable = true,
                        Type = "OptiFine"
                    });
                }
            }
            return result;
        }
        catch
        {
            return new List<LoaderVersion>();
        }
    }

    public async Task<bool> InstallFabricAsync(string mcVersion, string loaderVersion, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var versions = await FetchFabricVersionsAsync(mcVersion, cancellationToken);
            var targetVersion = versions.FirstOrDefault(v => v.Version == loaderVersion);
            if (targetVersion == null)
                return false;

            var loaderUrl = $"https://maven.fabricmc.net/net/fabricmc/fabric-loader/{loaderVersion}/fabric-loader-{loaderVersion}.jar";
            var intermediaryUrl = $"https://maven.fabricmc.net/net/fabricmc/intermediary/{mcVersion}/intermediary-{mcVersion}.jar";

            var librariesDir = Path.Combine(_configManager.Current.GameRootPath, "libraries");
            var loaderPath = Path.Combine(librariesDir, "net", "fabricmc", "fabric-loader", loaderVersion, $"fabric-loader-{loaderVersion}.jar");
            var intermediaryPath = Path.Combine(librariesDir, "net", "fabricmc", "intermediary", mcVersion, $"intermediary-{mcVersion}.jar");

            FileHelper.EnsureDirectoryExists(Path.GetDirectoryName(loaderPath)!);
            FileHelper.EnsureDirectoryExists(Path.GetDirectoryName(intermediaryPath)!);

            if (!await DownloadSingleFileAsync(loaderUrl, loaderPath, null, progress, cancellationToken))
                return false;
            if (!await DownloadSingleFileAsync(intermediaryUrl, intermediaryPath, null, progress, cancellationToken))
                return false;

            await CreateFabricVersionJson(mcVersion, loaderVersion);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> InstallQuiltAsync(string mcVersion, string loaderVersion, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var loaderUrl = $"https://maven.quiltmc.org/repository/release/org/quiltmc/quilt-loader/{loaderVersion}/quilt-loader-{loaderVersion}.jar";
            var librariesDir = Path.Combine(_configManager.Current.GameRootPath, "libraries");
            var loaderPath = Path.Combine(librariesDir, "org", "quiltmc", "quilt-loader", loaderVersion, $"quilt-loader-{loaderVersion}.jar");

            FileHelper.EnsureDirectoryExists(Path.GetDirectoryName(loaderPath)!);
            if (!await DownloadSingleFileAsync(loaderUrl, loaderPath, null, progress, cancellationToken))
                return false;

            await CreateQuiltVersionJson(mcVersion, loaderVersion);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> InstallNeoForgeAsync(string mcVersion, string loaderVersion, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var installerUrl = $"https://maven.neoforged.net/releases/net/neoforged/neoforge/{loaderVersion}/neoforge-{loaderVersion}-installer.jar";
            var installerPath = Path.Combine(Path.GetTempPath(), $"neoforge-{loaderVersion}-installer.jar");

            if (!await DownloadSingleFileAsync(installerUrl, installerPath, null, progress, cancellationToken))
                return false;

            await RunNeoForgeInstaller(installerPath, mcVersion, loaderVersion);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> InstallForgeAsync(string mcVersion, string loaderVersion, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var installerUrl = $"https://files.minecraftforge.net/maven/net/minecraftforge/forge/{loaderVersion}/forge-{loaderVersion}-installer.jar";
            var installerPath = Path.Combine(Path.GetTempPath(), $"forge-{loaderVersion}-installer.jar");

            if (!await DownloadSingleFileAsync(installerUrl, installerPath, null, progress, cancellationToken))
                return false;

            await RunForgeInstaller(installerPath, mcVersion, loaderVersion);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> InstallOptiFineAsync(string mcVersion, string optifineVersion, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"https://bmclapi2.bangbang93.com/optifine/download/{mcVersion}/{optifineVersion}";
            var versionsDir = Path.Combine(_configManager.Current.GameRootPath, "versions");
            var jarPath = Path.Combine(versionsDir, $"{mcVersion}-OptiFine_{optifineVersion}", $"{mcVersion}-OptiFine_{optifineVersion}.jar");

            FileHelper.EnsureDirectoryExists(Path.GetDirectoryName(jarPath)!);
            if (!await DownloadSingleFileAsync(url, jarPath, null, progress, cancellationToken))
                return false;

            await CreateOptiFineVersionJson(mcVersion, optifineVersion);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DownloadNativesAsync(List<LibraryInfo> libraries, string nativesDir, IProgress<DownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        FileHelper.EnsureDirectoryExists(nativesDir);
        
        var nativeLibs = libraries.Where(l => l.IsNative).ToList();
        var total = nativeLibs.Count;
        var downloaded = 0;

        foreach (var lib in nativeLibs)
        {
            if (cancellationToken.IsCancellationRequested)
                return false;

            if (!CheckLibraryRules(lib.Rules))
            {
                downloaded++;
                continue;
            }

            var classifier = lib.Natives?.Windows?.Replace("${arch}", "64") ?? string.Empty;
            if (lib.Downloads.Classifiers?.TryGetValue(classifier, out var nativeArtifact) != true)
            {
                downloaded++;
                continue;
            }

            var libPath = Path.Combine(_configManager.Current.GameRootPath, "libraries", nativeArtifact.Path);
            if (!File.Exists(libPath))
            {
                var url = GetDownloadUrl(nativeArtifact.Url);
                var dir = Path.GetDirectoryName(libPath);
                if (!string.IsNullOrEmpty(dir))
                    FileHelper.EnsureDirectoryExists(dir);
                
                if (!await DownloadSingleFileAsync(url, libPath, nativeArtifact.Sha1, null, cancellationToken))
                    return false;
            }

            await ExtractNativeJar(libPath, nativesDir, lib.Extract);
            downloaded++;
            progress?.Report(new DownloadProgress { Progress = (double)downloaded / total, Status = DownloadStatus.Downloading });
        }

        return true;
    }

    private async Task ExtractNativeJar(string jarPath, string nativesDir, ExtractInfo? extractInfo)
    {
        try
        {
            using var stream = File.OpenRead(jarPath);
            using var archive = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Read);
            
            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.EndsWith("/"))
                    continue;

                if (extractInfo?.Exclude != null && extractInfo.Exclude.Any(e => entry.FullName.StartsWith(e)))
                    continue;

                var destPath = Path.Combine(nativesDir, entry.FullName);
                FileHelper.EnsureDirectoryExists(Path.GetDirectoryName(destPath)!);
                
                using var entryStream = entry.Open();
                using var destStream = File.Create(destPath);
                await entryStream.CopyToAsync(destStream);
            }
        }
        catch
        {
        }
    }

    private async Task CreateFabricVersionJson(string mcVersion, string loaderVersion)
    {
        var versionId = $"fabric-loader-{loaderVersion}-{mcVersion}";
        var versionsDir = Path.Combine(_configManager.Current.GameRootPath, "versions", versionId);
        FileHelper.EnsureDirectoryExists(versionsDir);

        var jsonContent = @$"{{
            ""id"": ""{versionId}"",
            ""inheritsFrom"": ""{mcVersion}"",
            ""jar"": ""{mcVersion}"",
            ""mainClass"": ""net.fabricmc.loader.impl.launch.knot.KnotClient"",
            ""minecraftArguments"": ""--username ${{username}} --version ${{version}} --gameDir ${{gameDir}} --assetsDir ${{assetsDir}} --assetIndex ${{assetIndex}} --uuid ${{uuid}} --accessToken ${{accessToken}} --userType ${{userType}}"",
            ""libraries"": [
                {{
                    ""name"": ""net.fabricmc:fabric-loader:{loaderVersion}"",
                    ""url"": ""https://maven.fabricmc.net/""
                }},
                {{
                    ""name"": ""net.fabricmc:intermediary:{mcVersion}"",
                    ""url"": ""https://maven.fabricmc.net/""
                }}
            ],
            ""releaseTime"": ""{DateTime.Now:yyyy-MM-dd'T'HH:mm:ssZ}"",
            ""time"": ""{DateTime.Now:yyyy-MM-dd'T'HH:mm:ssZ}"",
            ""type"": ""release""
        }}";

        await File.WriteAllTextAsync(Path.Combine(versionsDir, $"{versionId}.json"), jsonContent);
    }

    private async Task CreateQuiltVersionJson(string mcVersion, string loaderVersion)
    {
        var versionId = $"quilt-loader-{loaderVersion}-{mcVersion}";
        var versionsDir = Path.Combine(_configManager.Current.GameRootPath, "versions", versionId);
        FileHelper.EnsureDirectoryExists(versionsDir);

        var jsonContent = @$"{{
            ""id"": ""{versionId}"",
            ""inheritsFrom"": ""{mcVersion}"",
            ""jar"": ""{mcVersion}"",
            ""mainClass"": ""org.quiltmc.loader.impl.launch.knot.KnotClient"",
            ""minecraftArguments"": ""--username ${{username}} --version ${{version}} --gameDir ${{gameDir}} --assetsDir ${{assetsDir}} --assetIndex ${{assetIndex}} --uuid ${{uuid}} --accessToken ${{accessToken}} --userType ${{userType}}"",
            ""libraries"": [
                {{
                    ""name"": ""org.quiltmc:quilt-loader:{loaderVersion}"",
                    ""url"": ""https://maven.quiltmc.org/repository/release/""
                }}
            ],
            ""releaseTime"": ""{DateTime.Now:yyyy-MM-dd'T'HH:mm:ssZ}"",
            ""time"": ""{DateTime.Now:yyyy-MM-dd'T'HH:mm:ssZ}"",
            ""type"": ""release""
        }}";

        await File.WriteAllTextAsync(Path.Combine(versionsDir, $"{versionId}.json"), jsonContent);
    }

    private async Task CreateOptiFineVersionJson(string mcVersion, string optifineVersion)
    {
        var versionId = $"{mcVersion}-OptiFine_{optifineVersion}";
        var versionsDir = Path.Combine(_configManager.Current.GameRootPath, "versions", versionId);
        FileHelper.EnsureDirectoryExists(versionsDir);

        var jsonContent = @$"{{
            ""id"": ""{versionId}"",
            ""inheritsFrom"": ""{mcVersion}"",
            ""jar"": ""{versionId}"",
            ""mainClass"": ""net.optifine.OptiFineTweaker"",
            ""minecraftArguments"": ""--username ${{username}} --version ${{version}} --gameDir ${{gameDir}} --assetsDir ${{assetsDir}} --assetIndex ${{assetIndex}} --uuid ${{uuid}} --accessToken ${{accessToken}} --userType ${{userType}}"",
            ""releaseTime"": ""{DateTime.Now:yyyy-MM-dd'T'HH:mm:ssZ}"",
            ""time"": ""{DateTime.Now:yyyy-MM-dd'T'HH:mm:ssZ}"",
            ""type"": ""release""
        }}";

        await File.WriteAllTextAsync(Path.Combine(versionsDir, $"{versionId}.json"), jsonContent);
    }

    private async Task RunNeoForgeInstaller(string installerPath, string mcVersion, string loaderVersion)
    {
        var javaPath = JavaDetector.FindJava();
        if (string.IsNullOrEmpty(javaPath))
            return;

        var process = new System.Diagnostics.Process
        {
            StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = javaPath,
                Arguments = $"-jar \"{installerPath}\" --installClient --dir \"{_configManager.Current.GameRootPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        await process.WaitForExitAsync();
    }

    private async Task RunForgeInstaller(string installerPath, string mcVersion, string loaderVersion)
    {
        var javaPath = JavaDetector.FindJava();
        if (string.IsNullOrEmpty(javaPath))
            return;

        var process = new System.Diagnostics.Process
        {
            StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = javaPath,
                Arguments = $"-jar \"{installerPath}\" --installClient --dir \"{_configManager.Current.GameRootPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        await process.WaitForExitAsync();
    }

    private List<string> ParseMavenMetadata(string xml)
    {
        var versions = new List<string>();
        try
        {
            var doc = System.Xml.Linq.XDocument.Parse(xml);
            var versionElements = doc.Descendants("{http://maven.apache.org/METADATA/1.1.0}version");
            foreach (var elem in versionElements)
            {
                versions.Add(elem.Value);
            }
        }
        catch
        {
        }
        return versions;
    }

    private string? ExtractMcVersionFromNeoForge(string version)
    {
        var parts = version.Split('.');
        if (parts.Length >= 3)
            return $"{parts[0]}.{parts[1]}.{parts[2]}";
        return null;
    }

    private class AssetIndex
    {
        public Dictionary<string, AssetObject> Objects { get; set; } = new();
    }

    private class AssetObject
    {
        public string Hash { get; set; } = string.Empty;
        public long Size { get; set; }
    }

    private class FabricVersionResponse
    {
        public FabricLoaderInfo Loader { get; set; } = new();
        public FabricLoaderInfo Intermediary { get; set; } = new();
    }

    private class FabricLoaderInfo
    {
        public string Version { get; set; } = string.Empty;
        public bool Stable { get; set; }
    }

    private class QuiltVersionResponse
    {
        public QuiltLoaderInfo Loader { get; set; } = new();
        public QuiltGameInfo Game { get; set; } = new();
    }

    private class QuiltLoaderInfo
    {
        public string Version { get; set; } = string.Empty;
        public bool Stable { get; set; }
    }

    private class QuiltGameInfo
    {
        public string Version { get; set; } = string.Empty;
    }

    private class ForgePromotionsResponse
    {
        public Dictionary<string, string>? Promos { get; set; }
    }

    private class OptiFineVersionResponse
    {
        public string Mcversion { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
    }
}

public class LoaderVersion
{
    public string Version { get; set; } = string.Empty;
    public string MinecraftVersion { get; set; } = string.Empty;
    public bool Stable { get; set; }
    public string Type { get; set; } = string.Empty;
}
