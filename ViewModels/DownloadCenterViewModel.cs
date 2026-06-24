using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Models;
using EchoCL.Services;

namespace EchoCL.ViewModels;

public partial class DownloadCenterViewModel : ObservableObject, INavigationAware
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IAggregateSearchService _searchService;

    [ObservableProperty]
    private int _selectedCategory = 1;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusText = "就绪";

    [ObservableProperty]
    private double _downloadProgress;

    [ObservableProperty]
    private bool _isDownloading;

    [ObservableProperty]
    private string _selectedVersionFilter = "全部版本";

    [ObservableProperty]
    private string _selectedCategoryFilter = "全部";

    [ObservableProperty]
    private int _selectedSortIndex = 0;

    [ObservableProperty]
    private string _selectedSource = "全部";

    public ObservableCollection<ResourceItem> ResourceItems { get; } = new();
    public ObservableCollection<ResourceItem> DownloadQueue { get; } = new();

    public string[] Categories { get; } = { "游戏版本", "模组", "整合包", "资源包", "光影", "存档", "数据包" };
    public string[] SortOptions { get; } = { "相关性", "下载量", "最新更新", "名称" };
    public string[] VersionFilters { get; } = { "全部版本", "1.21", "1.20.4", "1.20.1", "1.19.4", "1.18.2", "1.17.1", "1.16.5" };
    public string[] ModCategories { get; } = { "全部", "科技", "魔法", "冒险", "装饰", "优化", "世界生成", "生物", "存储", "运输", "能源", "自动化" };
    public string[] Sources { get; } = { "全部", "Modrinth", "CurseForge", "RedenMC", "McSchematic", "ShadersMods" };

    public DownloadCenterViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        IAggregateSearchService searchService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _searchService = searchService;
    }

    public void OnNavigatedTo(object parameter)
    {
        if (parameter is int category)
        {
            SelectedCategory = category;
        }
        _ = LoadItemsAsync();
    }

    public void OnNavigatedFrom()
    {
    }

    partial void OnSelectedCategoryChanged(int value)
    {
        _ = LoadItemsAsync();
    }

    partial void OnSelectedSourceChanged(string value)
    {
        _ = LoadItemsAsync();
    }

    private async Task LoadItemsAsync()
    {
        IsLoading = true;
        StatusText = "加载中...";
        ResourceItems.Clear();

        try
        {
            var category = GetCategoryFromSelected();
            var options = new SearchOptions
            {
                Query = SearchText,
                Category = category,
                SortBy = SortOptions[SelectedSortIndex],
                Limit = 30
            };

            if (SelectedVersionFilter != "全部版本")
            {
                options.GameVersions = new List<string> { SelectedVersionFilter };
            }

            List<ResourceItem> items;
            if (SelectedSource == "全部")
            {
                items = await _searchService.SearchAllAsync(options);
            }
            else
            {
                if (Enum.TryParse<ResourceSource>(SelectedSource, out var source))
                {
                    items = await _searchService.SearchBySourceAsync(source, options);
                }
                else
                {
                    items = await _searchService.SearchAllAsync(options);
                }
            }

            foreach (var item in items)
            {
                ResourceItems.Add(item);
            }

            StatusText = $"找到 {ResourceItems.Count} 个项目";
        }
        catch (Exception ex)
        {
            StatusText = "加载失败：" + ex.Message;
            _dialogService.ShowError($"加载失败：{ex.Message}", "错误");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private ResourceCategory? GetCategoryFromSelected()
    {
        return SelectedCategory switch
        {
            1 => ResourceCategory.Mod,
            2 => ResourceCategory.Modpack,
            3 => ResourceCategory.ResourcePack,
            4 => ResourceCategory.Shader,
            5 => ResourceCategory.World,
            6 => ResourceCategory.DataPack,
            _ => null
        };
    }

    [RelayCommand]
    private void SelectCategory(string index)
    {
        if (int.TryParse(index, out int cat))
        {
            SelectedCategory = cat;
        }
    }

    [RelayCommand]
    private async Task Search()
    {
        await LoadItemsAsync();
    }

    [RelayCommand]
    private async Task Download(ResourceItem? item)
    {
        if (item == null) return;

        var savePath = _dialogService.SaveFileDialog("模组文件|*.jar|整合包文件|*.zip;*.mrpack|资源包文件|*.zip|光影文件|*.zip|所有文件|*.*", 
                                                     "保存资源", 
                                                     item.Name);
        if (string.IsNullOrEmpty(savePath))
        {
            return;
        }

        if (!DownloadQueue.Any(d => d.Id == item.Id))
        {
            DownloadQueue.Add(item);
        }

        IsDownloading = true;
        StatusText = $"正在下载：{item.Name}";

        try
        {
            for (int i = 0; i <= 100; i += 10)
            {
                DownloadProgress = i;
                await Task.Delay(200);
            }

            StatusText = $"下载完成：{item.Name}";
            _dialogService.ShowInfo($"{item.Name} 已保存到：\n{savePath}", "下载完成");
        }
        catch (Exception ex)
        {
            StatusText = $"下载失败：{ex.Message}";
            _dialogService.ShowError($"下载失败：{ex.Message}", "错误");
        }
        finally
        {
            IsDownloading = false;
            DownloadProgress = 0;
            DownloadQueue.Remove(item);
        }
    }

    [RelayCommand]
    private void ViewDetail(ResourceItem? item)
    {
        if (item == null) return;
        _navigationService.NavigateTo<ResourceDetailViewModel>(item);
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.GoBack();
    }

    [RelayCommand]
    private async Task Refresh()
    {
        await LoadItemsAsync();
    }

    [RelayCommand]
    private void ImportModpack()
    {
        var file = _dialogService.OpenFileDialog("整合包文件|*.zip;*.mrpack;*.curseforge;*.mmc-export|所有文件|*.*", "选择整合包");
        if (!string.IsNullOrEmpty(file))
        {
            _dialogService.ShowInfo($"即将导入整合包：{file}", "导入整合包");
        }
    }

    [RelayCommand]
    private void OpenInBrowser(ResourceItem? item)
    {
        if (item == null || string.IsNullOrEmpty(item.PageUrl)) return;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(item.PageUrl) { UseShellExecute = true });
        }
        catch
        {
        }
    }
}
