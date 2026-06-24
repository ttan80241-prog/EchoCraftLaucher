namespace EchoCL.Models.Download;

public enum DownloadStatus
{
    Pending,
    Downloading,
    Paused,
    Completed,
    Failed,
    Cancelled
}

public class DownloadTask
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string SavePath { get; set; } = string.Empty;
    public long TotalBytes { get; set; }
    public long DownloadedBytes { get; set; }
    public DownloadStatus Status { get; set; } = DownloadStatus.Pending;
    public double Progress => TotalBytes > 0 ? (double)DownloadedBytes / TotalBytes : 0;
    public double SpeedBytesPerSecond { get; set; }
    public string? Sha1 { get; set; }
    public string? Sha256 { get; set; }
    public bool VerifyHash { get; set; } = true;
    public bool ResumeSupported { get; set; } = true;
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; } = 3;
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Category { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }

    public string SpeedFormatted
    {
        get
        {
            if (SpeedBytesPerSecond < 1024) return $"{SpeedBytesPerSecond:0} B/s";
            if (SpeedBytesPerSecond < 1024 * 1024) return $"{SpeedBytesPerSecond / 1024:0.##} KB/s";
            return $"{SpeedBytesPerSecond / (1024 * 1024):0.##} MB/s";
        }
    }

    public string TotalFormatted => Helpers.FileHelper.FormatFileSize(TotalBytes);
    public string DownloadedFormatted => Helpers.FileHelper.FormatFileSize(DownloadedBytes);

    public string ProgressPercent => $"{Progress * 100:0.##}%";
}

public class DownloadProgress
{
    public string TaskId { get; set; } = string.Empty;
    public long TotalBytes { get; set; }
    public long DownloadedBytes { get; set; }
    public double Progress { get; set; }
    public double SpeedBytesPerSecond { get; set; }
    public DownloadStatus Status { get; set; }
}

public class DownloadGroup
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public List<DownloadTask> Tasks { get; set; } = new();
    public DownloadStatus Status { get; set; } = DownloadStatus.Pending;

    public long TotalBytes => Tasks.Sum(t => t.TotalBytes);
    public long DownloadedBytes => Tasks.Sum(t => t.DownloadedBytes);
    public double Progress => TotalBytes > 0 ? (double)DownloadedBytes / TotalBytes : 0;

    public int CompletedCount => Tasks.Count(t => t.Status == DownloadStatus.Completed);
    public int FailedCount => Tasks.Count(t => t.Status == DownloadStatus.Failed);
}
