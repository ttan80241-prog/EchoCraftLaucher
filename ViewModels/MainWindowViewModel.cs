using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Models.Download;
using EchoCL.Services;

namespace EchoCL.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private string _windowTitle = "EchoCL - Minecraft 启动器";

    [ObservableProperty]
    private double _windowWidth = 1200;

    [ObservableProperty]
    private double _windowHeight = 720;

    [ObservableProperty]
    private bool _isTopmost;

    [ObservableProperty]
    private string _statusText = "就绪";

    [ObservableProperty]
    private double _globalDownloadProgress;

    [ObservableProperty]
    private string _globalDownloadStatus = string.Empty;

    [ObservableProperty]
    private DownloadTask? _activeDownload;

    [ObservableProperty]
    private bool _showDownloadPanel;

    [ObservableProperty]
    private int _activeSidebarIndex;

    [ObservableProperty]
    private string _selectedAccountName = "未登录";

    [ObservableProperty]
    private string? _selectedAccountAvatar;

    public MainWindowViewModel(INavigationService navigationService, IDialogService dialogService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    private void NavigateToHome()
    {
        ActiveSidebarIndex = 0;
        _navigationService.NavigateTo<HomeViewModel>();
    }

    [RelayCommand]
    private void NavigateToInstances()
    {
        ActiveSidebarIndex = 1;
        _navigationService.NavigateTo<InstanceListViewModel>();
    }

    [RelayCommand]
    private void NavigateToModCenter()
    {
        ActiveSidebarIndex = 2;
        _navigationService.NavigateTo<ModManagerViewModel>();
    }

    [RelayCommand]
    private void NavigateToTools()
    {
        ActiveSidebarIndex = 3;
        _navigationService.NavigateTo<ToolListViewModel>();
    }

    [RelayCommand]
    private void NavigateToAccounts()
    {
        _navigationService.NavigateTo<AccountListViewModel>();
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        ActiveSidebarIndex = 4;
        _navigationService.NavigateTo<PersonalizationViewModel>();
    }

    [RelayCommand]
    private void ToggleDownloadPanel()
    {
        ShowDownloadPanel = !ShowDownloadPanel;
    }

    [RelayCommand]
    private void OpenDownloadManager()
    {
        _navigationService.NavigateTo<DownloadManagerViewModel>();
    }

    [RelayCommand]
    private async Task MinimizeToTray()
    {
        await Task.CompletedTask;
    }

    [RelayCommand]
    private void ExitApplication()
    {
        if (_dialogService.ShowConfirm("确定要退出启动器吗？", "退出确认"))
        {
            System.Windows.Application.Current.Shutdown();
        }
    }
}
