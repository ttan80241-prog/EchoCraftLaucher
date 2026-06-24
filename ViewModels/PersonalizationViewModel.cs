using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Configs;
using EchoCL.Services;
using EchoCL.UI.Themes;

namespace EchoCL.ViewModels;

public partial class PersonalizationViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly ConfigManager _configManager;
    private readonly ThemeManager _themeManager;
    private bool _isInitialized;

    // 原始值备份，用于检测更改
    private string _originalTheme = "Light";
    private bool _originalFollowSystemTheme;
    private string? _originalBackgroundImage;
    private double _originalBackgroundOpacity = 1.0;
    private string _originalFontFamily = "Segoe UI";
    private double _originalFontSize = 14;
    private double _originalWindowWidth = 1200;
    private double _originalWindowHeight = 720;
    private bool _originalTopmost;
    private bool _originalSingleInstance = true;
    private bool _originalMinimizeOnLaunch;
    private bool _originalRestoreOnExit = true;
    private bool _originalEnableTrayIcon = true;

    [ObservableProperty]
    private string _selectedTheme = "Light";

    [ObservableProperty]
    private bool _followSystemTheme;

    [ObservableProperty]
    private string? _backgroundImage;

    [ObservableProperty]
    private double _backgroundOpacity = 1.0;

    [ObservableProperty]
    private string _fontFamily = "Segoe UI";

    [ObservableProperty]
    private double _fontSize = 14;

    [ObservableProperty]
    private double _windowWidth = 1200;

    [ObservableProperty]
    private double _windowHeight = 720;

    [ObservableProperty]
    private bool _topmost;

    [ObservableProperty]
    private bool _singleInstance = true;

    [ObservableProperty]
    private bool _minimizeOnLaunch;

    [ObservableProperty]
    private bool _restoreOnExit = true;

    [ObservableProperty]
    private bool _enableTrayIcon = true;

    [ObservableProperty]
    private bool _hasChanges;

    public string[] AvailableThemes { get; } = { "Light", "Dark", "Blue", "Purple", "Green", "Red", "Orange", "Pink", "Teal" };
    public double[] AvailableFontSizes { get; } = { 12, 13, 14, 15, 16, 18, 20 };
    public string[] AvailableFontFamilies { get; } = { "Segoe UI", "Microsoft YaHei", "SimSun", "KaiTi", "FangSong", "Arial", "Tahoma", "Verdana" };

    public PersonalizationViewModel(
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
            BackupOriginalValues();
            _isInitialized = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"PersonalizationViewModel init error: {ex.Message}");
        }
    }

    private void BackupOriginalValues()
    {
        _originalTheme = SelectedTheme;
        _originalFollowSystemTheme = FollowSystemTheme;
        _originalBackgroundImage = BackgroundImage;
        _originalBackgroundOpacity = BackgroundOpacity;
        _originalFontFamily = FontFamily;
        _originalFontSize = FontSize;
        _originalWindowWidth = WindowWidth;
        _originalWindowHeight = WindowHeight;
        _originalTopmost = Topmost;
        _originalSingleInstance = SingleInstance;
        _originalMinimizeOnLaunch = MinimizeOnLaunch;
        _originalRestoreOnExit = RestoreOnExit;
        _originalEnableTrayIcon = EnableTrayIcon;
    }

    private void LoadFromConfig()
    {
        try
        {
            var config = _configManager.Current;
            if (config != null)
            {
                _selectedTheme = string.IsNullOrEmpty(config.Theme) ? "Light" : config.Theme;
                _followSystemTheme = config.FollowSystemTheme;
                _backgroundImage = config.BackgroundImage;
                _backgroundOpacity = config.BackgroundOpacity;
                _fontFamily = string.IsNullOrEmpty(config.FontFamily) ? "Segoe UI" : config.FontFamily;
                _fontSize = config.FontSize > 0 ? config.FontSize : 14;
                _windowWidth = config.WindowWidth > 0 ? config.WindowWidth : 1200;
                _windowHeight = config.WindowHeight > 0 ? config.WindowHeight : 720;
                _topmost = config.Topmost;
                _singleInstance = config.SingleInstance;
                _minimizeOnLaunch = config.MinimizeOnLaunch;
                _restoreOnExit = config.RestoreOnExit;
                _enableTrayIcon = config.EnableTrayIcon;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"LoadFromConfig error: {ex.Message}");
        }
    }

    private void CheckForChanges()
    {
        if (!_isInitialized) return;

        HasChanges = 
            SelectedTheme != _originalTheme ||
            FollowSystemTheme != _originalFollowSystemTheme ||
            BackgroundImage != _originalBackgroundImage ||
            Math.Abs(BackgroundOpacity - _originalBackgroundOpacity) > 0.01 ||
            FontFamily != _originalFontFamily ||
            Math.Abs(FontSize - _originalFontSize) > 0.01 ||
            Math.Abs(WindowWidth - _originalWindowWidth) > 1 ||
            Math.Abs(WindowHeight - _originalWindowHeight) > 1 ||
            Topmost != _originalTopmost ||
            SingleInstance != _originalSingleInstance ||
            MinimizeOnLaunch != _originalMinimizeOnLaunch ||
            RestoreOnExit != _originalRestoreOnExit ||
            EnableTrayIcon != _originalEnableTrayIcon;
    }

    partial void OnSelectedThemeChanged(string value)
    {
        CheckForChanges();
    }

    partial void OnFollowSystemThemeChanged(bool value)
    {
        CheckForChanges();
    }

    partial void OnBackgroundImageChanged(string? value)
    {
        CheckForChanges();
    }

    partial void OnBackgroundOpacityChanged(double value)
    {
        CheckForChanges();
    }

    partial void OnFontFamilyChanged(string value)
    {
        CheckForChanges();
    }

    partial void OnFontSizeChanged(double value)
    {
        CheckForChanges();
    }

    partial void OnWindowWidthChanged(double value)
    {
        CheckForChanges();
    }

    partial void OnWindowHeightChanged(double value)
    {
        CheckForChanges();
    }

    partial void OnTopmostChanged(bool value)
    {
        CheckForChanges();
    }

    partial void OnSingleInstanceChanged(bool value)
    {
        CheckForChanges();
    }

    partial void OnMinimizeOnLaunchChanged(bool value)
    {
        CheckForChanges();
    }

    partial void OnRestoreOnExitChanged(bool value)
    {
        CheckForChanges();
    }

    partial void OnEnableTrayIconChanged(bool value)
    {
        CheckForChanges();
    }

    [RelayCommand]
    private void SelectTheme(string theme)
    {
        SelectedTheme = theme;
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
                c.BackgroundImage = BackgroundImage;
                c.BackgroundOpacity = BackgroundOpacity;
                c.FontFamily = FontFamily;
                c.FontSize = FontSize;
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

            BackupOriginalValues();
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
        try
        {
            _configManager.Update(c =>
            {
                c.Theme = SelectedTheme;
                c.FollowSystemTheme = FollowSystemTheme;
                c.BackgroundImage = BackgroundImage;
                c.BackgroundOpacity = BackgroundOpacity;
                c.FontFamily = FontFamily;
                c.FontSize = FontSize;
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

            BackupOriginalValues();
            HasChanges = false;

            _dialogService.ShowInfo("设置已保存并应用", "成功");
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"保存设置失败：{ex.Message}", "错误");
        }
    }

    [RelayCommand]
    private void CancelChanges()
    {
        _isInitialized = false;
        try
        {
            SelectedTheme = _originalTheme;
            FollowSystemTheme = _originalFollowSystemTheme;
            BackgroundImage = _originalBackgroundImage;
            BackgroundOpacity = _originalBackgroundOpacity;
            FontFamily = _originalFontFamily;
            FontSize = _originalFontSize;
            WindowWidth = _originalWindowWidth;
            WindowHeight = _originalWindowHeight;
            Topmost = _originalTopmost;
            SingleInstance = _originalSingleInstance;
            MinimizeOnLaunch = _originalMinimizeOnLaunch;
            RestoreOnExit = _originalRestoreOnExit;
            EnableTrayIcon = _originalEnableTrayIcon;
        }
        finally
        {
            _isInitialized = true;
            HasChanges = false;
        }
    }

    [RelayCommand]
    private void ChooseBackground()
    {
        try
        {
            var file = _dialogService.OpenFileDialog(
                "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*",
                "选择背景图片");
            if (!string.IsNullOrEmpty(file))
            {
                BackgroundImage = file;
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"选择背景失败：{ex.Message}", "错误");
        }
    }

    [RelayCommand]
    private void ClearBackground()
    {
        BackgroundImage = null;
    }

    private void ApplyFontSettings()
    {
        try
        {
            Application.Current.Resources["GlobalFontFamily"] = new System.Windows.Media.FontFamily(FontFamily);
            Application.Current.Resources["GlobalFontSize"] = FontSize;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ApplyFontSettings error: {ex.Message}");
        }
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
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ApplyWindowSettings error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void ResetToDefault()
    {
        if (_dialogService.ShowConfirm("确定要重置所有个性化设置吗？", "重置确认"))
        {
            _isInitialized = false;
            try
            {
                SelectedTheme = "Light";
                FollowSystemTheme = true;
                BackgroundImage = null;
                BackgroundOpacity = 1.0;
                FontFamily = "Segoe UI";
                FontSize = 14;
                WindowWidth = 1200;
                WindowHeight = 720;
                Topmost = false;
                SingleInstance = true;
                MinimizeOnLaunch = false;
                RestoreOnExit = true;
                EnableTrayIcon = true;
            }
            finally
            {
                _isInitialized = true;
                CheckForChanges();
            }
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
}
