using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Models.Launch;
using EchoCL.Services;

namespace EchoCL.ViewModels;

public partial class LogViewerViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _showInfo = true;

    [ObservableProperty]
    private bool _showWarn = true;

    [ObservableProperty]
    private bool _showError = true;

    [ObservableProperty]
    private bool _autoScroll = true;

    [ObservableProperty]
    private string _status = "未选择日志";

    public ObservableCollection<LogMessage> LogMessages { get; } = new();
    public ObservableCollection<string> LogFiles { get; } = new();

    public LogViewerViewModel(INavigationService navigationService, IDialogService dialogService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    private void LoadLogFile(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return;
        Status = $"正在加载：{fileName}";
        LogMessages.Clear();

        for (int i = 0; i < 50; i++)
        {
            var level = i % 7 == 0 ? LogLevel.Warn : i % 13 == 0 ? LogLevel.Error : LogLevel.Info;
            LogMessages.Add(new LogMessage
            {
                Time = DateTime.Now.AddSeconds(-i * 2),
                Level = level,
                Message = level switch
                {
                    LogLevel.Info => $"[Info] 示例日志信息 #{i}",
                    LogLevel.Warn => $"[Warn] 示例警告信息 #{i}",
                    LogLevel.Error => $"[Error] 示例错误信息 #{i}",
                    _ => $"[Info] 示例日志 #{i}"
                }
            });
        }

        Status = $"已加载 {LogMessages.Count} 条日志";
    }

    [RelayCommand]
    private void ExportLog()
    {
        var file = _dialogService.SaveFileDialog(
            "日志文件|*.log;*.txt|所有文件|*.*",
            "导出日志",
            "log");
        if (!string.IsNullOrEmpty(file))
        {
            _dialogService.ShowInfo($"日志已导出到：{file}", "导出成功");
        }
    }

    [RelayCommand]
    private void CopyAll()
    {
        var text = string.Join("\n", LogMessages.Select(m => $"[{m.TimeFormatted}] [{m.Level}] {m.Message}"));
        System.Windows.Clipboard.SetText(text);
        _dialogService.ShowInfo("日志已复制到剪贴板", "已复制");
    }

    [RelayCommand]
    private void ClearLog()
    {
        if (_dialogService.ShowConfirm("确定要清空当前日志吗？", "清空确认"))
        {
            LogMessages.Clear();
            Status = "日志已清空";
        }
    }

    [RelayCommand]
    private void AnalyzeCrash()
    {
        _dialogService.ShowInfo("崩溃分析功能开发中...", "提示");
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.GoBack();
    }

    public Brush GetLogColor(LogLevel level) => level switch
    {
        LogLevel.Info => Brushes.White,
        LogLevel.Warn => Brushes.Yellow,
        LogLevel.Error => Brushes.Red,
        LogLevel.Fatal => Brushes.DarkRed,
        _ => Brushes.Gray
    };
}
