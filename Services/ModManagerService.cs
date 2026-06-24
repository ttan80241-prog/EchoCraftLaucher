using System.Collections.Concurrent;
using System.IO;
using System.IO.Compression;
using EchoCL.Configs;
using EchoCL.Helpers;
using EchoCL.Models.Mod;
using EchoCL.Models.Instance;
using EchoCL.Services.Interfaces;

namespace EchoCL.Services;

public interface IModManagerService
{
    Task<List<ModInfo>> ScanModsAsync(string modsDir);
    Task<ModInfo> GetModInfoAsync(string modPath);
    Task<List<ModConflict>> DetectConflictsAsync(List<ModInfo> mods);
    Task<List<ModInfo>> ResolveDependenciesAsync(List<ModInfo> mods);
    Task<List<string>> GetModLoadOrder(List<ModInfo> mods);
    Task<bool> InstallModAsync(string modPath, string modsDir);
    Task<bool> UninstallModAsync(string modId, string modsDir);
    Task<bool> EnableModAsync(string modId, string modsDir);
    Task<bool> DisableModAsync(string modId, string modsDir);
    Task<List<ModrinthMod>> SearchModrinthAsync(string query, string mcVersion, string loader, int limit = 20);
    Task<List<CurseForgeMod>> SearchCurseForgeAsync(string query, string mcVersion, string loader, int limit = 20);
}

public class ModManagerService : IModManagerService
{
    private readonly IHttpClientService _httpClientService;
    private readonly ConfigManager _configManager;

    public ModManagerService(IHttpClientService httpClientService, ConfigManager configManager)
    {
        _httpClientService = httpClientService;
        _configManager = configManager;
    }

    public async Task<List<ModInfo>> ScanModsAsync(string modsDir)
    {
        var mods = new List<ModInfo>();

        if (!Directory.Exists(modsDir))
            return mods;

        var files = Directory.GetFiles(modsDir, "*.jar");
        var tasks = files.Select(f => GetModInfoAsync(f)).ToList();

        var results = await Task.WhenAll(tasks);
        mods.AddRange(results.Where(m => m != null)!);

        return mods;
    }

    public async Task<ModInfo> GetModInfoAsync(string modPath)
    {
        try
        {
            var modInfo = new ModInfo { FilePath = modPath, FileName = Path.GetFileName(modPath) };

            using var zip = ZipFile.OpenRead(modPath);
            var mcmodInfoEntry = zip.Entries.FirstOrDefault(e => e.Name == "mcmod.info");
            var fabricEntry = zip.Entries.FirstOrDefault(e => e.FullName == "fabric.mod.json");
            var neoforgeEntry = zip.Entries.FirstOrDefault(e => e.FullName == "META-INF/mods.toml");

            if (fabricEntry != null)
            {
                using var stream = fabricEntry.Open();
                using var reader = new StreamReader(stream);
                var json = await reader.ReadToEndAsync();
                var fabricMod = System.Text.Json.JsonSerializer.Deserialize<FabricModJson>(json);

                if (fabricMod != null)
                {
                    modInfo.ModId = fabricMod.Id;
                    modInfo.Name = fabricMod.Name;
                    modInfo.Version = fabricMod.Version;
                    modInfo.Description = fabricMod.Description;
                    modInfo.Side = ModLoaderSide.Universal;
                    modInfo.Dependencies = fabricMod.Dependencies?.Select(d => d.ModId).ToList() ?? new List<string>();
                    modInfo.Conflicts = fabricMod.Conflicts?.Select(c => c.ModId).ToList() ?? new List<string>();
                }
            }
            else if (mcmodInfoEntry != null)
            {
                using var stream = mcmodInfoEntry.Open();
                using var reader = new StreamReader(stream);
                var json = await reader.ReadToEndAsync();
                var mcmod = System.Text.Json.JsonSerializer.Deserialize<List<McModInfo>>(json);

                if (mcmod != null && mcmod.Count > 0)
                {
                    modInfo.ModId = mcmod[0].ModId;
                    modInfo.Name = mcmod[0].Name;
                    modInfo.Version = mcmod[0].Version;
                    modInfo.Description = mcmod[0].Description;
                }
            }
            else if (neoforgeEntry != null)
            {
                // NeoForge mod
            }

            modInfo.Enabled = !modPath.EndsWith(".disabled");
            modInfo.FileSize = new FileInfo(modPath).Length;

            return modInfo;
        }
        catch
        {
            return new ModInfo { FilePath = modPath, FileName = Path.GetFileName(modPath), ModId = Path.GetFileNameWithoutExtension(modPath) };
        }
    }

    public async Task<List<ModConflict>> DetectConflictsAsync(List<ModInfo> mods)
    {
        var conflicts = new List<ModConflict>();
        var modById = mods.ToDictionary(m => m.ModId, m => m);

        foreach (var mod in mods)
        {
            foreach (var conflictId in mod.Conflicts)
            {
                if (modById.TryGetValue(conflictId, out var conflictingMod))
                {
                    conflicts.Add(new ModConflict
                    {
                        ModA = mod,
                        ModB = conflictingMod,
                        Type = ConflictType.DuplicateId,
                        Severity = ConflictSeverity.High,
                        Details = new List<string> { $"Mod {mod.Name} explicitly conflicts with {conflictingMod.Name}" }
                    });
                }
            }
        }

        var duplicateIds = mods.GroupBy(m => m.ModId)
                               .Where(g => g.Count() > 1)
                               .Select(g => g.Key);

        foreach (var id in duplicateIds)
        {
            var duplicates = mods.Where(m => m.ModId == id).ToList();
            for (int i = 0; i < duplicates.Count; i++)
            {
                for (int j = i + 1; j < duplicates.Count; j++)
                {
                    conflicts.Add(new ModConflict
                    {
                        ModA = duplicates[i],
                        ModB = duplicates[j],
                        Type = ConflictType.DuplicateId,
                        Severity = ConflictSeverity.Critical,
                        Details = new List<string> { $"Duplicate mod ID: {id}" }
                    });
                }
            }
        }

        foreach (var mod in mods)
        {
            foreach (var dep in mod.Dependencies)
            {
                if (!modById.ContainsKey(dep))
                {
                    conflicts.Add(new ModConflict
                    {
                        ModA = mod,
                        ModB = new ModInfo { ModId = dep, Name = dep },
                        Type = ConflictType.DependencyMissing,
                        Severity = ConflictSeverity.High,
                        Details = new List<string> { $"Mod {mod.Name} requires dependency: {dep}" }
                    });
                }
            }
        }

        return conflicts;
    }

    public async Task<List<ModInfo>> ResolveDependenciesAsync(List<ModInfo> mods)
    {
        return mods;
    }

    public async Task<List<string>> GetModLoadOrder(List<ModInfo> mods)
    {
        var graph = new Dictionary<string, List<string>>();
        var modById = mods.ToDictionary(m => m.ModId, m => m);

        foreach (var mod in mods)
        {
            graph[mod.ModId] = mod.Dependencies.Where(d => modById.ContainsKey(d)).ToList();
        }

        var visited = new HashSet<string>();
        var order = new List<string>();

        foreach (var mod in mods)
        {
            if (!visited.Contains(mod.ModId))
            {
                Dfs(mod.ModId, graph, visited, order);
            }
        }

        return order;
    }

    private void Dfs(string node, Dictionary<string, List<string>> graph, HashSet<string> visited, List<string> order)
    {
        visited.Add(node);

        if (graph.TryGetValue(node, out var dependencies))
        {
            foreach (var dep in dependencies)
            {
                if (!visited.Contains(dep))
                {
                    Dfs(dep, graph, visited, order);
                }
            }
        }

        order.Add(node);
    }

    public async Task<bool> InstallModAsync(string modPath, string modsDir)
    {
        try
        {
            FileHelper.EnsureDirectoryExists(modsDir);
            var destPath = Path.Combine(modsDir, Path.GetFileName(modPath));
            File.Copy(modPath, destPath, true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> UninstallModAsync(string modId, string modsDir)
    {
        try
        {
            var modFiles = Directory.GetFiles(modsDir, "*.jar")
                                    .Concat(Directory.GetFiles(modsDir, "*.disabled"))
                                    .Where(f => Path.GetFileNameWithoutExtension(f) == modId);

            foreach (var file in modFiles)
            {
                File.Delete(file);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> EnableModAsync(string modId, string modsDir)
    {
        try
        {
            var disabledFile = Directory.GetFiles(modsDir, $"{modId}.jar.disabled").FirstOrDefault();
            if (disabledFile != null)
            {
                File.Move(disabledFile, disabledFile.Replace(".disabled", ""));
                return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DisableModAsync(string modId, string modsDir)
    {
        try
        {
            var jarFile = Directory.GetFiles(modsDir, $"{modId}.jar").FirstOrDefault();
            if (jarFile != null)
            {
                File.Move(jarFile, jarFile + ".disabled");
                return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    public async Task<List<ModrinthMod>> SearchModrinthAsync(string query, string mcVersion, string loader, int limit = 20)
    {
        try
        {
            var url = $"https://api.modrinth.com/v2/search?query={Uri.EscapeDataString(query)}&limit={limit}";
            
            if (!string.IsNullOrEmpty(mcVersion))
                url += $"&game_versions={Uri.EscapeDataString(mcVersion)}";
            
            if (!string.IsNullOrEmpty(loader))
                url += $"&loaders={Uri.EscapeDataString(loader)}";

            var response = await _httpClientService.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return new List<ModrinthMod>();

            var json = await response.Content.ReadAsStringAsync();
            var result = System.Text.Json.JsonSerializer.Deserialize<ModrinthSearchResult>(json);
            return result?.Hits ?? new List<ModrinthMod>();
        }
        catch
        {
            return new List<ModrinthMod>();
        }
    }

    public async Task<List<CurseForgeMod>> SearchCurseForgeAsync(string query, string mcVersion, string loader, int limit = 20)
    {
        try
        {
            var url = $"https://api.curseforge.com/v1/mods/search?gameId=432&searchFilter={Uri.EscapeDataString(query)}&pageSize={limit}";
            
            if (!string.IsNullOrEmpty(mcVersion))
                url += $"&gameVersion={Uri.EscapeDataString(mcVersion)}";

            var response = await _httpClientService.GetAsync(url, new Dictionary<string, string>
            {
                { "Accept", "application/json" }
            });

            if (!response.IsSuccessStatusCode)
                return new List<CurseForgeMod>();

            var json = await response.Content.ReadAsStringAsync();
            var result = System.Text.Json.JsonSerializer.Deserialize<CurseForgeSearchResult>(json);
            return result?.Data ?? new List<CurseForgeMod>();
        }
        catch
        {
            return new List<CurseForgeMod>();
        }
    }

    private class FabricModJson
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<FabricDependency>? Dependencies { get; set; }
        public List<FabricDependency>? Conflicts { get; set; }
    }

    private class FabricDependency
    {
        public string ModId { get; set; } = string.Empty;
    }

    private class McModInfo
    {
        public string ModId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    private class ModrinthSearchResult
    {
        public List<ModrinthMod> Hits { get; set; } = new();
    }

    private class CurseForgeSearchResult
    {
        public List<CurseForgeMod> Data { get; set; } = new();
    }
}
