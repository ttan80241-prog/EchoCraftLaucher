using System.IO;
using System.Security.Cryptography;

namespace EchoCL.Core.Utilities;

/// <summary>
/// 哈希校验工具类
/// 提供文件哈希计算和校验功能
/// </summary>
public static class HashHelper
{
    /// <summary>
    /// 计算文件的SHA1哈希值
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <returns>SHA1哈希值（小写十六进制字符串）</returns>
    public static string ComputeSHA1(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("文件不存在", path);
        }

        using var stream = File.OpenRead(path);
        using var sha1 = SHA1.Create();
        var hash = sha1.ComputeHash(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// 异步计算文件的SHA1哈希值
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>SHA1哈希值（小写十六进制字符串）</returns>
    public static async Task<string> ComputeSHA1Async(string path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("文件不存在", path);
        }

        await using var stream = File.OpenRead(path);
        using var sha1 = SHA1.Create();
        var hash = await sha1.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// 验证文件的SHA1哈希值是否匹配
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="expectedHash">期望的SHA1哈希值（不区分大小写）</param>
    /// <returns>如果哈希值匹配返回true，否则返回false</returns>
    public static bool VerifySHA1(string path, string expectedHash)
    {
        if (string.IsNullOrWhiteSpace(expectedHash))
        {
            throw new ArgumentException("期望的哈希值不能为空", nameof(expectedHash));
        }

        var actualHash = ComputeSHA1(path);
        return string.Equals(actualHash, expectedHash.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 异步验证文件的SHA1哈希值是否匹配
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="expectedHash">期望的SHA1哈希值（不区分大小写）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>如果哈希值匹配返回true，否则返回false</returns>
    public static async Task<bool> VerifySHA1Async(string path, string expectedHash, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(expectedHash))
        {
            throw new ArgumentException("期望的哈希值不能为空", nameof(expectedHash));
        }

        var actualHash = await ComputeSHA1Async(path, cancellationToken);
        return string.Equals(actualHash, expectedHash.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 计算文件的MD5哈希值
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <returns>MD5哈希值（小写十六进制字符串）</returns>
    public static string ComputeMD5(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("文件不存在", path);
        }

        using var stream = File.OpenRead(path);
        using var md5 = MD5.Create();
        var hash = md5.ComputeHash(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// 异步计算文件的MD5哈希值
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>MD5哈希值（小写十六进制字符串）</returns>
    public static async Task<string> ComputeMD5Async(string path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("文件不存在", path);
        }

        await using var stream = File.OpenRead(path);
        using var md5 = MD5.Create();
        var hash = await md5.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// 验证文件的MD5哈希值是否匹配
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="expectedHash">期望的MD5哈希值（不区分大小写）</param>
    /// <returns>如果哈希值匹配返回true，否则返回false</returns>
    public static bool VerifyMD5(string path, string expectedHash)
    {
        if (string.IsNullOrWhiteSpace(expectedHash))
        {
            throw new ArgumentException("期望的哈希值不能为空", nameof(expectedHash));
        }

        var actualHash = ComputeMD5(path);
        return string.Equals(actualHash, expectedHash.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 异步验证文件的MD5哈希值是否匹配
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="expectedHash">期望的MD5哈希值（不区分大小写）</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>如果哈希值匹配返回true，否则返回false</returns>
    public static async Task<bool> VerifyMD5Async(string path, string expectedHash, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(expectedHash))
        {
            throw new ArgumentException("期望的哈希值不能为空", nameof(expectedHash));
        }

        var actualHash = await ComputeMD5Async(path, cancellationToken);
        return string.Equals(actualHash, expectedHash.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 计算文件的SHA256哈希值
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <returns>SHA256哈希值（小写十六进制字符串）</returns>
    public static string ComputeSHA256(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("文件不存在", path);
        }

        using var stream = File.OpenRead(path);
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// 异步计算文件的SHA256哈希值
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>SHA256哈希值（小写十六进制字符串）</returns>
    public static async Task<string> ComputeSHA256Async(string path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("文件路径不能为空", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("文件不存在", path);
        }

        await using var stream = File.OpenRead(path);
        using var sha256 = SHA256.Create();
        var hash = await sha256.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}