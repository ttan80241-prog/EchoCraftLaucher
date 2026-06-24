using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Configs;
using EchoCL.Models.Account;
using EchoCL.Models.Download;
using EchoCL.Models.Instance;
using EchoCL.Models.Version;
using EchoCL.Services;
using EchoCL.Services.Interfaces;

namespace EchoCL.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IDatabaseService _databaseService;
    private readonly IVersionDownloadService _versionDownloadService;
    private readonly ConfigManager _configManager;

    [ObservableProperty]
    private string _currentPage = "Home";

    [ObservableProperty]
    private string _selectedAccountName = "未登录";

    [ObservableProperty]
    private AccountProfile? _currentAccount;

    [ObservableProperty]
    private GameInstance? _selectedInstance;

    [ObservableProperty]
    private VersionInfo? _selectedVersion;

    [ObservableProperty]
    private bool _isSidebarExpanded = true;

    [ObservableProperty]
    private string _statusText = "就绪";

    [ObservableProperty]
    private bool _isDownloading;

    [ObservableProperty]
    private double _downloadProgress;

    public MainViewModel(INavigationService navigationService, IDialogService dialogService,
                        IDatabaseService databaseService, IVersionDownloadService versionDownloadService,
                        ConfigManager configManager)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _databaseService = databaseService;
        _versionDownloadService = versionDownloadService;
        _configManager = configManager;

        _versionDownloadService.DownloadProgressChanged += OnDownloadProgressChanged;
        _versionDownloadService.DownloadCompleted += OnDownloadCompleted;

        LoadLastAccount();
    }

    private async void LoadLastAccount()
    {
        var accounts = await _databaseService.GetAllAccountsAsync();
        var lastAccount = accounts.FirstOrDefault();
        if (lastAccount != null)
        {
            CurrentAccount = lastAccount;
            SelectedAccountName = lastAccount.PlayerName;
        }
    }

    [RelayCommand]
    private void NavigateTo(string page)
    {
        CurrentPage = page;
        
        switch (page)
        {
            case "Home":
                _navigationService.NavigateTo<HomeViewModel>();
                break;
            case "InstanceList":
                _navigationService.NavigateTo<InstanceListViewModel>();
                break;
            case "VersionList":
                _navigationService.NavigateTo<VersionListViewModel>();
                break;
            case "AccountList":
                _navigationService.NavigateTo<AccountListViewModel>();
                break;
            case "Settings":
                _navigationService.NavigateTo<SettingsViewModel>();
                break;
            case "Tools":
                _navigationService.NavigateTo<ToolsViewModel>();
                break;
            case "DownloadCenter":
                _navigationService.NavigateTo<DownloadCenterViewModel>();
                break;
        }
    }

    [RelayCommand]
    private void Login()
    {
        _navigationService.NavigateTo<AccountLoginViewModel>("microsoft");
    }

    [RelayCommand]
    private void ManageAccounts()
    {
        NavigateTo("AccountList");
    }

    [RelayCommand]
    private void ViewInstance(GameInstance instance)
    {
        SelectedInstance = instance;
        _navigationService.NavigateTo<InstanceDetailViewModel>(instance);
    }

    [RelayCommand]
    private void LaunchInstance(GameInstance instance)
    {
        if (instance == null) return;
        
        _navigationService.NavigateTo<InstanceDetailViewModel>(instance);
    }

    [RelayCommand]
    private void DownloadVersion(VersionInfo version)
    {
        if (version == null) return;

        SelectedVersion = version;
        IsDownloading = true;
        DownloadProgress = 0;
        StatusText = $"正在下载版本 {version.Id}...";

        _ = _versionDownloadService.DownloadVersionAsync(version.Id, new Progress<DownloadProgress>(p =>
        {
            DownloadProgress = p.Progress;
        }));
    }

    private void OnDownloadProgressChanged(DownloadProgress e)
    {
        DownloadProgress = e.Progress;
        StatusText = e.Status.ToString();
    }

    private void OnDownloadCompleted(bool success)
    {
        IsDownloading = false;
        if (success)
        {
            StatusText = "下载完成";
            _dialogService.ShowInfo("版本下载完成", "成功");
        }
        else
        {
            StatusText = "下载失败";
            _dialogService.ShowError("版本下载失败", "错误");
        }
    }

    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarExpanded = !IsSidebarExpanded;
    }

    [RelayCommand]
    private void Exit()
    {
        if (_dialogService.ShowConfirm("确定要退出吗？", "确认退出"))
        {
            System.Windows.Application.Current.Shutdown();
        }
    }

    [RelayCommand]
    private void ShowAbout()
    {
        _dialogService.ShowInfo("EchoCL Launcher v1.0.0\n\n一款基于WPF的Minecraft启动器", "关于");
    }
}
