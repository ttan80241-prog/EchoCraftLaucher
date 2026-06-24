using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Services;

namespace EchoCL.ViewModels;

public partial class ToolListViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    public ToolListViewModel(INavigationService navigationService, IDialogService dialogService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    private void OpenServerMOTD()
    {
        _navigationService.NavigateTo<ServerMOTDViewModel>();
    }

    [RelayCommand]
    private void OpenLogViewer()
    {
        _navigationService.NavigateTo<LogViewerViewModel>();
    }

    [RelayCommand]
    private void OpenCrashAnalyzer()
    {
        _dialogService.ShowInfo("崩溃分析工具开发中...", "提示");
    }

    [RelayCommand]
    private void OpenSaveManager()
    {
        _dialogService.ShowInfo("存档管理工具开发中...", "提示");
    }

    [RelayCommand]
    private void OpenResourcePackTool()
    {
        _dialogService.ShowInfo("材质包工具开发中...", "提示");
    }

    [RelayCommand]
    private void OpenBatchOps()
    {
        _dialogService.ShowInfo("批量运维工具开发中...", "提示");
    }
}
