using System.IO;
using System.IO.Compression;

namespace EchoCL.Core.Utilities;

/// <summary>
/// ZIP解压进度信息
/// </summary>
public class ZipProgress
{
    /// <summary>
    /// 当前处理的文件名
    /// </summary>
    public string? CurrentFile { get; init; }

    /// <summary>
    /// 已处理的文件数
    /// </summary>
    public int FilesProcessed { get; init; }

    /// <summary>
    /// 总文件数
    /// </summary>
    public int TotalFiles { get; init; }

    /// <summary>
    /// 进度百分比（0-100）
    /// </summary>
    public double ProgressPercentage { get; init; }
}

/// <summary>
/// ZIP压缩解压工具类
/// 提供ZIP文件的创建和解压功能
/// </summary>
public static class ZipHelper
{
    /// <summary>
    /// 解压ZIP文件到指定目录
    /// </summary>
    /// <param name="zipPath">ZIP文件路径</param>
    /// <param name="destPath">目标目录路径</param>
    /// <param name="overwrite">是否覆盖已存在的文件，默认为true</param>
    public static void ExtractToDirectory(string zipPath, string destPath, bool overwrite = true)
    {
        if (string.IsNullOrWhiteSpace(zipPath))
        {
            throw new ArgumentException("ZIP文件路径不能为空", nameof(zipPath));
        }

        if (string.IsNullOrWhiteSpace(destPath))
        {
            throw new ArgumentException("目标目录路径不能为空", nameof(destPath));
        }

        if (!File.Exists(zipPath))
        {
            throw new FileNotFoundException("ZIP文件不存在", zipPath);
        }

        // 确保目标目录存在
        FileHelper.EnsureDirectoryExists(destPath);

        // 使用ZipFile解压
        ZipFile.ExtractToDirectory(zipPath, destPath, overwrite);
    }

    /// <summary>
    /// 异步解压ZIP文件到指定目录（带进度回调）
    /// </summary>
    /// <param name="zipPath">ZIP文件路径</param>
    /// <param name="destPath">目标目录路径</param>
    /// <param name="progressCallback">进度回调函数</param>
    /// <param name="overwrite">是否覆盖已存在的文件，默认为true</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task ExtractToDirectoryAsync(
        string zipPath,
        string destPath,
        Action<ZipProgress>? progressCallback = null,
        bool overwrite = true,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(zipPath))
        {
            throw new ArgumentException("ZIP文件路径不能为空", nameof(zipPath));
        }

        if (string.IsNullOrWhiteSpace(destPath))
        {
            throw new ArgumentException("目标目录路径不能为空", nameof(destPath));
        }

        if (!File.Exists(zipPath))
        {
            throw new FileNotFoundException("ZIP文件不存在", zipPath);
        }

        // 确保目标目录存在
        FileHelper.EnsureDirectoryExists(destPath);

        await Task.Run(() =>
        {
            using var archive = ZipFile.OpenRead(zipPath);
            var totalFiles = archive.Entries.Count;
            var filesProcessed = 0;

            foreach (var entry in archive.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // 报告进度
                progressCallback?.Invoke(new ZipProgress
                {
                    CurrentFile = entry.FullName,
                    FilesProcessed = filesProcessed,
                    TotalFiles = totalFiles,
                    ProgressPercentage = (double)filesProcessed / totalFiles * 100
                });

                // 跳过目录条目
                if (string.IsNullOrEmpty(entry.Name) && entry.FullName.EndsWith('/'))
                {
                    var dirPath = Path.Combine(destPath, entry.FullName);
                    FileHelper.EnsureDirectoryExists(dirPath);
                    filesProcessed++;
                    continue;
                }

                // 解压文件
                var filePath = Path.Combine(destPath, entry.FullName);
                var directory = Path.GetDirectoryName(filePath);

                if (!string.IsNullOrEmpty(directory))
                {
                    FileHelper.EnsureDirectoryExists(directory);
                }

                // 检查是否覆盖
                if (!overwrite && File.Exists(filePath))
                {
                    filesProcessed++;
                    continue;
                }

                entry.ExtractToFile(filePath, overwrite);
                filesProcessed++;
            }

            // 最终进度报告
            progressCallback?.Invoke(new ZipProgress
            {
                CurrentFile = null,
                FilesProcessed = totalFiles,
                TotalFiles = totalFiles,
                ProgressPercentage = 100
            });
        }, cancellationToken);
    }

    /// <summary>
    /// 从目录创建ZIP文件
    /// </summary>
    /// <param name="sourcePath">源目录路径</param>
    /// <param name="zipPath">ZIP文件路径</param>
    /// <param name="compressionLevel">压缩级别，默认为Optimal</param>
    /// <param name="includeBaseDirectory">是否包含基础目录，默认为false</param>
    public static void CreateFromDirectory(
        string sourcePath,
        string zipPath,
        CompressionLevel compressionLevel = CompressionLevel.Optimal,
        bool includeBaseDirectory = false)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new ArgumentException("源目录路径不能为空", nameof(sourcePath));
        }

        if (string.IsNullOrWhiteSpace(zipPath))
        {
            throw new ArgumentException("ZIP文件路径不能为空", nameof(zipPath));
        }

        if (!Directory.Exists(sourcePath))
        {
            throw new DirectoryNotFoundException("源目录不存在: " + sourcePath);
        }

        // 确保目标目录存在
        var destDirectory = Path.GetDirectoryName(zipPath);
        if (!string.IsNullOrEmpty(destDirectory))
        {
            FileHelper.EnsureDirectoryExists(destDirectory);
        }

        ZipFile.CreateFromDirectory(sourcePath, zipPath, compressionLevel, includeBaseDirectory);
    }

    /// <summary>
    /// 异步从目录创建ZIP文件（带进度回调）
    /// </summary>
    /// <param name="sourcePath">源目录路径</param>
    /// <param name="zipPath">ZIP文件路径</param>
    /// <param name="progressCallback">进度回调函数</param>
    /// <param name="compressionLevel">压缩级别，默认为Optimal</param>
    /// <param name="includeBaseDirectory">是否包含基础目录，默认为false</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task CreateFromDirectoryAsync(
        string sourcePath,
        string zipPath,
        Action<ZipProgress>? progressCallback = null,
        CompressionLevel compressionLevel = CompressionLevel.Optimal,
        bool includeBaseDirectory = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new ArgumentException("源目录路径不能为空", nameof(sourcePath));
        }

        if (string.IsNullOrWhiteSpace(zipPath))
        {
            throw new ArgumentException("ZIP文件路径不能为空", nameof(zipPath));
        }

        if (!Directory.Exists(sourcePath))
        {
            throw new DirectoryNotFoundException("源目录不存在: " + sourcePath);
        }

        // 确保目标目录存在
        var destDirectory = Path.GetDirectoryName(zipPath);
        if (!string.IsNullOrEmpty(destDirectory))
        {
            FileHelper.EnsureDirectoryExists(destDirectory);
        }

        await Task.Run(() =>
        {
            // 获取所有文件
            var allFiles = Directory.GetFiles(sourcePath, "*", SearchOption.AllDirectories);
            var totalFiles = allFiles.Length;
            var filesProcessed = 0;

            // 创建ZIP文件
            using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);

            foreach (var filePath in allFiles)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // 计算相对路径
                var relativePath = filePath.Substring(sourcePath.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (includeBaseDirectory)
                {
                    relativePath = Path.Combine(Path.GetFileName(sourcePath), relativePath);
                }

                // 报告进度
                progressCallback?.Invoke(new ZipProgress
                {
                    CurrentFile = relativePath,
                    FilesProcessed = filesProcessed,
                    TotalFiles = totalFiles,
                    ProgressPercentage = (double)filesProcessed / totalFiles * 100
                });

                // 添加文件到ZIP
                archive.CreateEntryFromFile(filePath, relativePath.Replace('\\', '/'), compressionLevel);
                filesProcessed++;
            }

            // 最终进度报告
            progressCallback?.Invoke(new ZipProgress
            {
                CurrentFile = null,
                FilesProcessed = totalFiles,
                TotalFiles = totalFiles,
                ProgressPercentage = 100
            });
        }, cancellationToken);
    }

    /// <summary>
    /// 获取ZIP文件中的文件列表
    /// </summary>
    /// <param name="zipPath">ZIP文件路径</param>
    /// <returns>ZIP文件中的文件条目列表</returns>
    public static IReadOnlyList<ZipArchiveEntry> GetEntries(string zipPath)
    {
        if (string.IsNullOrWhiteSpace(zipPath))
        {
            throw new ArgumentException("ZIP文件路径不能为空", nameof(zipPath));
        }

        if (!File.Exists(zipPath))
        {
            throw new FileNotFoundException("ZIP文件不存在", zipPath);
        }

        using var archive = ZipFile.OpenRead(zipPath);
        return archive.Entries.ToList();
    }

    /// <summary>
    /// 解压ZIP文件中的单个文件
    /// </summary>
    /// <param name="zipPath">ZIP文件路径</param>
    /// <param name="entryName">ZIP中的文件名（相对路径）</param>
    /// <param name="destPath">目标文件路径</param>
    /// <param name="overwrite">是否覆盖已存在的文件，默认为true</param>
    public static void ExtractFile(string zipPath, string entryName, string destPath, bool overwrite = true)
    {
        if (string.IsNullOrWhiteSpace(zipPath))
        {
            throw new ArgumentException("ZIP文件路径不能为空", nameof(zipPath));
        }

        if (string.IsNullOrWhiteSpace(entryName))
        {
            throw new ArgumentException("条目名称不能为空", nameof(entryName));
        }

        if (string.IsNullOrWhiteSpace(destPath))
        {
            throw new ArgumentException("目标文件路径不能为空", nameof(destPath));
        }

        if (!File.Exists(zipPath))
        {
            throw new FileNotFoundException("ZIP文件不存在", zipPath);
        }

        // 确保目标目录存在
        var destDirectory = Path.GetDirectoryName(destPath);
        if (!string.IsNullOrEmpty(destDirectory))
        {
            FileHelper.EnsureDirectoryExists(destDirectory);
        }

        using var archive = ZipFile.OpenRead(zipPath);
        var entry = archive.GetEntry(entryName)
            ?? throw new FileNotFoundException($"ZIP文件中未找到条目: {entryName}");

        entry.ExtractToFile(destPath, overwrite);
    }

    /// <summary>
    /// 添加文件到现有ZIP文件
    /// </summary>
    /// <param name="zipPath">ZIP文件路径</param>
    /// <param name="filePath">要添加的文件路径</param>
    /// <param name="entryName">ZIP中的文件名（相对路径），如果为null则使用文件名</param>
    /// <param name="compressionLevel">压缩级别，默认为Optimal</param>
    public static void AddFile(string zipPath, string filePath, string? entryName = null, CompressionLevel compressionLevel = CompressionLevel.Optimal)
    {
        if (string.IsNullOrWhiteSpace(zipPath))
        {
            throw new ArgumentException("ZIP文件路径不能为空", nameof(zipPath));
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("文件路径不能为空", nameof(filePath));
        }

        if (!File.Exists(zipPath))
        {
            throw new FileNotFoundException("ZIP文件不存在", zipPath);
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("要添加的文件不存在", filePath);
        }

        entryName ??= Path.GetFileName(filePath);

        using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Update);
        archive.CreateEntryFromFile(filePath, entryName, compressionLevel);
    }

    /// <summary>
    /// 从ZIP文件中删除条目
    /// </summary>
    /// <param name="zipPath">ZIP文件路径</param>
    /// <param name="entryName">要删除的条目名称</param>
    public static void RemoveEntry(string zipPath, string entryName)
    {
        if (string.IsNullOrWhiteSpace(zipPath))
        {
            throw new ArgumentException("ZIP文件路径不能为空", nameof(zipPath));
        }

        if (string.IsNullOrWhiteSpace(entryName))
        {
            throw new ArgumentException("条目名称不能为空", nameof(entryName));
        }

        if (!File.Exists(zipPath))
        {
            throw new FileNotFoundException("ZIP文件不存在", zipPath);
        }

        using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Update);
        var entry = archive.GetEntry(entryName)
            ?? throw new FileNotFoundException($"ZIP文件中未找到条目: {entryName}");

        entry.Delete();
    }
}