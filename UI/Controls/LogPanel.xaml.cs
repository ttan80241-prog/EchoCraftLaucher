using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace EchoCL.UI.Controls
{
    /// <summary>
    /// 日志条目数据模型
    /// 表示单条日志记录
    /// </summary>
    public class LogEntry : INotifyPropertyChanged
    {
        /// <summary>
        /// 日志级别枚举
        /// </summary>
        public enum LogLevel
        {
            /// <summary>
            /// 信息级别
            /// </summary>
            INFO,

            /// <summary>
            /// 警告级别
            /// </summary>
            WARN,

            /// <summary>
            /// 错误级别
            /// </summary>
            ERROR
        }

        private string _message = string.Empty;
        private LogLevel _level;
        private DateTime _timestamp;

        /// <summary>
        /// 日志消息内容
        /// </summary>
        public string Message
        {
            get => _message;
            set { _message = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 日志级别
        /// </summary>
        public LogLevel Level
        {
            get => _level;
            set { _level = value; OnPropertyChanged(); OnPropertyChanged(nameof(LevelColor)); OnPropertyChanged(nameof(LevelText)); }
        }

        /// <summary>
        /// 日志时间戳
        /// </summary>
        public DateTime Timestamp
        {
            get => _timestamp;
            set { _timestamp = value; OnPropertyChanged(); OnPropertyChanged(nameof(TimestampText)); }
        }

        /// <summary>
        /// 格式化的时间戳文本
        /// </summary>
        public string TimestampText => Timestamp.ToString("HH:mm:ss");

        /// <summary>
        /// 日志级别显示文本
        /// </summary>
        public string LevelText => Level switch
        {
            LogLevel.INFO => "INFO",
            LogLevel.WARN => "WARN",
            LogLevel.ERROR => "ERROR",
            _ => "INFO"
        };

        /// <summary>
        /// 日志级别对应的颜色
        /// </summary>
        public Brush LevelColor => Level switch
        {
            LogLevel.INFO => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0078D4")),    // 蓝色
            LogLevel.WARN => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFA500")),    // 橙色
            LogLevel.ERROR => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E81123")),   // 红色
            _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0078D4"))
        };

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
    }

    /// <summary>
    /// 日志过滤选项
    /// </summary>
    [Flags]
    public enum LogFilterOptions
    {
        /// <summary>
        /// 无过滤
        /// </summary>
        None = 0,

        /// <summary>
        /// 显示信息级别日志
        /// </summary>
        ShowInfo = 1,

        /// <summary>
        /// 显示警告级别日志
        /// </summary>
        ShowWarn = 2,

        /// <summary>
        /// 显示错误级别日志
        /// </summary>
        ShowError = 4,

        /// <summary>
        /// 显示所有级别日志
        /// </summary>
        ShowAll = ShowInfo | ShowWarn | ShowError
    }

    /// <summary>
    /// 实时日志面板控件
    /// 支持日志显示、过滤、搜索、自动滚动等功能
    /// </summary>
    public partial class LogPanel : UserControl, INotifyPropertyChanged
    {
        #region 私有字段

        /// <summary>
        /// 所有日志条目集合
        /// </summary>
        private readonly ObservableCollection<LogEntry> _allLogs = new();

        /// <summary>
        /// 过滤后的日志条目集合（显示用）
        /// </summary>
        private readonly ObservableCollection<LogEntry> _filteredLogs = new();

        /// <summary>
        /// 当前过滤选项
        /// </summary>
        private LogFilterOptions _currentFilter = LogFilterOptions.ShowAll;

        /// <summary>
        /// 当前搜索文本
        /// </summary>
        private string _searchText = string.Empty;

        /// <summary>
        /// 是否启用自动滚动
        /// </summary>
        private bool _autoScroll = true;

        /// <summary>
        /// 最大日志条目数量
        /// </summary>
        private int _maxLogCount = 1000;

        #endregion

        #region 依赖属性

        /// <summary>
        /// 最大日志条目数量依赖属性
        /// </summary>
        public static readonly DependencyProperty MaxLogCountProperty =
            DependencyProperty.Register(nameof(MaxLogCount), typeof(int), typeof(LogPanel),
                new PropertyMetadata(1000, OnMaxLogCountChanged));

        /// <summary>
        /// 最大日志条目数量
        /// 超过此数量将自动删除最旧的日志
        /// </summary>
        public int MaxLogCount
        {
            get => (int)GetValue(MaxLogCountProperty);
            set => SetValue(MaxLogCountProperty, value);
        }

        #endregion

        #region 公共属性

        /// <summary>
        /// 过滤后的日志集合（用于绑定显示）
        /// </summary>
        public ObservableCollection<LogEntry> FilteredLogs => _filteredLogs;

        /// <summary>
        /// 当前过滤选项
        /// </summary>
        public LogFilterOptions CurrentFilter
        {
            get => _currentFilter;
            set
            {
                if (_currentFilter != value)
                {
                    _currentFilter = value;
                    OnPropertyChanged();
                    ApplyFilter();
                }
            }
        }

        /// <summary>
        /// 搜索文本
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText != value)
                {
                    _searchText = value;
                    OnPropertyChanged();
                    ApplyFilter();
                }
            }
        }

        /// <summary>
        /// 是否启用自动滚动到最新日志
        /// </summary>
        public bool AutoScroll
        {
            get => _autoScroll;
            set
            {
                if (_autoScroll != value)
                {
                    _autoScroll = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 是否显示信息级别日志
        /// </summary>
        public bool ShowInfo
        {
            get => CurrentFilter.HasFlag(LogFilterOptions.ShowInfo);
            set => SetFilterFlag(LogFilterOptions.ShowInfo, value);
        }

        /// <summary>
        /// 是否显示警告级别日志
        /// </summary>
        public bool ShowWarn
        {
            get => CurrentFilter.HasFlag(LogFilterOptions.ShowWarn);
            set => SetFilterFlag(LogFilterOptions.ShowWarn, value);
        }

        /// <summary>
        /// 是否显示错误级别日志
        /// </summary>
        public bool ShowError
        {
            get => CurrentFilter.HasFlag(LogFilterOptions.ShowError);
            set => SetFilterFlag(LogFilterOptions.ShowError, value);
        }

        /// <summary>
        /// 日志总数
        /// </summary>
        public int TotalLogCount => _allLogs.Count;

        #endregion

        #region 构造函数

        /// <summary>
        /// 初始化日志面板控件
        /// </summary>
        public LogPanel()
        {
            InitializeComponent();
            DataContext = this;
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 添加日志条目
        /// </summary>
        /// <param name="message">日志消息</param>
        /// <param name="level">日志级别</param>
        public void AddLog(string message, LogEntry.LogLevel level = LogEntry.LogLevel.INFO)
        {
            // 在UI线程上执行
            Dispatcher.Invoke(() =>
            {
                var entry = new LogEntry
                {
                    Message = message,
                    Level = level,
                    Timestamp = DateTime.Now
                };

                _allLogs.Add(entry);

                // 检查是否超过最大数量
                while (_allLogs.Count > _maxLogCount)
                {
                    _allLogs.RemoveAt(0);
                }

                // 应用过滤
                if (ShouldShowLog(entry))
                {
                    _filteredLogs.Add(entry);

                    // 自动滚动
                    if (_autoScroll)
                    {
                        ScrollToEnd();
                    }
                }

                OnPropertyChanged(nameof(TotalLogCount));
            });
        }

        /// <summary>
        /// 添加信息级别日志
        /// </summary>
        /// <param name="message">日志消息</param>
        public void LogInfo(string message) => AddLog(message, LogEntry.LogLevel.INFO);

        /// <summary>
        /// 添加警告级别日志
        /// </summary>
        /// <param name="message">日志消息</param>
        public void LogWarn(string message) => AddLog(message, LogEntry.LogLevel.WARN);

        /// <summary>
        /// 添加错误级别日志
        /// </summary>
        /// <param name="message">日志消息</param>
        public void LogError(string message) => AddLog(message, LogEntry.LogLevel.ERROR);

        /// <summary>
        /// 清空所有日志
        /// </summary>
        public void ClearLogs()
        {
            _allLogs.Clear();
            _filteredLogs.Clear();
            OnPropertyChanged(nameof(TotalLogCount));
        }

        /// <summary>
        /// 复制所有日志到剪贴板
        /// </summary>
        /// <returns>是否复制成功</returns>
        public bool CopyAllLogs()
        {
            try
            {
                var text = string.Join(Environment.NewLine,
                    _allLogs.Select(l => $"[{l.TimestampText}] [{l.LevelText}] {l.Message}"));
                Clipboard.SetText(text);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 复制选中的日志到剪贴板
        /// </summary>
        /// <returns>是否复制成功</returns>
        public bool CopySelectedLogs()
        {
            try
            {
                // 获取选中的日志项
                if (LogListBox.SelectedItems.Count == 0)
                    return false;

                var selectedLogs = LogListBox.SelectedItems.Cast<LogEntry>();
                var text = string.Join(Environment.NewLine,
                    selectedLogs.Select(l => $"[{l.TimestampText}] [{l.LevelText}] {l.Message}"));
                Clipboard.SetText(text);
                return true;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 应用过滤条件
        /// </summary>
        private void ApplyFilter()
        {
            _filteredLogs.Clear();

            foreach (var log in _allLogs)
            {
                if (ShouldShowLog(log))
                {
                    _filteredLogs.Add(log);
                }
            }
        }

        /// <summary>
        /// 判断日志是否应该显示
        /// </summary>
        /// <param name="entry">日志条目</param>
        /// <returns>是否应该显示</returns>
        private bool ShouldShowLog(LogEntry entry)
        {
            // 检查级别过滤
            bool levelMatch = entry.Level switch
            {
                LogEntry.LogLevel.INFO => CurrentFilter.HasFlag(LogFilterOptions.ShowInfo),
                LogEntry.LogLevel.WARN => CurrentFilter.HasFlag(LogFilterOptions.ShowWarn),
                LogEntry.LogLevel.ERROR => CurrentFilter.HasFlag(LogFilterOptions.ShowError),
                _ => true
            };

            if (!levelMatch) return false;

            // 检查搜索文本
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                return entry.Message.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                       entry.LevelText.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
            }

            return true;
        }

        /// <summary>
        /// 设置过滤标志
        /// </summary>
        private void SetFilterFlag(LogFilterOptions flag, bool value)
        {
            if (value)
                CurrentFilter |= flag;
            else
                CurrentFilter &= ~flag;
        }

        /// <summary>
        /// 滚动到最新日志
        /// </summary>
        private void ScrollToEnd()
        {
            if (LogListBox.Items.Count > 0)
            {
                LogListBox.ScrollIntoView(LogListBox.Items[LogListBox.Items.Count - 1]);
            }
        }

        /// <summary>
        /// 最大日志数量变更处理
        /// </summary>
        private static void OnMaxLogCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is LogPanel panel)
            {
                panel._maxLogCount = (int)e.NewValue;
            }
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 清空日志按钮点击事件
        /// </summary>
        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            ClearLogs();
        }

        /// <summary>
        /// 复制日志按钮点击事件
        /// </summary>
        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            CopyAllLogs();
        }

        /// <summary>
        /// 自动滚动复选框变更事件
        /// </summary>
        private void AutoScrollCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox)
            {
                AutoScroll = checkBox.IsChecked == true;
            }
        }

        /// <summary>
        /// 日志级别过滤复选框变更事件
        /// </summary>
        private void FilterCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            // 重新计算过滤选项
            var newFilter = LogFilterOptions.None;
            if (ShowInfoCheckBox.IsChecked == true) newFilter |= LogFilterOptions.ShowInfo;
            if (ShowWarnCheckBox.IsChecked == true) newFilter |= LogFilterOptions.ShowWarn;
            if (ShowErrorCheckBox.IsChecked == true) newFilter |= LogFilterOptions.ShowError;

            // 如果没有任何选项被选中，默认显示全部
            if (newFilter == LogFilterOptions.None)
                newFilter = LogFilterOptions.ShowAll;

            CurrentFilter = newFilter;
        }

        /// <summary>
        /// 搜索文本变更事件
        /// </summary>
        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox textBox)
            {
                SearchText = textBox.Text;
            }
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