using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;

namespace EchoCL.Services;

public interface ILogService
{
    void StartCapture(Process process);
    void StopCapture();
    void ClearLogs();
    void ExportLogs(string path);
    List<LogEntry> SearchLogs(string query);
    event Action<LogEntry>? LogReceived;
}

public class LogService : ILogService
{
    private Process? _process;
    private readonly ObservableCollection<LogEntry> _logs = new();

    public event Action<LogEntry>? LogReceived;

    public void StartCapture(Process process)
    {
        _process = process;
        _process.OutputDataReceived += OnOutputDataReceived;
        _process.ErrorDataReceived += OnErrorDataReceived;
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
    }

    public void StopCapture()
    {
        if (_process != null)
        {
            _process.OutputDataReceived -= OnOutputDataReceived;
            _process.ErrorDataReceived -= OnErrorDataReceived;
            _process = null;
        }
    }

    public void ClearLogs()
    {
        _logs.Clear();
    }

    public void ExportLogs(string path)
    {
        var logContent = string.Join(Environment.NewLine, _logs.Select(l => l.ToString()));
        File.WriteAllText(path, logContent);
    }

    public List<LogEntry> SearchLogs(string query)
    {
        if (string.IsNullOrEmpty(query))
            return _logs.ToList();

        return _logs.Where(l => l.Message.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
    }

    private void OnOutputDataReceived(object sender, DataReceivedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Data)) return;

        var entry = ParseLogLine(e.Data, LogType.Info);
        _logs.Add(entry);
        LogReceived?.Invoke(entry);
    }

    private void OnErrorDataReceived(object sender, DataReceivedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Data)) return;

        var entry = ParseLogLine(e.Data, LogType.Error);
        _logs.Add(entry);
        LogReceived?.Invoke(entry);
    }

    private LogEntry ParseLogLine(string line, LogType defaultType)
    {
        var type = defaultType;
        var message = line;

        if (line.Contains("[ERROR]", StringComparison.OrdinalIgnoreCase))
            type = LogType.Error;
        else if (line.Contains("[WARN]", StringComparison.OrdinalIgnoreCase))
            type = LogType.Warning;
        else if (line.Contains("[INFO]", StringComparison.OrdinalIgnoreCase))
            type = LogType.Info;
        else if (line.Contains("[DEBUG]", StringComparison.OrdinalIgnoreCase))
            type = LogType.Debug;
        else if (line.Contains("Exception", StringComparison.OrdinalIgnoreCase) ||
                 line.Contains("Error", StringComparison.OrdinalIgnoreCase))
            type = LogType.Error;

        return new LogEntry
        {
            Timestamp = DateTime.Now,
            Type = type,
            Message = message
        };
    }
}

public class LogEntry
{
    public DateTime Timestamp { get; set; }
    public LogType Type { get; set; }
    public string Message { get; set; } = string.Empty;

    public override string ToString()
    {
        return $"[{Timestamp:HH:mm:ss}] [{Type}] {Message}";
    }
}

public enum LogType
{
    Info,
    Warning,
    Error,
    Debug,
    Crash
}

public static class LogHelper
{
    public static bool IsCrashLog(string log)
    {
        return log.Contains("---- Minecraft Crash Report ----") ||
               log.Contains("java.lang.OutOfMemoryError") ||
               log.Contains("Could not find main class");
    }
}
