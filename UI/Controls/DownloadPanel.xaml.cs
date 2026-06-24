using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace EchoCL.UI.Controls
{
    /// <summary>
    /// 下载任务状态枚举
    /// </summary>
    public enum DownloadStatus
    {
        /// <summary>
        /// 等待中
        /// </summary>
        Waiting,

        /// <summary>
        /// 下载中
        /// </summary>
        Downloading,

        /// <summary>
        /// 已暂停
        /// </summary>
        Paused,

        /// <summary>
        /// 已完成
        /// </summary>
        Completed,

        /// <summary>
        /// 已取消
        /// </summary>
        Cancelled,

        /// <summary>
        /// 失败
        /// </summary>
        Failed
    }

    /// <summary>
    /// 下载任务数据模型
    /// 表示单个下载任务的所有信息
    /// </summary>
    public class DownloadTask : INotifyPropertyChanged
    {
        #region 私有字段

        private string _fileName = string.Empty;
        private string _url = string.Empty;
        private long _totalBytes;
        private long _downloadedBytes;
        private double _progress;
        private double _speed; // bytes per second
        private TimeSpan _remainingTime;
        private DownloadStatus _status = DownloadStatus.Waiting;
        private string _errorMessage = string.Empty;

        #endregion

        #region 公共属性

        /// <summary>
        /// 文件名
        /// </summary>
        public string FileName
        {
            get => _fileName;
            set { _fileName = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 下载URL
        /// </summary>
        public string Url
        {
            get => _url;
            set { _url = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 总字节数
        /// </summary>
        public long TotalBytes
        {
            get => _totalBytes;
            set
            {
                _totalBytes = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TotalSizeText));
            }
        }

        /// <summary>
        /// 已下载字节数
        /// </summary>
        public long DownloadedBytes
        {
            get => _downloadedBytes;
            set
            {
                _downloadedBytes = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DownloadedSizeText));
                UpdateProgress();
            }
        }

        /// <summary>
        /// 下载进度（0-100）
        /// </summary>
        public double Progress
        {
            get => _progress;
            set
            {
                _progress = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ProgressText));
            }
        }

        /// <summary>
        /// 下载速度（字节/秒）
        /// </summary>
        public double Speed
        {
            get => _speed;
            set
            {
                _speed = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SpeedText));
            }
        }

        /// <summary>
        /// 剩余时间
        /// </summary>
        public TimeSpan RemainingTime
        {
            get => _remainingTime;
            set
            {
                _remainingTime = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(RemainingTimeText));
            }
        }

        /// <summary>
        /// 下载状态
        /// </summary>
        public DownloadStatus Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StatusText));
                OnPropertyChanged(nameof(StatusColor));
                OnPropertyChanged(nameof(CanPause));
                OnPropertyChanged(nameof(CanResume));
                OnPropertyChanged(nameof(CanCancel));
            }
        }

        /// <summary>
        /// 错误消息
        /// </summary>
        public string ErrorMessage
        {
            get => _errorMessage;
            set { _errorMessage = value; OnPropertyChanged(); }
        }

        #endregion

        #region 格式化属性

        /// <summary>
        /// 总大小文本（格式化）
        /// </summary>
        public string TotalSizeText => FormatFileSize(TotalBytes);

        /// <summary>
        /// 已下载大小文本（格式化）
        /// </summary>
        public string DownloadedSizeText => FormatFileSize(DownloadedBytes);

        /// <summary>
        /// 进度文本
        /// </summary>
        public string ProgressText => $"{Progress:F1}%";

        /// <summary>
        /// 速度文本（格式化）
        /// </summary>
        public string SpeedText => Speed > 0 ? $"{FormatFileSize((long)Speed)}/s" : "-- MB/s";

        /// <summary>
        /// 剩余时间文本
        /// </summary>
        public string RemainingTimeText
        {
            get
            {
                if (RemainingTime == TimeSpan.Zero || Speed <= 0)
                    return "--:--:--";

                if (RemainingTime.TotalSeconds < 60)
                    return $"{(int)RemainingTime.TotalSeconds}秒";
                else if (RemainingTime.TotalMinutes < 60)
                    return $"{(int)RemainingTime.TotalMinutes}分{(int)RemainingTime.Seconds}秒";
                else
                    return $"{(int)RemainingTime.TotalHours}时{(int)RemainingTime.Minutes}分";
            }
        }

        /// <summary>
        /// 状态文本
        /// </summary>
        public string StatusText => Status switch
        {
            DownloadStatus.Waiting => "等待中",
            DownloadStatus.Downloading => "下载中",
            DownloadStatus.Paused => "已暂停",
            DownloadStatus.Completed => "已完成",
            DownloadStatus.Cancelled => "已取消",
            DownloadStatus.Failed => "失败",
            _ => "未知"
        };

        /// <summary>
        /// 状态颜色
        /// </summary>
        public Brush StatusColor => Status switch
        {
            DownloadStatus.Waiting => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#888888")),
            DownloadStatus.Downloading => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0078D4")),
            DownloadStatus.Paused => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFA500")),
            DownloadStatus.Completed => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#107C10")),
            DownloadStatus.Cancelled => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#888888")),
            DownloadStatus.Failed => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E81123")),
            _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#888888"))
        };

        /// <summary>
        /// 是否可以暂停
        /// </summary>
        public bool CanPause => Status == DownloadStatus.Downloading;

        /// <summary>
        /// 是否可以继续
        /// </summary>
        public bool CanResume => Status == DownloadStatus.Paused;

        /// <summary>
        /// 是否可以取消
        /// </summary>
        public bool CanCancel => Status == DownloadStatus.Downloading ||
                                Status == DownloadStatus.Paused ||
                                Status == DownloadStatus.Waiting;

        #endregion

        #region 私有方法

        /// <summary>
        /// 更新进度
        /// </summary>
        private void UpdateProgress()
        {
            if (TotalBytes > 0)
            {
                Progress = (double)DownloadedBytes / TotalBytes * 100;
            }
        }

        /// <summary>
        /// 格式化文件大小
        /// </summary>
        /// <param name="bytes">字节数</param>
        /// <returns>格式化的大小字符串</returns>
        private static string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            int order = 0;
            double size = bytes;

            while (size >= 1024 && order < sizes.Length - 1)
            {
                order++;
                size /= 1024;
            }

            return $"{size:0.##} {sizes[order]}";
        }

        #endregion

        #region INotifyPropertyChanged 实现

        /// <summary>
        /// 属性变更事件
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// 触发属性变更通知
        /// </summary>
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }

    /// <summary>
    /// 下载管理面板控件
    /// 支持多任务并发下载、暂停/继续/取消、进度显示等功能
    /// </summary>
    public partial class DownloadPanel : UserControl, INotifyPropertyChanged
    {
        #region 私有字段

        /// <summary>
        /// 下载任务集合
        /// </summary>
        private readonly ObservableCollection<DownloadTask> _downloadTasks = new();

        /// <summary>
        /// 速度更新定时器
        /// </summary>
        private readonly DispatcherTimer _updateTimer;

        /// <summary>
        /// 总下载进度
        /// </summary>
        private double _totalProgress;

        /// <summary>
        /// 总下载速度
        /// </summary>
        private double _totalSpeed;

        #endregion

        #region 公共属性

        /// <summary>
        /// 下载任务集合
        /// </summary>
        public ObservableCollection<DownloadTask> DownloadTasks => _downloadTasks;

        /// <summary>
        /// 总下载进度（0-100）
        /// </summary>
        public double TotalProgress
        {
            get => _totalProgress;
            private set
            {
                _totalProgress = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TotalProgressText));
            }
        }

        /// <summary>
        /// 总下载进度文本
        /// </summary>
        public string TotalProgressText => $"{TotalProgress:F1}%";

        /// <summary>
        /// 总下载速度（字节/秒）
        /// </summary>
        public double TotalSpeed
        {
            get => _totalSpeed;
            private set
            {
                _totalSpeed = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TotalSpeedText));
            }
        }

        /// <summary>
        /// 总下载速度文本
        /// </summary>
        public string TotalSpeedText => TotalSpeed > 0 ? $"{FormatFileSize((long)TotalSpeed)}/s" : "-- MB/s";

        /// <summary>
        /// 正在下载的任务数量
        /// </summary>
        public int ActiveDownloadCount => _downloadTasks.Count(t => t.Status == DownloadStatus.Downloading);

        /// <summary>
        /// 最大并发下载数
        /// </summary>
        public int MaxConcurrentDownloads { get; set; } = 3;

        #endregion

        #region 构造函数

        /// <summary>
        /// 初始化下载管理面板控件
        /// </summary>
        public DownloadPanel()
        {
            InitializeComponent();
            DataContext = this;

            // 初始化更新定时器
            _updateTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _updateTimer.Tick += UpdateTimer_Tick;
            _updateTimer.Start();
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 添加下载任务
        /// </summary>
        /// <param name="fileName">文件名</param>
        /// <param name="url">下载URL</param>
        /// <param name="totalBytes">总字节数（可选）</param>
        /// <returns>创建的下载任务对象</returns>
        public DownloadTask AddDownloadTask(string fileName, string url, long totalBytes = 0)
        {
            var task = new DownloadTask
            {
                FileName = fileName,
                Url = url,
                TotalBytes = totalBytes,
                Status = DownloadStatus.Waiting
            };

            _downloadTasks.Add(task);

            // 如果有空闲的下载槽位，自动开始下载
            if (ActiveDownloadCount < MaxConcurrentDownloads)
            {
                StartDownload(task);
            }

            return task;
        }

        /// <summary>
        /// 暂停下载任务
        /// </summary>
        /// <param name="task">要暂停的任务</param>
        public void PauseDownload(DownloadTask task)
        {
            if (task.Status == DownloadStatus.Downloading)
            {
                task.Status = DownloadStatus.Paused;
                // 这里应该调用实际的下载暂停逻辑
                // 例如：取消 HttpClient 请求等

                // 尝试启动等待中的任务
                StartNextWaitingTask();
            }
        }

        /// <summary>
        /// 继续下载任务
        /// </summary>
        /// <param name="task">要继续的任务</param>
        public void ResumeDownload(DownloadTask task)
        {
            if (task.Status == DownloadStatus.Paused)
            {
                if (ActiveDownloadCount < MaxConcurrentDownloads)
                {
                    StartDownload(task);
                }
                else
                {
                    task.Status = DownloadStatus.Waiting;
                }
            }
        }

        /// <summary>
        /// 取消下载任务
        /// </summary>
        /// <param name="task">要取消的任务</param>
        public void CancelDownload(DownloadTask task)
        {
            if (task.CanCancel)
            {
                task.Status = DownloadStatus.Cancelled;
                // 这里应该调用实际的下载取消逻辑

                // 尝试启动等待中的任务
                StartNextWaitingTask();
            }
        }

        /// <summary>
        /// 移除下载任务
        /// </summary>
        /// <param name="task">要移除的任务</param>
        public void RemoveDownloadTask(DownloadTask task)
        {
            if (task.Status == DownloadStatus.Downloading)
            {
                CancelDownload(task);
            }
            _downloadTasks.Remove(task);
        }

        /// <summary>
        /// 清空已完成的任务
        /// </summary>
        public void ClearCompletedTasks()
        {
            var completedTasks = _downloadTasks.Where(t =>
                t.Status == DownloadStatus.Completed ||
                t.Status == DownloadStatus.Cancelled ||
                t.Status == DownloadStatus.Failed).ToList();

            foreach (var task in completedTasks)
            {
                _downloadTasks.Remove(task);
            }
        }

        /// <summary>
        /// 更新任务进度（供外部调用）
        /// </summary>
        /// <param name="task">任务对象</param>
        /// <param name="downloadedBytes">已下载字节数</param>
        /// <param name="totalBytes">总字节数</param>
        /// <param name="speed">下载速度</param>
        public void UpdateTaskProgress(DownloadTask task, long downloadedBytes, long totalBytes, double speed)
        {
            task.DownloadedBytes = downloadedBytes;
            task.TotalBytes = totalBytes;
            task.Speed = speed;

            // 计算剩余时间
            if (speed > 0 && totalBytes > downloadedBytes)
            {
                var remainingBytes = totalBytes - downloadedBytes;
                task.RemainingTime = TimeSpan.FromSeconds(remainingBytes / speed);
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 开始下载任务
        /// </summary>
        /// <param name="task">要开始的任务</param>
        private void StartDownload(DownloadTask task)
        {
            task.Status = DownloadStatus.Downloading;
            // 这里应该调用实际的下载逻辑
            // 例如：使用 HttpClient 开始异步下载
        }

        /// <summary>
        /// 启动下一个等待中的任务
        /// </summary>
        private void StartNextWaitingTask()
        {
            if (ActiveDownloadCount >= MaxConcurrentDownloads)
                return;

            var waitingTask = _downloadTasks.FirstOrDefault(t => t.Status == DownloadStatus.Waiting);
            if (waitingTask != null)
            {
                StartDownload(waitingTask);
            }
        }

        /// <summary>
        /// 更新定时器回调
        /// </summary>
        private void UpdateTimer_Tick(object? sender, EventArgs e)
        {
            // 更新总进度和速度
            UpdateTotalStats();
        }

        /// <summary>
        /// 更新总统计信息
        /// </summary>
        private void UpdateTotalStats()
        {
            var activeTasks = _downloadTasks.Where(t => t.Status == DownloadStatus.Downloading).ToList();

            if (activeTasks.Count == 0)
            {
                TotalSpeed = 0;
                return;
            }

            // 计算总速度
            TotalSpeed = activeTasks.Sum(t => t.Speed);

            // 计算总进度（基于所有任务的平均进度）
            var allTasks = _downloadTasks.Where(t => t.TotalBytes > 0).ToList();
            if (allTasks.Count > 0)
            {
                TotalProgress = allTasks.Average(t => t.Progress);
            }

            OnPropertyChanged(nameof(ActiveDownloadCount));
        }

        /// <summary>
        /// 格式化文件大小
        /// </summary>
        /// <param name="bytes">字节数</param>
        /// <returns>格式化的大小字符串</returns>
        private static string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            int order = 0;
            double size = bytes;

            while (size >= 1024 && order < sizes.Length - 1)
            {
                order++;
                size /= 1024;
            }

            return $"{size:0.##} {sizes[order]}";
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 暂停按钮点击事件
        /// </summary>
        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is DownloadTask task)
            {
                PauseDownload(task);
            }
        }

        /// <summary>
        /// 继续按钮点击事件
        /// </summary>
        private void ResumeButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is DownloadTask task)
            {
                ResumeDownload(task);
            }
        }

        /// <summary>
        /// 取消按钮点击事件
        /// </summary>
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is DownloadTask task)
            {
                CancelDownload(task);
            }
        }

        /// <summary>
        /// 移除按钮点击事件
        /// </summary>
        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is DownloadTask task)
            {
                RemoveDownloadTask(task);
            }
        }

        /// <summary>
        /// 清空已完成按钮点击事件
        /// </summary>
        private void ClearCompletedButton_Click(object sender, RoutedEventArgs e)
        {
            ClearCompletedTasks();
        }

        #endregion

        #region INotifyPropertyChanged 实现

        /// <summary>
        /// 属性变更事件
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// 触发属性变更通知
        /// </summary>
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }
}