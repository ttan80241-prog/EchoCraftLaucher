using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Models.Download;
using EchoCL.Services;

namespace EchoCL.ViewModels;

public partial class DownloadManagerViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    private double _totalSpeed;

    [ObservableProperty]
    private long _totalDownloaded;

    [ObservableProperty]
    private int _activeCount;

    [ObservableProperty]
    private int _completedCount;

    [ObservableProperty]
    private int _failedCount;

    public string[] TabNames { get; } = { "下载中", "已完成", "失败" };

    public ObservableCollection<DownloadTask> ActiveDownloads { get; } = new();
    public ObservableCollection<DownloadTask> CompletedDownloads { get; } = new();
    public ObservableCollection<DownloadTask> FailedDownloads { get; } = new();

    public DownloadManagerViewModel(INavigationService navigationService, IDialogService dialogService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    private void PauseAll()
    {
        foreach (var task in ActiveDownloads)
            task.Status = DownloadStatus.Paused;
    }

    [RelayCommand]
    private void ResumeAll()
    {
        foreach (var task in ActiveDownloads.Where(t => t.Status == DownloadStatus.Paused))
            task.Status = DownloadStatus.Downloading;
    }

    [RelayCommand]
    private void PauseTask(DownloadTask? task)
    {
        if (task != null)
            task.Status = DownloadStatus.Paused;
    }

    [RelayCommand]
    private void ResumeTask(DownloadTask? task)
    {
        if (task != null)
            task.Status = DownloadStatus.Downloading;
    }

    [RelayCommand]
    private void CancelTask(DownloadTask? task)
    {
        if (task != null && _dialogService.ShowConfirm(
                $"确定要取消下载 \"{task.Name}\" 吗？",
                "取消确认"))
        {
            task.Status = DownloadStatus.Cancelled;
            ActiveDownloads.Remove(task);
        }
    }

    [RelayCommand]
    private void RetryTask(DownloadTask? task)
    {
        if (task != null)
        {
            task.Status = DownloadStatus.Downloading;
            task.ErrorMessage = null;
            FailedDownloads.Remove(task);
            ActiveDownloads.Add(task);
        }
    }

    [RelayCommand]
    private void ClearCompleted()
    {
        CompletedDownloads.Clear();
    }

    [RelayCommand]
    private void ClearFailed()
    {
        FailedDownloads.Clear();
    }

    [RelayCommand]
    private void OpenDownloadFolder(DownloadTask? task)
    {
        if (task != null)
        {
            var dir = Path.GetDirectoryName(task.SavePath);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                System.Diagnostics.Process.Start("explorer.exe", dir);
            }
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.GoBack();
    }
}
