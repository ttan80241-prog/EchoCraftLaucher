using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Configs;
using EchoCL.Models.Download;
using EchoCL.Models.Version;
using EchoCL.Services;
using EchoCL.Services.Interfaces;

namespace EchoCL.ViewModels;

public partial class VersionListViewModel : ObservableObject, INavigationAware
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IVersionDownloadService _versionDownloadService;
    private readonly ConfigManager _configManager;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusText = "就绪";

    [ObservableProperty]
    private double _downloadProgress;

    [ObservableProperty]
    private bool _isDownloading;

    [ObservableProperty]
    private VersionInfo? _selectedVersion;

    public ObservableCollection<VersionItem> Versions { get; } = new();
    public ObservableCollection<LoaderVersion> FabricVersions { get; } = new();
    public ObservableCollection<LoaderVersion> ForgeVersions { get; } = new();
    public ObservableCollection<LoaderVersion> NeoForgeVersions { get; } = new();
    public ObservableCollection<LoaderVersion> QuiltVersions { get; } = new();

    public VersionListViewModel(INavigationService navigationService, IDialogService dialogService,
                               IVersionDownloadService versionDownloadService, ConfigManager configManager)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _versionDownloadService = versionDownloadService;
        _configManager = configManager;

        _versionDownloadService.DownloadProgressChanged += OnDownloadProgressChanged;
        _versionDownloadService.DownloadCompleted += OnDownloadCompleted;
    }

    public void OnNavigatedTo(object parameter)
    {
        _ = LoadVersionsAsync();
    }

    public void OnNavigatedFrom()
    {
    }

    private async Task LoadVersionsAsync()
    {
        IsLoading = true;
        StatusText = "正在获取版本列表...";

        try
        {
            var manifest = await _versionDownloadService.FetchVersionManifestAsync();
            if (manifest != null)
            {
                Versions.Clear();
                foreach (var version in manifest.Versions.Take(30))
                {
                    Versions.Add(new VersionItem
                    {
                        Id = version.Id,
                        Type = version.Type,
                        ReleaseTime = version.ReleaseTime
                    });
                }
            }

            await LoadLoaderVersions();
            StatusText = "加载完成";
        }
        catch (Exception ex)
        {
            StatusText = $"加载失败: {ex.Message}";
            _dialogService.ShowError($"加载版本列表失败：{ex.Message}", "错误");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadLoaderVersions()
    {
        FabricVersions.Clear();
        ForgeVersions.Clear();
        NeoForgeVersions.Clear();
        QuiltVersions.Clear();

        var fabricVersions = await _versionDownloadService.FetchFabricVersionsAsync("");
        foreach (var v in fabricVersions.Take(10))
            FabricVersions.Add(v);

        var forgeVersions = await _versionDownloadService.FetchForgeVersionsAsync("");
        foreach (var v in forgeVersions.Take(10))
            ForgeVersions.Add(v);

        var neoforgeVersions = await _versionDownloadService.FetchNeoForgeVersionsAsync("");
        foreach (var v in neoforgeVersions.Take(10))
            NeoForgeVersions.Add(v);

        var quiltVersions = await _versionDownloadService.FetchQuiltVersionsAsync("");
        foreach (var v in quiltVersions.Take(10))
            QuiltVersions.Add(v);
    }

    [RelayCommand]
    private async Task DownloadVersion(VersionItem version)
    {
        if (IsDownloading) return;

        IsDownloading = true;
        DownloadProgress = 0;
        StatusText = $"正在下载 {version.Id}...";

        try
        {
            var progress = new Progress<DownloadProgress>(p => DownloadProgress = p.Progress);
            var success = await _versionDownloadService.DownloadVersionAsync(version.Id, progress);

            if (success)
            {
                _dialogService.ShowInfo($"版本 {version.Id} 下载完成", "成功");
            }
            else
            {
                _dialogService.ShowError($"版本 {version.Id} 下载失败", "错误");
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"下载失败：{ex.Message}", "错误");
        }
        finally
        {
            IsDownloading = false;
        }
    }

    [RelayCommand]
    private async Task InstallLoader(LoaderVersion loader)
    {
        if (IsDownloading) return;

        IsDownloading = true;
        DownloadProgress = 0;
        StatusText = $"正在安装 {loader.Type} {loader.Version}...";

        try
        {
            var success = false;
            var progress = new Progress<DownloadProgress>(p => DownloadProgress = p.Progress);

            switch (loader.Type)
            {
                case "Fabric":
                    success = await _versionDownloadService.InstallFabricAsync(loader.MinecraftVersion, loader.Version, progress);
                    break;
                case "Forge":
                    success = await _versionDownloadService.InstallForgeAsync(loader.MinecraftVersion, loader.Version, progress);
                    break;
                case "NeoForge":
                    success = await _versionDownloadService.InstallNeoForgeAsync(loader.MinecraftVersion, loader.Version, progress);
                    break;
                case "Quilt":
                    success = await _versionDownloadService.InstallQuiltAsync(loader.MinecraftVersion, loader.Version, progress);
                    break;
            }

            if (success)
            {
                _dialogService.ShowInfo($"{loader.Type} {loader.Version} 安装完成", "成功");
                await LoadVersionsAsync();
            }
            else
            {
                _dialogService.ShowError($"{loader.Type} {loader.Version} 安装失败", "错误");
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"安装失败：{ex.Message}", "错误");
        }
        finally
        {
            IsDownloading = false;
        }
    }

    private void OnDownloadProgressChanged(DownloadProgress e)
    {
        DownloadProgress = e.Progress;
    }

    private void OnDownloadCompleted(bool success)
    {
        IsDownloading = false;
        if (success)
            StatusText = "下载完成";
        else
            StatusText = "下载失败";
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.GoBack();
    }
}

public class VersionItem
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTime ReleaseTime { get; set; }
    public string DisplayType => Type switch
    {
        "release" => "正式版",
        "snapshot" => "快照版",
        "old_alpha" => "旧版Alpha",
        "old_beta" => "旧版Beta",
        _ => Type
    };
}