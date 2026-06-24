using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Models.Mod;
using EchoCL.Services;

namespace EchoCL.ViewModels;

public partial class ModManagerViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedCategory = "全部";

    [ObservableProperty]
    private bool _showConflictWarning;

    [ObservableProperty]
    private int _conflictCount;

    public string[] TabNames { get; } = { "本地模组", "Modrinth 市场", "CurseForge", "冲突检测" };
    public string[] Categories { get; } = { "全部", "科技", "魔法", "冒险", "装饰", "优化", "光影", "其他" };

    public ObservableCollection<ModInfo> Mods { get; } = new();
    public ObservableCollection<ModCategory> ModCategories { get; } = new();
    public ObservableCollection<ModConflict> Conflicts { get; } = new();

    public ModManagerViewModel(INavigationService navigationService, IDialogService dialogService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    private void ImportMod()
    {
        var files = _dialogService.OpenFileDialog(
            "模组文件|*.jar;*.zip|所有文件|*.*",
            "导入模组");
        if (!string.IsNullOrEmpty(files))
        {
            _dialogService.ShowInfo($"导入：{files}", "导入模组");
        }
    }

    [RelayCommand]
    private void ImportFolder()
    {
        var folder = _dialogService.OpenFolderDialog("选择模组文件夹");
        if (!string.IsNullOrEmpty(folder))
        {
            _dialogService.ShowInfo($"导入文件夹：{folder}", "导入模组");
        }
    }

    [RelayCommand]
    private void EnableMod(ModInfo? mod)
    {
        if (mod != null)
            mod.Enabled = !mod.Enabled;
    }

    [RelayCommand]
    private void EnableAllMods()
    {
        foreach (var mod in Mods)
            mod.Enabled = true;
    }

    [RelayCommand]
    private void DisableAllMods()
    {
        foreach (var mod in Mods)
            mod.Enabled = false;
    }

    [RelayCommand]
    private void DeleteMod(ModInfo? mod)
    {
        if (mod != null && _dialogService.ShowConfirm(
                $"确定要删除模组 \"{mod.Name}\" 吗？",
                "删除确认"))
        {
            Mods.Remove(mod);
        }
    }

    [RelayCommand]
    private void OpenModFolder()
    {
        _dialogService.ShowInfo("打开模组文件夹功能开发中...", "提示");
    }

    [RelayCommand]
    private void CheckConflicts()
    {
        ShowConflictWarning = true;
        ConflictCount = Conflicts.Count;
    }

    [RelayCommand]
    private void AutoSortMods()
    {
        _dialogService.ShowInfo("自动排序模组功能开发中...", "提示");
    }

    [RelayCommand]
    private void SearchModrinth()
    {
        _dialogService.ShowInfo("Modrinth 搜索功能开发中...", "提示");
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.GoBack();
    }
}
