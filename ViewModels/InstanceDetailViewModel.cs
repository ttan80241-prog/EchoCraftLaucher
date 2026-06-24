using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Configs;
using EchoCL.Helpers;
using EchoCL.Models.Download;
using EchoCL.Models.Instance;
using EchoCL.Models.Launch;
using EchoCL.Models.Mod;
using EchoCL.Models.Version;
using EchoCL.Services;
using EchoCL.Services.Interfaces;

namespace EchoCL.ViewModels;

public partial class InstanceDetailViewModel : ObservableObject, INavigationAware
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IGameLauncherService _gameLauncherService;
    private readonly IModManagerService _modManagerService;
    private readonly IVersionDownloadService _versionDownloadService;
    private readonly IDatabaseService _databaseService;
    private readonly IModpackService _modpackService;
    private readonly ConfigManager _configManager;

    [ObservableProperty]
    private GameInstance? _instance;

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    private string _statusText = "就绪";

    private bool _isLaunching;

    public bool IsLaunching
    {
        get => _isLaunching;
        set
        {
            _isLaunching = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanLaunch));
        }
    }

    public bool CanLaunch => !IsLaunching;

    [ObservableProperty]
    private double _launchProgress;

    [ObservableProperty]
    private string _versionFileStatus = "未检测";

    [ObservableProperty]
    private JavaDisplayItem? _selectedJava;

    public ObservableCollection<JavaDisplayItem> JavaList { get; } = new();

    public string[] TabNames { get; } = { "概览", "模组管理", "资源包", "存档", "服务器", "截图", "导出" };

    public ObservableCollection<ModInfo> InstalledMods { get; } = new();
    public ObservableCollection<string> ResourcePacks { get; } = new();
    public ObservableCollection<string> Worlds { get; } = new();
    public ObservableCollection<string> Screenshots { get; } = new();
    public ObservableCollection<ServerInfo> Servers { get; } = new();

    public InstanceDetailViewModel(INavigationService navigationService, IDialogService dialogService,
                                  IGameLauncherService gameLauncherService, IModManagerService modManagerService,
                                  IVersionDownloadService versionDownloadService, IDatabaseService databaseService,
                                  IModpackService modpackService, ConfigManager configManager)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _gameLauncherService = gameLauncherService;
        _modManagerService = modManagerService;
        _versionDownloadService = versionDownloadService;
        _databaseService = databaseService;
        _modpackService = modpackService;
        _configManager = configManager;

        _gameLauncherService.LogOutput += OnLogOutput;
        _gameLauncherService.ErrorOutput += OnErrorOutput;
        _gameLauncherService.GameExited += OnGameExited;
    }

    public void OnNavigatedTo(object parameter)
    {
        if (parameter is GameInstance instance)
        {
            Instance = instance;
            _ = LoadInstanceDataAsync();
        }
    }

    public void OnNavigatedFrom()
    {
    }

    private async Task LoadInstanceDataAsync()
    {
        if (Instance == null) return;

        LoadJavaList();
        await CheckVersionFilesAsync();
        await LoadModsAsync();
        LoadResourcePacks();
        LoadWorlds();
        LoadScreenshots();
        LoadServers();
    }

    private void LoadJavaList()
    {
        JavaList.Clear();

        var javas = JavaDetector.ScanJavaInstallations();
        foreach (var java in javas)
        {
            var displayItem = new JavaDisplayItem
            {
                Path = java.Path,
                Version = java.Version,
                Architecture = java.Architecture,
                Vendor = java.Vendor,
                DisplayText = $"{java.Version} ({java.Architecture}) - {java.Vendor} - {java.Path}"
            };
            JavaList.Add(displayItem);

            if (!string.IsNullOrEmpty(Instance!.JavaPath) && 
                string.Equals(Instance.JavaPath, java.Path, StringComparison.OrdinalIgnoreCase))
            {
                SelectedJava = displayItem;
            }
        }

        if (SelectedJava == null && JavaList.Count > 0)
        {
            var best = JavaDetector.GetBestJavaForMcVersion(Instance!.VersionId);
            if (best != null)
            {
                SelectedJava = JavaList.FirstOrDefault(j => 
                    string.Equals(j.Path, best.Path, StringComparison.OrdinalIgnoreCase));
                if (SelectedJava != null)
                    Instance.JavaPath = SelectedJava.Path;
            }
        }
    }

    private async Task CheckVersionFilesAsync()
    {
        if (Instance == null) return;

        var versionsDir = Path.Combine(_configManager.Current.GameRootPath, "versions", Instance.VersionId);
        var jarPath = Path.Combine(versionsDir, $"{Instance.VersionId}.jar");
        var jsonPath = Path.Combine(versionsDir, $"{Instance.VersionId}.json");

        if (File.Exists(jarPath) && File.Exists(jsonPath))
        {
            var isValid = await _gameLauncherService.ValidateGameFilesAsync(Instance.VersionId);
            VersionFileStatus = isValid ? "文件完整" : "文件损坏，需要重新下载";
        }
        else
        {
            VersionFileStatus = "未下载";
        }
    }

    private async Task LoadModsAsync()
    {
        if (Instance == null) return;

        InstalledMods.Clear();
        var modsDir = Path.Combine(Instance.GameDir ?? string.Empty, "mods");
        if (Directory.Exists(modsDir))
        {
            var mods = await _modManagerService.ScanModsAsync(modsDir);
            foreach (var mod in mods)
            {
                InstalledMods.Add(mod);
            }
        }
    }

    private void LoadResourcePacks()
    {
        if (Instance == null) return;

        ResourcePacks.Clear();
        var resourcePacksDir = Path.Combine(Instance.GameDir ?? string.Empty, "resourcepacks");
        if (Directory.Exists(resourcePacksDir))
        {
            foreach (var file in Directory.GetFiles(resourcePacksDir))
            {
                if (file.EndsWith(".zip") || file.EndsWith(".rar"))
                {
                    ResourcePacks.Add(Path.GetFileName(file));
                }
            }
        }
    }

    private void LoadWorlds()
    {
        if (Instance == null) return;

        Worlds.Clear();
        var savesDir = Path.Combine(Instance.GameDir ?? string.Empty, "saves");
        if (Directory.Exists(savesDir))
        {
            foreach (var dir in Directory.GetDirectories(savesDir))
            {
                Worlds.Add(Path.GetFileName(dir));
            }
        }
    }

    private void LoadScreenshots()
    {
        if (Instance == null) return;

        Screenshots.Clear();
        var screenshotsDir = Path.Combine(Instance.GameDir ?? string.Empty, "screenshots");
        if (Directory.Exists(screenshotsDir))
        {
            foreach (var file in Directory.GetFiles(screenshotsDir))
            {
                if (file.EndsWith(".png"))
                {
                    Screenshots.Add(file);
                }
            }
        }
    }

    private void LoadServers()
    {
        Servers.Clear();
        var servers = new List<ServerInfo>
        {
            new ServerInfo { Name = "Hypixel", Ip = "mc.hypixel.net", Port = 25565 },
            new ServerInfo { Name = "Mineplex", Ip = "us.mineplex.com", Port = 25565 },
            new ServerInfo { Name = "CubeCraft", Ip = "play.cubecraft.net", Port = 25565 }
        };
        foreach (var server in servers)
        {
            Servers.Add(server);
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.GoBack();
    }

    [RelayCommand]
    private async Task LaunchGame()
    {
        if (Instance == null) return;

        if (string.IsNullOrEmpty(Instance.JavaPath))
        {
            var result = _dialogService.ShowConfirm(
                $"未检测到 Java 环境。\n\n请选择适合版本 {Instance.VersionId} 的 Java 后再启动。\n\n是否现在选择 Java？",
                "缺少 Java 环境");
            
            if (result)
            {
                BrowseJava();
            }
            return;
        }

        var javaInfo = JavaDetector.GetJavaInfo(Instance.JavaPath);
        if (javaInfo == null)
        {
            var result = _dialogService.ShowConfirm(
                $"当前 Java 路径无效：{Instance.JavaPath}\n\n请重新选择适合版本 {Instance.VersionId} 的 Java。\n\n是否现在选择 Java？",
                "Java 路径无效");
            
            if (result)
            {
                BrowseJava();
            }
            return;
        }

        var recommendedJava = JavaDetector.GetBestJavaForMcVersion(Instance.VersionId);
        var javaMajor = JavaDetector.ParseJavaMajorVersion(javaInfo.Version);
        var mcMajor = ParseMcMajorVersion(Instance.VersionId);

        bool versionOk = mcMajor switch
        {
            >= 17 => javaMajor >= 17,
            >= 12 => javaMajor >= 16,
            _ => javaMajor >= 8 && javaMajor < 17
        };

        if (!versionOk)
        {
            var recommended = recommendedJava != null 
                ? $"推荐：Java {recommendedJava.Version} ({recommendedJava.Architecture})\n路径：{recommendedJava.Path}"
                : "请安装对应版本的 Java";
            
            var result = _dialogService.ShowConfirm(
                $"当前 Java 版本可能不兼容 Minecraft {Instance.VersionId}\n\n" +
                $"当前 Java：{javaInfo.Version}\n" +
                $"{recommended}\n\n" +
                $"是否仍要继续启动？",
                "Java 版本不兼容");
            
            if (!result)
                return;
        }

        IsLaunching = true;
        StatusText = $"正在启动 {Instance.Name}...";
        LaunchProgress = 0;

        try
        {
            var versionsDir = Path.Combine(_configManager.Current.GameRootPath, "versions", Instance.VersionId);
            if (!Directory.Exists(versionsDir))
            {
                StatusText = "版本文件不存在，正在下载...";
                var progress = new Progress<DownloadProgress>(p => 
                {
                    LaunchProgress = p.Progress;
                    StatusText = p.Status switch
                    {
                        DownloadStatus.Downloading => "正在下载文件...",
                        DownloadStatus.Completed => "下载完成",
                        _ => "准备中..."
                    };
                });
                await _versionDownloadService.DownloadVersionAsync(Instance.VersionId, progress);
            }

            var isValid = await _gameLauncherService.ValidateGameFilesAsync(Instance.VersionId);
            if (!isValid)
            {
                StatusText = "正在验证并补全文件...";
                var progress = new Progress<DownloadProgress>(p => LaunchProgress = p.Progress);
                await _versionDownloadService.DownloadVersionAsync(Instance.VersionId, progress);
            }

            StatusText = "正在准备启动...";
            LaunchProgress = 0.9;

            var settings = new LaunchSettings
            {
                JavaPath = Instance.JavaPath,
                MinMemory = Instance.Config?.MinMemory ?? 2048,
                MaxMemory = Instance.Config?.MaxMemory ?? 4096,
                PlayerName = "Player",
                PlayerUuid = "00000000-0000-0000-0000-000000000000",
                AccessToken = "0",
                UserType = "offline",
                WindowWidth = Instance.Config?.WindowWidth ?? 854,
                WindowHeight = Instance.Config?.WindowHeight ?? 480,
                LauncherName = "EchoCL",
                LauncherVersion = "1.0.0",
                GcType = Instance.Config?.GcType ?? "G1GC",
                CustomJvmArgs = Instance.Config?.CustomJvmArgs ?? string.Empty,
                CustomGameArgs = Instance.Config?.CustomGameArgs ?? string.Empty,
                SystemProperties = Instance.Config?.SystemProperties ?? new Dictionary<string, string>()
            };

            var result = await _gameLauncherService.LaunchGameAsync(Instance, settings);
            if (result != null)
            {
                StatusText = $"游戏已启动 (PID: {result.ProcessId})";
                Instance.LastPlayedAt = DateTime.Now;
                await _databaseService.SaveInstanceAsync(Instance);
            }
            else
            {
                StatusText = "启动失败";
            }
        }
        catch (Exception ex)
        {
            StatusText = $"启动失败：{ex.Message}";
            _dialogService.ShowError($"启动 Minecraft 失败：\n{ex.Message}", "错误");
        }
        finally
        {
            IsLaunching = false;
            await CheckVersionFilesAsync();
        }
    }

    [RelayCommand]
    private async Task DownloadVersion()
    {
        if (Instance == null) return;

        IsLaunching = true;
        StatusText = "正在下载/验证版本文件...";
        LaunchProgress = 0;

        try
        {
            var progress = new Progress<DownloadProgress>(p => 
            {
                LaunchProgress = p.Progress;
                StatusText = p.Status switch
                {
                    DownloadStatus.Downloading => "正在下载文件...",
                    DownloadStatus.Completed => "下载完成",
                    _ => "准备中..."
                };
            });

            var success = await _versionDownloadService.DownloadVersionAsync(Instance.VersionId, progress);
            
            if (success)
            {
                StatusText = "下载完成";
                await CheckVersionFilesAsync();
                _dialogService.ShowInfo("版本文件下载完成", "成功");
            }
            else
            {
                StatusText = "下载失败";
                _dialogService.ShowError("版本文件下载失败，请检查网络连接", "错误");
            }
        }
        catch (Exception ex)
        {
            StatusText = $"下载失败：{ex.Message}";
            _dialogService.ShowError($"下载失败：\n{ex.Message}", "错误");
        }
        finally
        {
            IsLaunching = false;
        }
    }

    [RelayCommand]
    private void BrowseJava()
    {
        var file = _dialogService.OpenFileDialog("Java 可执行文件|java.exe;javaw.exe|所有文件|*.*", "选择 Java");
        if (!string.IsNullOrEmpty(file))
        {
            var javaInfo = JavaDetector.GetJavaInfo(file);
            if (javaInfo != null)
            {
                var displayItem = new JavaDisplayItem
                {
                    Path = javaInfo.Path,
                    Version = javaInfo.Version,
                    Architecture = javaInfo.Architecture,
                    Vendor = javaInfo.Vendor,
                    DisplayText = $"{javaInfo.Version} ({javaInfo.Architecture}) - {javaInfo.Vendor} - {javaInfo.Path}"
                };

                var existing = JavaList.FirstOrDefault(j => 
                    string.Equals(j.Path, file, StringComparison.OrdinalIgnoreCase));
                if (existing == null)
                {
                    JavaList.Add(displayItem);
                }
                else
                {
                    displayItem = existing;
                }

                SelectedJava = displayItem;
                if (Instance != null)
                    Instance.JavaPath = displayItem.Path;
            }
            else
            {
                _dialogService.ShowError("无法识别所选 Java 文件", "错误");
            }
        }
    }

    [RelayCommand]
    private void EditInstance()
    {
        if (Instance != null)
        {
            var name = _dialogService.ShowInput("请输入实例名称：", "编辑实例", Instance.Name);
            if (!string.IsNullOrEmpty(name) && name != Instance.Name)
            {
                Instance.Name = name;
                _databaseService.SaveInstanceAsync(Instance).Wait();
                _dialogService.ShowInfo("实例已更新", "成功");
            }
        }
    }

    [RelayCommand]
    private void OpenFolder()
    {
        if (Instance != null && Directory.Exists(Instance.GameDir))
        {
            System.Diagnostics.Process.Start("explorer.exe", Instance.GameDir);
        }
    }

    [RelayCommand]
    private void ToggleMod(ModInfo? mod)
    {
        if (mod != null)
        {
            mod.Enabled = !mod.Enabled;
            var ext = mod.Enabled ? ".jar" : ".disabled";
            var currentPath = mod.FilePath;
            var newPath = currentPath.EndsWith(".disabled") 
                ? currentPath[..^9] + ".jar" 
                : currentPath + ".disabled";
            
            if (File.Exists(currentPath) && !File.Exists(newPath))
            {
                File.Move(currentPath, newPath);
                mod.FilePath = newPath;
            }
        }
    }

    [RelayCommand]
    private void DeleteMod(ModInfo? mod)
    {
        if (mod != null && _dialogService.ShowConfirm($"确定要删除模组 \"{mod.FileName}\" 吗？", "删除确认"))
        {
            if (File.Exists(mod.FilePath))
            {
                File.Delete(mod.FilePath);
                InstalledMods.Remove(mod);
                _dialogService.ShowInfo("模组已删除", "成功");
            }
        }
    }

    [RelayCommand]
    private void AddMods()
    {
        if (Instance == null) return;

        var files = _dialogService.OpenMultipleFiles("模组文件|*.jar|所有文件|*.*", "选择模组文件");
        if (files != null && files.Any())
        {
            var modsDir = Path.Combine(Instance.GameDir ?? string.Empty, "mods");
            Directory.CreateDirectory(modsDir);

            foreach (var file in files)
            {
                var destPath = Path.Combine(modsDir, Path.GetFileName(file));
                if (!File.Exists(destPath))
                {
                    File.Copy(file, destPath);
                }
            }

            _ = LoadModsAsync();
            _dialogService.ShowInfo("模组已添加", "成功");
        }
    }

    [RelayCommand]
    private async Task CheckModConflicts()
    {
        if (Instance == null) return;

        var conflicts = await _modManagerService.DetectConflictsAsync(InstalledMods.ToList());
        if (conflicts.Any())
        {
            var message = string.Join("\n", conflicts.Select(c => $"冲突: {c.ModA.Name} 与 {c.ModB.Name}"));
            _dialogService.ShowError($"检测到 {conflicts.Count} 个冲突：\n{message}", "模组冲突");
        }
        else
        {
            _dialogService.ShowInfo("未检测到模组冲突", "检查完成");
        }
    }

    [RelayCommand]
    private async Task ExportInstance()
    {
        if (Instance == null) return;

        var path = _dialogService.SaveFileDialog("整合包文件|*.zip|所有文件|*.*", "导出整合包", "zip");
        if (!string.IsNullOrEmpty(path))
        {
            try
            {
                await _modpackService.ExportModpackAsync(Instance, path);
                _dialogService.ShowInfo("整合包导出成功", "成功");
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"导出失败：{ex.Message}", "错误");
            }
        }
    }

    [RelayCommand]
    private void AddServer()
    {
        var name = _dialogService.ShowInput("服务器名称：", "添加服务器", "新服务器");
        if (!string.IsNullOrEmpty(name))
        {
            var ip = _dialogService.ShowInput("服务器IP：", "添加服务器", "localhost");
            if (!string.IsNullOrEmpty(ip))
            {
                var port = 25565;
                var portStr = _dialogService.ShowInput("服务器端口：", "添加服务器", "25565");
                if (int.TryParse(portStr, out var p)) port = p;

                Servers.Add(new ServerInfo { Name = name, Ip = ip, Port = port });
                _dialogService.ShowInfo("服务器已添加", "成功");
            }
        }
    }

    [RelayCommand]
    private void DeleteServer(ServerInfo? server)
    {
        if (server != null && _dialogService.ShowConfirm($"确定要删除服务器 \"{server.Name}\" 吗？", "删除确认"))
        {
            Servers.Remove(server);
        }
    }

    [RelayCommand]
    private void LaunchToServer(ServerInfo? server)
    {
        if (server != null)
        {
            _dialogService.ShowInfo($"准备连接到 {server.Name} ({server.Ip}:{server.Port})", "连接服务器");
        }
    }

    [RelayCommand]
    private void DeleteWorld(string? worldName)
    {
        if (string.IsNullOrEmpty(worldName) || Instance == null) return;

        if (_dialogService.ShowConfirm($"确定要删除存档 \"{worldName}\" 吗？此操作不可撤销！", "删除确认"))
        {
            var worldDir = Path.Combine(Instance.GameDir ?? string.Empty, "saves", worldName);
            if (Directory.Exists(worldDir))
            {
                Directory.Delete(worldDir, true);
                Worlds.Remove(worldName);
                _dialogService.ShowInfo("存档已删除", "成功");
            }
        }
    }

    [RelayCommand]
    private void OpenScreenshot(string? path)
    {
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            System.Diagnostics.Process.Start("explorer.exe", "/select," + path);
        }
    }

    [RelayCommand]
    private void DeleteScreenshot(string? path)
    {
        if (!string.IsNullOrEmpty(path) && _dialogService.ShowConfirm("确定要删除此截图吗？", "删除确认"))
        {
            if (File.Exists(path))
            {
                File.Delete(path);
                Screenshots.Remove(path);
            }
        }
    }

    private static int ParseMcMajorVersion(string mcVersion)
    {
        var match = System.Text.RegularExpressions.Regex.Match(mcVersion, @"1\.(\d+)");
        if (match.Success && int.TryParse(match.Groups[1].Value, out var major))
            return major;
        return 999;
    }

    private void OnLogOutput(string message)
    {
        StatusText = message;
    }

    private void OnErrorOutput(string message)
    {
        StatusText = $"错误: {message}";
    }

    private void OnGameExited(int exitCode)
    {
        StatusText = exitCode == 0 ? "游戏已正常退出" : $"游戏异常退出 (代码: {exitCode})";
    }
}

public class JavaDisplayItem
{
    public string Path { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Architecture { get; set; } = string.Empty;
    public string Vendor { get; set; } = string.Empty;
    public string DisplayText { get; set; } = string.Empty;
}

public class ServerInfo
{
    public string Name { get; set; } = string.Empty;
    public string Ip { get; set; } = string.Empty;
    public int Port { get; set; } = 25565;
}
