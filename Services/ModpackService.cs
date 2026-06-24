using System.IO;
using System.IO.Compression;
using EchoCL.Configs;
using EchoCL.Helpers;
using EchoCL.Models.Instance;
using EchoCL.Models.Mod;
using EchoCL.Services.Interfaces;

namespace EchoCL.Services;

public interface IModpackService
{
    Task<GameInstance?> ImportModpackAsync(string modpackPath, string instanceName, CancellationToken cancellationToken = default);
    Task<bool> ExportModpackAsync(GameInstance instance, string outputPath, IProgress<double>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> UpdateModpackAsync(GameInstance instance, CancellationToken cancellationToken = default);
}

public class ModpackService : IModpackService
{
    private readonly ConfigManager _configManager;
    private readonly IModManagerService _modManagerService;

    public ModpackService(ConfigManager configManager, IModManagerService modManagerService)
    {
        _configManager = configManager;
        _modManagerService = modManagerService;
    }

    public async Task<GameInstance?> ImportModpackAsync(string modpackPath, string instanceName, CancellationToken cancellationToken = default)
    {
        try
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            FileHelper.EnsureDirectoryExists(tempDir);

            await CompressionHelper.ExtractZipAsync(modpackPath, tempDir, null, cancellationToken);

            var instance = new GameInstance
            {
                Id = Guid.NewGuid().ToString(),
                Name = instanceName,
                GameDir = Path.Combine(_configManager.Current.GameRootPath, "instances", instanceName),
                CreatedAt = DateTime.Now
            };

            Directory.CreateDirectory(instance.GameDir);

            var modpackJson = ParseModpackManifest(tempDir);
            if (modpackJson != null)
            {
                instance.VersionId = modpackJson.Minecraft.Version;
                instance.Name = modpackJson.Name ?? instanceName;
            }

            CopyDirectoryContents(Path.Combine(tempDir, "mods"), Path.Combine(instance.GameDir, "mods"));
            CopyDirectoryContents(Path.Combine(tempDir, "resourcepacks"), Path.Combine(instance.GameDir, "resourcepacks"));
            CopyDirectoryContents(Path.Combine(tempDir, "config"), Path.Combine(instance.GameDir, "config"));
            CopyDirectoryContents(Path.Combine(tempDir, "saves"), Path.Combine(instance.GameDir, "saves"));

            if (modpackJson != null && modpackJson.Mods != null)
            {
                await DownloadMissingMods(modpackJson.Mods, Path.Combine(instance.GameDir, "mods"), cancellationToken);
            }

            Directory.Delete(tempDir, true);
            return instance;
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> ExportModpackAsync(GameInstance instance, string outputPath, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            FileHelper.EnsureDirectoryExists(tempDir);

            var manifest = new ModpackManifest
            {
                Name = instance.Name,
                Version = "1.0.0",
                Author = "EchoCL",
                Minecraft = new MinecraftVersion { Version = instance.VersionId },
                Mods = new List<ModpackMod>()
            };

            var modsDir = Path.Combine(instance.GameDir, "mods");
            if (Directory.Exists(modsDir))
            {
                var mods = await _modManagerService.ScanModsAsync(modsDir);
                foreach (var mod in mods.Where(m => m.Enabled))
                {
                    var destPath = Path.Combine(tempDir, "mods", mod.FileName);
                    Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
                    File.Copy(mod.FilePath, destPath);

                    manifest.Mods.Add(new ModpackMod
                    {
                        Name = mod.Name,
                        FileName = mod.FileName
                    });
                }
            }

            CopyDirectoryContents(Path.Combine(instance.GameDir, "resourcepacks"), Path.Combine(tempDir, "resourcepacks"));
            CopyDirectoryContents(Path.Combine(instance.GameDir, "config"), Path.Combine(tempDir, "config"));

            var manifestPath = Path.Combine(tempDir, "modpack.json");
            var json = System.Text.Json.JsonSerializer.Serialize(manifest, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(manifestPath, json);

            await CompressionHelper.CreateZipAsync(tempDir, outputPath, progress, cancellationToken);

            Directory.Delete(tempDir, true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> UpdateModpackAsync(GameInstance instance, CancellationToken cancellationToken = default)
    {
        try
        {
            var modsDir = Path.Combine(instance.GameDir, "mods");
            var mods = await _modManagerService.ScanModsAsync(modsDir);

            foreach (var mod in mods)
            {
                if (cancellationToken.IsCancellationRequested)
                    return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private ModpackManifest? ParseModpackManifest(string tempDir)
    {
        var manifestPath = Path.Combine(tempDir, "modpack.json");
        if (File.Exists(manifestPath))
        {
            var json = File.ReadAllText(manifestPath);
            return System.Text.Json.JsonSerializer.Deserialize<ModpackManifest>(json);
        }

        var curseManifest = Path.Combine(tempDir, "manifest.json");
        if (File.Exists(curseManifest))
        {
            var json = File.ReadAllText(curseManifest);
            var cursePack = System.Text.Json.JsonSerializer.Deserialize<CurseModpackManifest>(json);
            if (cursePack != null)
            {
                return new ModpackManifest
                {
                    Name = cursePack.Name,
                    Version = cursePack.Version,
                    Author = cursePack.Author,
                    Minecraft = new MinecraftVersion { Version = cursePack.Minecraft.Version },
                    Mods = cursePack.Mods?.Select(m => new ModpackMod
                    {
                        Id = m.ProjectId.ToString(),
                        Version = m.FileId.ToString(),
                        FileName = string.Empty
                    }).ToList()
                };
            }
        }

        return null;
    }

    private async Task DownloadMissingMods(List<ModpackMod> mods, string modsDir, CancellationToken cancellationToken)
    {
        foreach (var mod in mods)
        {
            if (cancellationToken.IsCancellationRequested)
                return;

            var modPath = Path.Combine(modsDir, mod.FileName);
            if (!File.Exists(modPath))
            {
            }
        }
    }

    private void CopyDirectoryContents(string source, string destination)
    {
        if (!Directory.Exists(source))
            return;

        FileHelper.EnsureDirectoryExists(destination);

        foreach (var file in Directory.GetFiles(source))
        {
            var destFile = Path.Combine(destination, Path.GetFileName(file));
            File.Copy(file, destFile, true);
        }

        foreach (var dir in Directory.GetDirectories(source))
        {
            var destDir = Path.Combine(destination, Path.GetFileName(dir));
            CopyDirectoryContents(dir, destDir);
        }
    }

    private class ModpackManifest
    {
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public MinecraftVersion Minecraft { get; set; } = new();
        public List<ModpackMod>? Mods { get; set; }
    }

    private class MinecraftVersion
    {
        public string Version { get; set; } = string.Empty;
    }

    private class ModpackMod
    {
        public string Name { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
    }

    private class CurseModpackManifest
    {
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public MinecraftVersion Minecraft { get; set; } = new();
        public List<CurseMod>? Mods { get; set; }
    }

    private class CurseMod
    {
        public int ProjectId { get; set; }
        public int FileId { get; set; }
    }
}
