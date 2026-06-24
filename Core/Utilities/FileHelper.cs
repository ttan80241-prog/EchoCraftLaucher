using System.IO;

namespace EchoCL.Core.Utilities;

/// <summary>
/// 文件操作工具类
/// 提供常用的文件和目录操作方法
/// </summary>
public static class FileHelper
{
    /// <summary>
    /// 确保指定目录存在，如果不存在则创建
    /// </summary>
    /// <param name="path">目录路径</param>
    public static void EnsureDirectoryExists(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("目录路径不能为空", nameof(path));
        }

        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }
    }

    /// <summary>
    /// 删除指定目录及其所有内容
    /// </summary>
    /// <param name="path">目录路径</param>
    /// <param name="recursive">是否递归删除子目录和文件，默认为true</param>
    public static void DeleteDirectory(string path, bool recursive = true)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("目录路径不能为空", nameof(path));
        }

        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive);
        }
    }

    /// <summary>
    /// 删除指定文件
    /// </summary>
    /// <param name="path">文件路径</param>
    public static void DeleteFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// 复制文件到目标位置
    /// </summary>
    /// <param name="sourcePath">源文件路径</param>
    /// <param name="destPath">目标文件路径</param>
    /// <param name="overwrite">是否覆盖已存在的文件，默认为true</param>
    public static void CopyFile(string sourcePath, string destPath, bool overwrite = true)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new ArgumentException("源文件路径不能为空", nameof(sourcePath));
        }

        if (string.IsNullOrWhiteSpace(destPath))
        {
            throw new ArgumentException("目标文件路径不能为空", nameof(destPath));
        }

        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("源文件不存在", sourcePath);
        }

        // 确保目标目录存在
        var destDirectory = Path.GetDirectoryName(destPath);
        if (!string.IsNullOrEmpty(destDirectory))
        {
            EnsureDirectoryExists(destDirectory);
        }

        File.Copy(sourcePath, destPath, overwrite);
    }

    /// <summary>
    /// 移动文件到目标位置
    /// </summary>
    /// <param name="sourcePath">源文件路径</param>
    /// <param name="destPath">目标文件路径</param>
    /// <param name="overwrite">是否覆盖已存在的文件，默认为true</param>
    public static void MoveFile(string sourcePath, string destPath, bool overwrite = true)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new ArgumentException("源文件路径不能为空", nameof(sourcePath));
        }

        if (string.IsNullOrWhiteSpace(destPath))
        {
            throw new ArgumentException("目标文件路径不能为空", nameof(destPath));
        }

        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("源文件不存在", sourcePath);
        }

        // 确保目标目录存在
        var destDirectory = Path.GetDirectoryName(destPath);
        if (!string.IsNullOrEmpty(destDirectory))
        {
            EnsureDirectoryExists(destDirectory);
        }

        // 如果目标文件存在且需要覆盖，先删除
        if (overwrite && File.Exists(destPath))
        {
            File.Delete(destPath);
        }

        File.Move(sourcePath, destPath, overwrite);
    }

    /// <summary>
    /// 获取文件大小（字节）
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <returns>文件大小（字节），如果文件不存在则返回0</returns>
    public static long GetFileSize(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (!File.Exists(path))
        {
            return 0;
        }

        var fileInfo = new FileInfo(path);
        return fileInfo.Length;
    }

    /// <summary>
    /// 获取格式化的文件大小字符串
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <returns>格式化的文件大小字符串（如：1.5 GB）</returns>
    public static string GetFileSizeFormatted(string path)
    {
        var bytes = GetFileSize(path);
        return FormatFileSize(bytes);
    }

    /// <summary>
    /// 格式化文件大小
    /// </summary>
    /// <param name="bytes">字节数</param>
    /// <returns>格式化的文件大小字符串</returns>
    public static string FormatFileSize(long bytes)
    {
        string[] suffixes = ["B", "KB", "MB", "GB", "TB", "PB"];
        int counter = 0;
        decimal number = bytes;

        while (Math.Round(number / 1024) >= 1)
        {
            number /= 1024;
            counter++;
        }

        return $"{number:n1} {suffixes[counter]}";
    }

    /// <summary>
    /// 读取文件的所有文本内容
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <returns>文件文本内容</returns>
    public static string ReadAllText(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("文件不存在", path);
        }

        return File.ReadAllText(path);
    }

    /// <summary>
    /// 读取文件的所有文本内容（指定编码）
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="encoding">文本编码</param>
    /// <returns>文件文本内容</returns>
    public static string ReadAllText(string path, System.Text.Encoding encoding)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("文件不存在", path);
        }

        return File.ReadAllText(path, encoding);
    }

    /// <summary>
    /// 将文本内容写入文件
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="content">文本内容</param>
    /// <param name="append">是否追加到文件末尾，默认为false（覆盖）</param>
    public static void WriteAllText(string path, string content, bool append = false)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        // 确保目录存在
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            EnsureDirectoryExists(directory);
        }

        if (append)
        {
            File.AppendAllText(path, content);
        }
        else
        {
            File.WriteAllText(path, content);
        }
    }

    /// <summary>
    /// 将文本内容写入文件（指定编码）
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="content">文本内容</param>
    /// <param name="encoding">文本编码</param>
    /// <param name="append">是否追加到文件末尾，默认为false（覆盖）</param>
    public static void WriteAllText(string path, string content, System.Text.Encoding encoding, bool append = false)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        // 确保目录存在
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            EnsureDirectoryExists(directory);
        }

        if (append)
        {
            File.AppendAllText(path, content, encoding);
        }
        else
        {
            File.WriteAllText(path, content, encoding);
        }
    }

    /// <summary>
    /// 异步读取文件的所有文本内容
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>文件文本内容</returns>
    public static async Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("文件不存在", path);
        }

        return await File.ReadAllTextAsync(path, cancellationToken);
    }

    /// <summary>
    /// 异步将文本内容写入文件
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="content">文本内容</param>
    /// <param name="cancellationToken">取消令牌</param>
    public static async Task WriteAllTextAsync(string path, string content, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        // 确保目录存在
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            EnsureDirectoryExists(directory);
        }

        await File.WriteAllTextAsync(path, content, cancellationToken);
    }
}