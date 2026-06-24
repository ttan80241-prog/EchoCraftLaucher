using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace EchoCL.Helpers;

public static class HashHelper
{
    public static string ComputeSha1(string filePath)
    {
        using var fs = File.OpenRead(filePath);
        using var sha1 = SHA1.Create();
        var hash = sha1.ComputeHash(fs);
        return ToHexString(hash);
    }

    public static string ComputeSha256(string filePath)
    {
        using var fs = File.OpenRead(filePath);
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(fs);
        return ToHexString(hash);
    }

    public static string ComputeSha1(byte[] data)
    {
        using var sha1 = SHA1.Create();
        var hash = sha1.ComputeHash(data);
        return ToHexString(hash);
    }

    public static string ComputeSha256(byte[] data)
    {
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(data);
        return ToHexString(hash);
    }

    public static string ComputeMd5(string filePath)
    {
        using var fs = File.OpenRead(filePath);
        using var md5 = MD5.Create();
        var hash = md5.ComputeHash(fs);
        return ToHexString(hash);
    }

    public static async Task<string> ComputeSha1Async(string filePath, CancellationToken cancellationToken = default)
    {
        using var fs = File.OpenRead(filePath);
        using var sha1 = SHA1.Create();
        var hash = await sha1.ComputeHashAsync(fs, cancellationToken);
        return ToHexString(hash);
    }

    public static async Task<string> ComputeSha256Async(string filePath, CancellationToken cancellationToken = default)
    {
        using var fs = File.OpenRead(filePath);
        using var sha256 = SHA256.Create();
        var hash = await sha256.ComputeHashAsync(fs, cancellationToken);
        return ToHexString(hash);
    }

    public static bool VerifySha1(string filePath, string expectedSha1)
    {
        if (!File.Exists(filePath)) return false;
        if (string.IsNullOrEmpty(expectedSha1)) return true;
        try
        {
            var actual = ComputeSha1(filePath);
            return string.Equals(actual, expectedSha1, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool VerifySha256(string filePath, string expectedSha256)
    {
        if (!File.Exists(filePath)) return false;
        if (string.IsNullOrEmpty(expectedSha256)) return true;
        try
        {
            var actual = ComputeSha256(filePath);
            return string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string ToHexString(byte[] bytes)
    {
        var sb = new StringBuilder(bytes.Length * 2);
        foreach (var b in bytes)
            sb.Append(b.ToString("x2"));
        return sb.ToString();
    }
}
