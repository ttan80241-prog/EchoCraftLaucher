using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Configs;
using EchoCL.Models.Instance;
using EchoCL.Services;
using EchoCL.Services.Interfaces;

namespace EchoCL.ViewModels;

public partial class InstanceListViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IDatabaseService _databaseService;
    private readonly IModpackService _modpackService;
    private readonly ConfigManager _configManager;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedFilter = "全部";

    [ObservableProperty]
    private bool _isLoading;

    public ObservableCollection<GameInstance> Instances { get; } = new();

    public string[] FilterOptions { get; } = { "全部", "原版", "Fabric", "Forge", "NeoForge", "Quilt", "收藏" };

    public InstanceListViewModel(INavigationService navigationService, IDialogService dialogService,
                                IDatabaseService databaseService, IModpackService modpackService,
                                ConfigManager configManager)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _databaseService = databaseService;
        _modpackService = modpackService;
        _configManager = configManager;

        _ = LoadInstancesAsync();
    }

    private async Task LoadInstancesAsync()
    {
        IsLoading = true;
        try
        {
            var instances = await _databaseService.GetAllInstancesAsync();
            Instances.Clear();
            foreach (var instance in instances)
            {
                Instances.Add(instance);
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"加载实例失败：{ex.Message}", "错误");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void CreateInstance()
    {
        var name = _dialogService.ShowInput("请输入实例名称：", "创建实例", "新实例");
        if (!string.IsNullOrEmpty(name))
        {
            var instance = new GameInstance
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                VersionId = "1.21.1",
                GameDir = Path.Combine(_configManager.Current.GameRootPath, "instances", name),
                CreatedAt = DateTime.Now,
                Config = new InstanceConfig
                {
                    MinMemory = 2048,
                    MaxMemory = 4096,
                    WindowWidth = 854,
                    WindowHeight = 480
                }
            };

            System.IO.Directory.CreateDirectory(instance.GameDir!);
            _databaseService.SaveInstanceAsync(instance).Wait();
            Instances.Add(instance);
        }
    }

    [RelayCommand]
    private async Task ImportInstance()
    {
        var file = _dialogService.OpenFileDialog(
            "整合包文件|*.zip;*.mrpack;*.curseforge|所有文件|*.*",
            "导入整合包");
        if (!string.IsNullOrEmpty(file))
        {
            IsLoading = true;
            try
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var instance = await _modpackService.ImportModpackAsync(file, name);
                if (instance != null)
                {
                    await _databaseService.SaveInstanceAsync(instance);
                    Instances.Add(instance);
                    _dialogService.ShowInfo("整合包导入成功", "成功");
                }
                else
                {
                    _dialogService.ShowError("整合包导入失败", "错误");
                }
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"导入失败：{ex.Message}", "错误");
            }
            finally
            {
                IsLoading = false;
            }
        }
    }

    [RelayCommand]
    private void OpenInstance(GameInstance? instance)
    {
        if (instance != null)
        {
            _navigationService.NavigateTo<InstanceDetailViewModel>(instance);
        }
    }

    [RelayCommand]
    private void LaunchInstance(GameInstance? instance)
    {
        if (instance != null)
        {
            _dialogService.ShowInfo($"启动 {instance.Name}", "启动游戏");
        }
    }

    [RelayCommand]
    private async Task DeleteInstance(GameInstance? instance)
    {
        if (instance != null && _dialogService.ShowConfirm(
                $"确定要删除实例 \"{instance.Name}\" 吗？\n此操作不可撤销！",
                "删除确认"))
        {
            await _databaseService.DeleteInstanceAsync(instance.Id);
            Instances.Remove(instance);
        }
    }

    [RelayCommand]
    private void OpenInstanceFolder(GameInstance? instance)
    {
        if (instance != null && Directory.Exists(instance.GameDir))
        {
            System.Diagnostics.Process.Start("explorer.exe", instance.GameDir);
        }
    }

    [RelayCommand]
    private async Task RefreshInstances()
    {
        await LoadInstancesAsync();
    }

    [RelayCommand]
    private async Task ExportInstance(GameInstance? instance)
    {
        if (instance != null)
        {
            var path = _dialogService.SaveFileDialog(
                "整合包文件|*.zip|所有文件|*.*",
                "导出整合包",
                "zip");
            if (!string.IsNullOrEmpty(path))
            {
                IsLoading = true;
                try
                {
                    await _modpackService.ExportModpackAsync(instance, path);
                    _dialogService.ShowInfo("整合包导出成功", "成功");
                }
                catch (Exception ex)
                {
                    _dialogService.ShowError($"导出失败：{ex.Message}", "错误");
                }
                finally
                {
                    IsLoading = false;
                }
            }
        }
    }
}
