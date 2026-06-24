using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Models;
using EchoCL.Services;

namespace EchoCL.ViewModels;

public partial class ResourceDetailViewModel : ObservableObject, INavigationAware
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IAggregateSearchService _searchService;

    [ObservableProperty]
    private ResourceItem? _resource;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusText = "加载中...";

    [ObservableProperty]
    private bool _isDownloading;

    [ObservableProperty]
    private string _downloadStatus = string.Empty;

    [ObservableProperty]
    private double _downloadProgress;

    public ObservableCollection<ResourceVersion> Versions { get; } = new();

    public ResourceDetailViewModel(INavigationService navigationService, IDialogService dialogService,
                                   IAggregateSearchService searchService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _searchService = searchService;
    }

    public void OnNavigatedTo(object parameter)
    {
        if (parameter is ResourceItem resource)
        {
            Resource = resource;
            _ = LoadVersionsAsync();
        }
    }

    public void OnNavigatedFrom()
    {
    }

    private async Task LoadVersionsAsync()
    {
        if (Resource == null) return;

        IsLoading = true;
        StatusText = "正在加载版本列表...";
        Versions.Clear();

        try
        {
            var versions = await _searchService.GetVersionsAsync(Resource);
            
            foreach (var version in versions.OrderByDescending(v => v.ReleaseDate))
            {
                Versions.Add(version);
            }

            StatusText = Versions.Count > 0 ? $"共 {Versions.Count} 个版本" : "暂无版本";
        }
        catch (Exception ex)
        {
            StatusText = "加载失败";
            _dialogService.ShowError($"加载版本列表失败：{ex.Message}", "错误");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.GoBack();
    }

    [RelayCommand]
    private async Task DownloadVersion(ResourceVersion? version)
    {
        if (version == null || Resource == null) return;

        var ext = Path.GetExtension(version.FileName);
        if (string.IsNullOrEmpty(ext))
            ext = ".jar";

        var loaderNames = version.Loaders.Count > 0 ? string.Join("/", version.Loaders.Take(2)) : "资源";
        var filter = $"{loaderNames} 文件|*{ext}|所有文件|*.*";
        var savePath = _dialogService.SaveFileDialog(filter, "保存文件", version.FileName);
        
        if (string.IsNullOrEmpty(savePath))
            return;

        IsDownloading = true;
        DownloadStatus = $"正在下载：{version.Name}";
        DownloadProgress = 0;

        try
        {
            var progress = new Progress<double>(p => DownloadProgress = p);
            await _searchService.DownloadVersionAsync(version, savePath, progress);

            DownloadStatus = "下载完成";
            _dialogService.ShowInfo($"{version.Name}\n\n已保存到：{savePath}", "下载完成");
        }
        catch (Exception ex)
        {
            DownloadStatus = "下载失败";
            _dialogService.ShowError($"下载失败：{ex.Message}", "错误");
        }
        finally
        {
            IsDownloading = false;
            DownloadProgress = 0;
        }
    }

    [RelayCommand]
    private void OpenInBrowser()
    {
        if (Resource == null || string.IsNullOrEmpty(Resource.PageUrl)) return;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Resource.PageUrl) { UseShellExecute = true });
        }
        catch
        {
        }
    }
}
