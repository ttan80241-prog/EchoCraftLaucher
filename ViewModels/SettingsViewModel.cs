using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Configs;
using EchoCL.Services;
using EchoCL.UI.Themes;

namespace EchoCL.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly ConfigManager _configManager;
    private readonly ThemeManager _themeManager;
    private bool _isInitialized;

    [ObservableProperty]
    private int _selectedCategory = 0;

    [ObservableProperty]
    private bool _hasChanges;

    // 基础UI设置
    [ObservableProperty] private string _selectedTheme = "Light";
    [ObservableProperty] private bool _followSystemTheme;
    [ObservableProperty] private string _themeColor = "#0078D4";
    [ObservableProperty] private double _uiLauncherOpacity = 100;
    [ObservableProperty] private bool _showLauncherLogo = true;
    [ObservableProperty] private bool _lockWindowSize;
    [ObservableProperty] private bool _showLaunchingHint = true;
    [ObservableProperty] private bool _uiBlur;
    [ObservableProperty] private double _uiBlurValue = 20;
    [ObservableProperty] private int _uiBlurType;
    [ObservableProperty] private double _uiBlurSamplingRate = 50;

    // 字体设置
    [ObservableProperty] private string _fontFamily = "Segoe UI";
    [ObservableProperty] private double _fontSize = 14;
    [ObservableProperty] private string _motdFontFamily = "Segoe UI";

    // 背景设置
    [ObservableProperty] private string? _backgroundImage;
    [ObservableProperty] private double _backgroundOpacity = 1.0;
    [ObservableProperty] private double _backgroundBlur;
    [ObservableProperty] private bool _backgroundColorful;

    // Logo设置
    [ObservableProperty] private int _logoType = 1;
    [ObservableProperty] private string? _logoText = "EchoCL";
    [ObservableProperty] private string? _logoImage;
    [ObservableProperty] private bool _logoLeftAlign;

    // 主页设置
    [ObservableProperty] private int _homepageType = 3;
    [ObservableProperty] private string? _homepageCustomUrl;
    [ObservableProperty] private string _homepagePreset = "McNews";

    // 音乐设置
    [ObservableProperty] private double _musicVolume = 50;
    [ObservableProperty] private bool _musicRandom;
    [ObservableProperty] private bool _musicAuto;
    [ObservableProperty] private bool _musicStartInGame;
    [ObservableProperty] private bool _musicStopInGame;
    [ObservableProperty] private bool _musicSMTC;
    [ObservableProperty] private string _musicPath = "";

    // 路径设置
    [ObservableProperty] private string _gameRootPath = "";
    [ObservableProperty] private string _launcherDataPath = "";
    [ObservableProperty] private string _jreStoragePath = "";
    [ObservableProperty] private string _backupPath = "";
    [ObservableProperty] private string _instancePath = "";
    [ObservableProperty] private string _logPath = "";
    [ObservableProperty] private string _downloadPath = "";
    [ObservableProperty] private string _modPath = "";
    [ObservableProperty] private string _resourcePackPath = "";
    [ObservableProperty] private string _shaderPackPath = "";
    [ObservableProperty] private string _savesPath = "";
    [ObservableProperty] private string _screenshotPath = "";

    // Java设置
    [ObservableProperty] private string? _defaultJavaPath;
    [ObservableProperty] private int _defaultMinMemory = 2048;
    [ObservableProperty] private int _defaultMaxMemory = 4096;
    [ObservableProperty] private string? _gcType = "G1GC";
    [ObservableProperty] private string? _customVmArgs;
    [ObservableProperty] private string? _customGameArgs;

    // 下载设置
    [ObservableProperty] private string _defaultDownloadMirror = "BMCLAPI";
    [ObservableProperty] private int _maxDownloadThreads = 8;
    [ObservableProperty] private bool _enableBreakpointResume = true;
    [ObservableProperty] private long _downloadSpeedLimit;
    [ObservableProperty] private bool _autoCleanCache;
    [ObservableProperty] private int _cacheCleanDays = 30;

    // 日志设置
    [ObservableProperty] private bool _enableLogPanel = true;
    [ObservableProperty] private bool _enableLogColors = true;
    [ObservableProperty] private string? _logLevel = "Info";

    // 窗口设置
    [ObservableProperty] private double _windowWidth = 1200;
    [ObservableProperty] private double _windowHeight = 720;
    [ObservableProperty] private bool _topmost;
    [ObservableProperty] private bool _singleInstance = true;
    [ObservableProperty] private bool _minimizeOnLaunch;
    [ObservableProperty] private bool _restoreOnExit = true;
    [ObservableProperty] private bool _enableTrayIcon = true;

    // 可用选项
    public string[] AvailableThemes { get; } = { "Light", "Dark", "Blue", "Purple", "Green", "Red", "Orange", "Pink", "Teal" };
    public string[] AvailableThemeColors { get; } = { "#0078D4", "#FFB900", "#E81123", "#107C10", "#5C2D91", "#00B4FF", "#FF8C00", "#E8308A", "#008272" };
    public string[] AvailableDownloadMirrors { get; } = { "BMCLAPI", "Mcbbs", "Official" };
    public string[] AvailableGcTypes { get; } = { "G1GC", "CMS", "SerialGC", "ParallelGC", "ZGC", "Shenandoah" };
    public string[] AvailableLogLevels { get; } = { "Debug", "Info", "Warning", "Error" };
    public string[] AvailableFontFamilies { get; } = { "Segoe UI", "Microsoft YaHei", "SimSun", "KaiTi", "FangSong", "Arial", "Tahoma", "Verdana" };
    public double[] AvailableFontSizes { get; } = { 12, 13, 14, 15, 16, 18, 20 };
    public string[] HomepagePresets { get; } = { "Trivia", "EchoCave", "McNews", "SimpleHomepage", "DailyModpack", "McSkin", "OpenBmclapi", "PclMarket", "PclNews", "PclManual", "Magazine", "GitHub", "McUpdateSummary", "PclAnnouncement", "McOfficialFeed" };

    public SettingsViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        ConfigManager configManager,
        ThemeManager themeManager)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _configManager = configManager;
        _themeManager = themeManager;

        try
        {
            LoadFromConfig();
            _isInitialized = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"SettingsViewModel init error: {ex.Message}");
        }
    }

    private void LoadFromConfig()
    {
        var c = _configManager.Current;
        if (c == null) return;

        _selectedTheme = string.IsNullOrEmpty(c.Theme) ? "Light" : c.Theme;
        _followSystemTheme = c.FollowSystemTheme;
        _themeColor = string.IsNullOrEmpty(c.ThemeColor) ? "#0078D4" : c.ThemeColor;
        _uiLauncherOpacity = c.UiLauncherOpacity;
        _showLauncherLogo = c.ShowLauncherLogo;
        _lockWindowSize = c.LockWindowSize;
        _showLaunchingHint = c.ShowLaunchingHint;
        _uiBlur = c.UiBlur;
        _uiBlurValue = c.UiBlurValue;
        _uiBlurType = c.UiBlurType;
        _uiBlurSamplingRate = c.UiBlurSamplingRate;

        _fontFamily = string.IsNullOrEmpty(c.FontFamily) ? "Segoe UI" : c.FontFamily;
        _fontSize = c.FontSize > 0 ? c.FontSize : 14;
        _motdFontFamily = string.IsNullOrEmpty(c.MotdFontFamily) ? "Segoe UI" : c.MotdFontFamily;

        _backgroundImage = c.BackgroundImage;
        _backgroundOpacity = c.BackgroundOpacity;
        _backgroundBlur = c.BackgroundBlur;
        _backgroundColorful = c.BackgroundColorful;

        _logoType = c.LogoType;
        _logoText = c.LogoText;
        _logoImage = c.LogoImage;
        _logoLeftAlign = c.LogoLeftAlign;

        _homepageType = c.HomepageType;
        _homepageCustomUrl = c.HomepageCustomUrl;
        _homepagePreset = string.IsNullOrEmpty(c.HomepagePreset) ? "McNews" : c.HomepagePreset;

        _musicVolume = c.MusicVolume;
        _musicRandom = c.MusicRandom;
        _musicAuto = c.MusicAuto;
        _musicStartInGame = c.MusicStartInGame;
        _musicStopInGame = c.MusicStopInGame;
        _musicSMTC = c.MusicSMTC;
        _musicPath = c.MusicPath ?? "";

        _gameRootPath = c.GameRootPath ?? "";
        _launcherDataPath = c.LauncherDataPath ?? "";
        _jreStoragePath = c.JreStoragePath ?? "";
        _backupPath = c.BackupPath ?? "";
        _instancePath = c.InstancePath ?? "";
        _logPath = c.LogPath ?? "";
        _downloadPath = c.DownloadPath ?? "";
        _modPath = c.ModPath ?? "";
        _resourcePackPath = c.ResourcePackPath ?? "";
        _shaderPackPath = c.ShaderPackPath ?? "";
        _savesPath = c.SavesPath ?? "";
        _screenshotPath = c.ScreenshotPath ?? "";

        _defaultJavaPath = c.DefaultJavaPath;
        _defaultMinMemory = c.DefaultMinMemory;
        _defaultMaxMemory = c.DefaultMaxMemory;
        _gcType = c.GcType;
        _customVmArgs = c.CustomVmArgs;
        _customGameArgs = c.CustomGameArgs;

        _defaultDownloadMirror = string.IsNullOrEmpty(c.DefaultDownloadMirror) ? "BMCLAPI" : c.DefaultDownloadMirror;
        _maxDownloadThreads = c.MaxDownloadThreads;
        _enableBreakpointResume = c.EnableBreakpointResume;
        _downloadSpeedLimit = c.DownloadSpeedLimit;
        _autoCleanCache = c.AutoCleanCache;
        _cacheCleanDays = c.CacheCleanDays;

        _enableLogPanel = c.EnableLogPanel;
        _enableLogColors = c.EnableLogColors;
        _logLevel = c.LogLevel;

        _windowWidth = c.WindowWidth > 0 ? c.WindowWidth : 1200;
        _windowHeight = c.WindowHeight > 0 ? c.WindowHeight : 720;
        _topmost = c.Topmost;
        _singleInstance = c.SingleInstance;
        _minimizeOnLaunch = c.MinimizeOnLaunch;
        _restoreOnExit = c.RestoreOnExit;
        _enableTrayIcon = c.EnableTrayIcon;
    }

    partial void OnSelectedThemeChanged(string value) => CheckForChanges();
    partial void OnFollowSystemThemeChanged(bool value) => CheckForChanges();
    partial void OnThemeColorChanged(string value) => CheckForChanges();
    partial void OnUiLauncherOpacityChanged(double value) => CheckForChanges();
    partial void OnShowLauncherLogoChanged(bool value) => CheckForChanges();
    partial void OnLockWindowSizeChanged(bool value) => CheckForChanges();
    partial void OnShowLaunchingHintChanged(bool value) => CheckForChanges();
    partial void OnUiBlurChanged(bool value) => CheckForChanges();
    partial void OnUiBlurValueChanged(double value) => CheckForChanges();
    partial void OnUiBlurTypeChanged(int value) => CheckForChanges();
    partial void OnUiBlurSamplingRateChanged(double value) => CheckForChanges();
    partial void OnFontFamilyChanged(string value) => CheckForChanges();
    partial void OnFontSizeChanged(double value) => CheckForChanges();
    partial void OnMotdFontFamilyChanged(string value) => CheckForChanges();
    partial void OnBackgroundImageChanged(string? value) => CheckForChanges();
    partial void OnBackgroundOpacityChanged(double value) => CheckForChanges();
    partial void OnBackgroundBlurChanged(double value) => CheckForChanges();
    partial void OnBackgroundColorfulChanged(bool value) => CheckForChanges();
    partial void OnLogoTypeChanged(int value) => CheckForChanges();
    partial void OnLogoTextChanged(string? value) => CheckForChanges();
    partial void OnLogoImageChanged(string? value) => CheckForChanges();
    partial void OnLogoLeftAlignChanged(bool value) => CheckForChanges();
    partial void OnHomepageTypeChanged(int value) => CheckForChanges();
    partial void OnHomepageCustomUrlChanged(string? value) => CheckForChanges();
    partial void OnHomepagePresetChanged(string value) => CheckForChanges();
    partial void OnMusicVolumeChanged(double value) => CheckForChanges();
    partial void OnMusicRandomChanged(bool value) => CheckForChanges();
    partial void OnMusicAutoChanged(bool value) => CheckForChanges();
    partial void OnMusicStartInGameChanged(bool value) => CheckForChanges();
    partial void OnMusicStopInGameChanged(bool value) => CheckForChanges();
    partial void OnMusicSMTCChanged(bool value) => CheckForChanges();
    partial void OnMusicPathChanged(string value) => CheckForChanges();
    partial void OnGameRootPathChanged(string value) => CheckForChanges();
    partial void OnLauncherDataPathChanged(string value) => CheckForChanges();
    partial void OnJreStoragePathChanged(string value) => CheckForChanges();
    partial void OnBackupPathChanged(string value) => CheckForChanges();
    partial void OnInstancePathChanged(string value) => CheckForChanges();
    partial void OnLogPathChanged(string value) => CheckForChanges();
    partial void OnDownloadPathChanged(string value) => CheckForChanges();
    partial void OnModPathChanged(string value) => CheckForChanges();
    partial void OnResourcePackPathChanged(string value) => CheckForChanges();
    partial void OnShaderPackPathChanged(string value) => CheckForChanges();
    partial void OnSavesPathChanged(string value) => CheckForChanges();
    partial void OnScreenshotPathChanged(string value) => CheckForChanges();
    partial void OnDefaultJavaPathChanged(string? value) => CheckForChanges();
    partial void OnDefaultMinMemoryChanged(int value) => CheckForChanges();
    partial void OnDefaultMaxMemoryChanged(int value) => CheckForChanges();
    partial void OnGcTypeChanged(string? value) => CheckForChanges();
    partial void OnCustomVmArgsChanged(string? value) => CheckForChanges();
    partial void OnCustomGameArgsChanged(string? value) => CheckForChanges();
    partial void OnDefaultDownloadMirrorChanged(string value) => CheckForChanges();
    partial void OnMaxDownloadThreadsChanged(int value) => CheckForChanges();
    partial void OnEnableBreakpointResumeChanged(bool value) => CheckForChanges();
    partial void OnDownloadSpeedLimitChanged(long value) => CheckForChanges();
    partial void OnAutoCleanCacheChanged(bool value) => CheckForChanges();
    partial void OnCacheCleanDaysChanged(int value) => CheckForChanges();
    partial void OnEnableLogPanelChanged(bool value) => CheckForChanges();
    partial void OnEnableLogColorsChanged(bool value) => CheckForChanges();
    partial void OnLogLevelChanged(string? value) => CheckForChanges();
    partial void OnWindowWidthChanged(double value) => CheckForChanges();
    partial void OnWindowHeightChanged(double value) => CheckForChanges();
    partial void OnTopmostChanged(bool value) => CheckForChanges();
    partial void OnSingleInstanceChanged(bool value) => CheckForChanges();
    partial void OnMinimizeOnLaunchChanged(bool value) => CheckForChanges();
    partial void OnRestoreOnExitChanged(bool value) => CheckForChanges();
    partial void OnEnableTrayIconChanged(bool value) => CheckForChanges();

    private void CheckForChanges()
    {
        if (!_isInitialized) return;
        HasChanges = true;
    }

    [RelayCommand]
    private void SelectCategory(string category)
    {
        if (int.TryParse(category, out int index))
        {
            SelectedCategory = index;
        }
    }

    [RelayCommand]
    private void ApplyChanges()
    {
        try
        {
            _configManager.Update(c =>
            {
                c.Theme = SelectedTheme;
                c.FollowSystemTheme = FollowSystemTheme;
                c.ThemeColor = ThemeColor;
                c.UiLauncherOpacity = UiLauncherOpacity;
                c.ShowLauncherLogo = ShowLauncherLogo;
                c.LockWindowSize = LockWindowSize;
                c.ShowLaunchingHint = ShowLaunchingHint;
                c.UiBlur = UiBlur;
                c.UiBlurValue = UiBlurValue;
                c.UiBlurType = UiBlurType;
                c.UiBlurSamplingRate = UiBlurSamplingRate;
                c.FontFamily = FontFamily;
                c.FontSize = FontSize;
                c.MotdFontFamily = MotdFontFamily;
                c.BackgroundImage = BackgroundImage;
                c.BackgroundOpacity = BackgroundOpacity;
                c.BackgroundBlur = BackgroundBlur;
                c.BackgroundColorful = BackgroundColorful;
                c.LogoType = LogoType;
                c.LogoText = LogoText;
                c.LogoImage = LogoImage;
                c.LogoLeftAlign = LogoLeftAlign;
                c.HomepageType = HomepageType;
                c.HomepageCustomUrl = HomepageCustomUrl;
                c.HomepagePreset = HomepagePreset;
                c.MusicVolume = MusicVolume;
                c.MusicRandom = MusicRandom;
                c.MusicAuto = MusicAuto;
                c.MusicStartInGame = MusicStartInGame;
                c.MusicStopInGame = MusicStopInGame;
                c.MusicSMTC = MusicSMTC;
                c.MusicPath = MusicPath;
                c.GameRootPath = GameRootPath;
                c.LauncherDataPath = LauncherDataPath;
                c.JreStoragePath = JreStoragePath;
                c.BackupPath = BackupPath;
                c.InstancePath = InstancePath;
                c.LogPath = LogPath;
                c.DownloadPath = DownloadPath;
                c.ModPath = ModPath;
                c.ResourcePackPath = ResourcePackPath;
                c.ShaderPackPath = ShaderPackPath;
                c.SavesPath = SavesPath;
                c.ScreenshotPath = ScreenshotPath;
                c.DefaultJavaPath = DefaultJavaPath;
                c.DefaultMinMemory = DefaultMinMemory;
                c.DefaultMaxMemory = DefaultMaxMemory;
                c.GcType = GcType;
                c.CustomVmArgs = CustomVmArgs;
                c.CustomGameArgs = CustomGameArgs;
                c.DefaultDownloadMirror = DefaultDownloadMirror;
                c.MaxDownloadThreads = MaxDownloadThreads;
                c.EnableBreakpointResume = EnableBreakpointResume;
                c.DownloadSpeedLimit = DownloadSpeedLimit;
                c.AutoCleanCache = AutoCleanCache;
                c.CacheCleanDays = CacheCleanDays;
                c.EnableLogPanel = EnableLogPanel;
                c.EnableLogColors = EnableLogColors;
                c.LogLevel = LogLevel;
                c.WindowWidth = WindowWidth;
                c.WindowHeight = WindowHeight;
                c.Topmost = Topmost;
                c.SingleInstance = SingleInstance;
                c.MinimizeOnLaunch = MinimizeOnLaunch;
                c.RestoreOnExit = RestoreOnExit;
                c.EnableTrayIcon = EnableTrayIcon;
            });

            if (!FollowSystemTheme)
            {
                _themeManager.ApplyTheme(SelectedTheme);
            }

            ApplyFontSettings();
            ApplyWindowSettings();
            EnsurePaths();

            HasChanges = false;
            _dialogService.ShowInfo("设置已应用", "成功");
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"应用设置失败：{ex.Message}", "错误");
        }
    }

    [RelayCommand]
    private void ConfirmChanges()
    {
        ApplyChanges();
    }

    [RelayCommand]
    private void CancelChanges()
    {
        _isInitialized = false;
        try
        {
            LoadFromConfig();
            HasChanges = false;
        }
        finally
        {
            _isInitialized = true;
        }
    }

    [RelayCommand]
    private void ResetToDefault()
    {
        if (_dialogService.ShowConfirm("确定要重置所有设置吗？", "重置确认"))
        {
            _configManager.Reset();
            LoadFromConfig();
            HasChanges = false;
        }
    }

    [RelayCommand]
    private void ChooseBackground()
    {
        var file = _dialogService.OpenFileDialog("图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*", "选择背景图片");
        if (!string.IsNullOrEmpty(file)) BackgroundImage = file;
    }

    [RelayCommand]
    private void ClearBackground()
    {
        BackgroundImage = null;
    }

    [RelayCommand]
    private void ChooseJavaPath()
    {
        var file = _dialogService.OpenFileDialog("Java可执行文件|java.exe|所有文件|*.*", "选择Java路径");
        if (!string.IsNullOrEmpty(file)) DefaultJavaPath = file;
    }

    [RelayCommand]
    private void ChooseFolder(string pathType)
    {
        var folder = _dialogService.OpenFolderDialog("选择文件夹");
        if (!string.IsNullOrEmpty(folder))
        {
            switch (pathType)
            {
                case "GameRoot": GameRootPath = folder; break;
                case "LauncherData": LauncherDataPath = folder; break;
                case "JreStorage": JreStoragePath = folder; break;
                case "Backup": BackupPath = folder; break;
                case "Instance": InstancePath = folder; break;
                case "Log": LogPath = folder; break;
                case "Download": DownloadPath = folder; break;
                case "Mod": ModPath = folder; break;
                case "ResourcePack": ResourcePackPath = folder; break;
                case "ShaderPack": ShaderPackPath = folder; break;
                case "Saves": SavesPath = folder; break;
                case "Screenshot": ScreenshotPath = folder; break;
                case "Music": MusicPath = folder; break;
            }
        }
    }

    [RelayCommand]
    private void OpenFolder(string pathType)
    {
        string? path = pathType switch
        {
            "GameRoot" => GameRootPath,
            "LauncherData" => LauncherDataPath,
            "JreStorage" => JreStoragePath,
            "Backup" => BackupPath,
            "Instance" => InstancePath,
            "Log" => LogPath,
            "Download" => DownloadPath,
            "Mod" => ModPath,
            "ResourcePack" => ResourcePackPath,
            "ShaderPack" => ShaderPackPath,
            "Saves" => SavesPath,
            "Screenshot" => ScreenshotPath,
            "Music" => MusicPath,
            _ => null
        };

        if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
        {
            System.Diagnostics.Process.Start("explorer.exe", path);
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        if (HasChanges)
        {
            if (_dialogService.ShowConfirm("有未保存的更改，是否放弃？", "确认"))
            {
                _navigationService.GoBack();
            }
        }
        else
        {
            _navigationService.GoBack();
        }
    }

    private void ApplyFontSettings()
    {
        try
        {
            Application.Current.Resources["GlobalFontFamily"] = new System.Windows.Media.FontFamily(FontFamily);
            Application.Current.Resources["GlobalFontSize"] = FontSize;
        }
        catch { }
    }

    private void ApplyWindowSettings()
    {
        try
        {
            var mainWindow = Application.Current.MainWindow;
            if (mainWindow != null)
            {
                mainWindow.Width = WindowWidth;
                mainWindow.Height = WindowHeight;
                mainWindow.Topmost = Topmost;
            }
        }
        catch { }
    }

    private void EnsurePaths()
    {
        try
        {
            var paths = new[] { GameRootPath, LauncherDataPath, JreStoragePath, BackupPath, InstancePath, LogPath, DownloadPath, ModPath, ResourcePackPath, ShaderPackPath, SavesPath, ScreenshotPath };
            foreach (var path in paths)
            {
                if (!string.IsNullOrEmpty(path) && !Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
            }
        }
        catch { }
    }
}
