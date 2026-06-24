using System.Diagnostics;
using System.IO;
using System.Text;
using EchoCL.Configs;
using EchoCL.Helpers;
using EchoCL.Models.Instance;
using EchoCL.Models.Launch;
using EchoCL.Models.Version;
using EchoCL.Services.Interfaces;

namespace EchoCL.Services;

public interface IGameLauncherService
{
    Task<GameProcessInfo?> LaunchGameAsync(GameInstance instance, LaunchSettings settings, CancellationToken cancellationToken = default);
    Task<string> BuildLaunchArgumentsAsync(GameInstance instance, LaunchSettings settings);
    Task ExtractNativesAsync(string versionId, string nativesDir, CancellationToken cancellationToken = default);
    Task<bool> ValidateGameFilesAsync(string versionId, CancellationToken cancellationToken = default);
    event Action<string>? LogOutput;
    event Action<string>? ErrorOutput;
    event Action<int>? GameExited;
}

public class GameLauncherService : IGameLauncherService
{
    private readonly IHttpClientService _httpClientService;
    private readonly ConfigManager _configManager;
    private Process? _gameProcess;

    public event Action<string>? LogOutput;
    public event Action<string>? ErrorOutput;
    public event Action<int>? GameExited;

    public GameLauncherService(IHttpClientService httpClientService, ConfigManager configManager)
    {
        _httpClientService = httpClientService;
        _configManager = configManager;
    }

    public async Task<GameProcessInfo?> LaunchGameAsync(GameInstance instance, LaunchSettings settings, CancellationToken cancellationToken = default)
    {
        if (!await ValidateGameFilesAsync(instance.VersionId, cancellationToken))
        {
            LogOutput?.Invoke("游戏文件验证失败，请先下载完整游戏文件");
            return null;
        }

        var nativesDir = Path.Combine(_configManager.Current.LauncherDataPath, "natives", instance.VersionId);
        await ExtractNativesAsync(instance.VersionId, nativesDir, cancellationToken);

        var args = await BuildLaunchArgumentsAsync(instance, settings);
        var workingDir = instance.GameDir ?? _configManager.Current.GameRootPath;

        var psi = new ProcessStartInfo
        {
            FileName = settings.JavaPath,
            Arguments = args,
            WorkingDirectory = workingDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        _gameProcess = new Process { StartInfo = psi };
        _gameProcess.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
                LogOutput?.Invoke(e.Data);
        };
        _gameProcess.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
                ErrorOutput?.Invoke(e.Data);
        };
        _gameProcess.Exited += (_, _) => GameExited?.Invoke(_gameProcess?.ExitCode ?? -1);

        try
        {
            _gameProcess.Start();
            _gameProcess.BeginOutputReadLine();
            _gameProcess.BeginErrorReadLine();

            return new GameProcessInfo
            {
                ProcessId = _gameProcess.Id,
                StartTime = DateTime.Now,
                IsRunning = true
            };
        }
        catch (Exception ex)
        {
            ErrorOutput?.Invoke($"启动失败: {ex.Message}");
            return null;
        }
    }

    public async Task<string> BuildLaunchArgumentsAsync(GameInstance instance, LaunchSettings settings)
    {
        var versionInfo = await LoadVersionInfo(instance.VersionId);
        if (versionInfo == null)
            throw new InvalidOperationException($"无法加载版本信息: {instance.VersionId}");

        var args = new StringBuilder();

        args.Append(BuildJvmArguments(versionInfo, settings, instance));
        args.Append(" ");
        args.Append(versionInfo.MainClass);
        args.Append(" ");
        args.Append(BuildGameArguments(versionInfo, settings, instance));

        return args.ToString();
    }

    private string BuildJvmArguments(VersionInfo versionInfo, LaunchSettings settings, GameInstance instance)
    {
        var args = new StringBuilder();

        args.Append($"-Xms{settings.MinMemory}M ");
        args.Append($"-Xmx{settings.MaxMemory}M ");

        args.Append(BuildGcArguments(settings.GcType));

        var nativesDir = Path.Combine(_configManager.Current.LauncherDataPath, "natives", instance.VersionId);
        args.Append($"-Djava.library.path=\"{nativesDir}\" ");

        args.Append($"-Dminecraft.launcher.brand={settings.LauncherName} ");
        args.Append($"-Dminecraft.launcher.version={settings.LauncherVersion} ");

        var logConfigPath = Path.Combine(_configManager.Current.GameRootPath, "assets", "log_configs", "client-1.12.xml");
        if (File.Exists(logConfigPath))
            args.Append($"-Dlog4j.configurationFile=\"{logConfigPath}\" ");

        foreach (var prop in settings.SystemProperties)
        {
            args.Append($"-D{prop.Key}={prop.Value} ");
        }

        if (!string.IsNullOrEmpty(settings.CustomJvmArgs))
            args.Append($"{settings.CustomJvmArgs} ");

        var classPath = BuildClassPath(versionInfo, instance);
        args.Append($"-cp \"{classPath}\" ");

        return args.ToString().Trim();
    }

    private string BuildGcArguments(string gcType)
    {
        return gcType switch
        {
            "G1GC" => "-XX:+UseG1GC -XX:G1NewSizePercent=20 -XX:G1ReservePercent=20 -XX:MaxGCPauseMillis=50 -XX:G1HeapRegionSize=32M ",
            "ZGC" => "-XX:+UseZGC ",
            "ParallelGC" => "-XX:+UseParallelGC ",
            _ => "-XX:+UseG1GC "
        };
    }

    private string BuildClassPath(VersionInfo versionInfo, GameInstance instance)
    {
        var paths = new List<string>();
        var librariesDir = Path.Combine(_configManager.Current.GameRootPath, "libraries");
        var versionsDir = Path.Combine(_configManager.Current.GameRootPath, "versions");

        foreach (var lib in versionInfo.Libraries)
        {
            if (!CheckLibraryRules(lib.Rules)) continue;
            if (lib.IsNative) continue;

            string libPath;
            if (lib.Downloads.Artifact != null)
                libPath = Path.Combine(librariesDir, lib.Downloads.Artifact.Path);
            else
                libPath = Path.Combine(librariesDir, lib.GetArtifactPath());

            if (File.Exists(libPath))
                paths.Add(libPath);
        }

        var jarPath = Path.Combine(versionsDir, instance.VersionId, $"{instance.VersionId}.jar");
        if (File.Exists(jarPath))
            paths.Add(jarPath);

        var modsDir = Path.Combine(instance.GameDir ?? _configManager.Current.GameRootPath, "mods");
        if (Directory.Exists(modsDir))
        {
            foreach (var modFile in Directory.GetFiles(modsDir, "*.jar"))
            {
                paths.Add(modFile);
            }
        }

        return string.Join(";", paths);
    }

    private string BuildGameArguments(VersionInfo versionInfo, LaunchSettings settings, GameInstance instance)
    {
        var args = new StringBuilder();

        args.Append($"--username {settings.PlayerName} ");
        args.Append($"--version {instance.VersionId} ");
        args.Append($"--gameDir \"{instance.GameDir ?? _configManager.Current.GameRootPath}\" ");
        args.Append($"--assetsDir \"{Path.Combine(_configManager.Current.GameRootPath, "assets")}\" ");
        args.Append($"--assetIndex {versionInfo.AssetIndex.Id} ");
        args.Append($"--uuid {settings.PlayerUuid} ");
        args.Append($"--accessToken {settings.AccessToken} ");
        args.Append($"--userType {settings.UserType} ");
        args.Append($"--versionType {versionInfo.Type} ");
        args.Append($"--width {settings.WindowWidth} ");
        args.Append($"--height {settings.WindowHeight} ");

        if (!string.IsNullOrEmpty(settings.ServerAddress))
        {
            args.Append($"--server {settings.ServerAddress} ");
            if (settings.ServerPort > 0)
                args.Append($"--port {settings.ServerPort} ");
        }

        if (!string.IsNullOrEmpty(settings.CustomGameArgs))
            args.Append($"{settings.CustomGameArgs} ");

        return args.ToString().Trim();
    }

    public async Task ExtractNativesAsync(string versionId, string nativesDir, CancellationToken cancellationToken = default)
    {
        FileHelper.EnsureDirectoryExists(nativesDir);

        var versionInfo = await LoadVersionInfo(versionId);
        if (versionInfo == null) return;

        var librariesDir = Path.Combine(_configManager.Current.GameRootPath, "libraries");

        foreach (var lib in versionInfo.Libraries)
        {
            if (!lib.IsNative) continue;
            if (!CheckLibraryRules(lib.Rules)) continue;

            string nativeJarPath;
            if (lib.Downloads.Classifiers != null && lib.Downloads.Classifiers.TryGetValue("natives-windows", out var classifier))
                nativeJarPath = Path.Combine(librariesDir, classifier.Path);
            else
                nativeJarPath = Path.Combine(librariesDir, lib.GetNativePath());

            if (File.Exists(nativeJarPath))
            {
                await CompressionHelper.ExtractZipAsync(nativeJarPath, nativesDir, null, cancellationToken);
            }
        }
    }

    public async Task<bool> ValidateGameFilesAsync(string versionId, CancellationToken cancellationToken = default)
    {
        var versionInfo = await LoadVersionInfo(versionId);
        if (versionInfo == null) return false;

        var versionsDir = Path.Combine(_configManager.Current.GameRootPath, "versions");
        var librariesDir = Path.Combine(_configManager.Current.GameRootPath, "libraries");

        var jarPath = Path.Combine(versionsDir, versionId, $"{versionId}.jar");
        if (!File.Exists(jarPath))
            return false;

        foreach (var lib in versionInfo.Libraries)
        {
            if (!CheckLibraryRules(lib.Rules)) continue;

            string libPath;
            if (lib.Downloads.Artifact != null)
                libPath = Path.Combine(librariesDir, lib.Downloads.Artifact.Path);
            else
                libPath = Path.Combine(librariesDir, lib.GetArtifactPath());

            if (!File.Exists(libPath))
                return false;

            if (lib.Downloads.Artifact != null && !string.IsNullOrEmpty(lib.Downloads.Artifact.Sha1))
            {
                var actualHash = await HashHelper.ComputeSha1Async(libPath);
                if (actualHash != lib.Downloads.Artifact.Sha1.ToLower())
                    return false;
            }
        }

        return true;
    }

    private async Task<VersionInfo?> LoadVersionInfo(string versionId)
    {
        var versionsDir = Path.Combine(_configManager.Current.GameRootPath, "versions", versionId);
        var jsonPath = Path.Combine(versionsDir, $"{versionId}.json");

        if (!File.Exists(jsonPath))
            return null;

        var json = await File.ReadAllTextAsync(jsonPath);
        return System.Text.Json.JsonSerializer.Deserialize<VersionInfo>(json);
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
}
