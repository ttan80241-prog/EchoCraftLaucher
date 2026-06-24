using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace EchoCL.Core.Auth;

/// <summary>
/// 离线登录认证器
/// 提供离线模式的账号登录功能，无需网络验证
/// </summary>
public class OfflineAuthenticator
{
    /// <summary>
    /// 异步执行离线登录
    /// 生成一个随机UUID作为账号标识，并创建离线账号对象
    /// </summary>
    /// <param name="username">用户名/玩家昵称</param>
    /// <returns>包含账号信息的Account对象</returns>
    /// <exception cref="ArgumentException">当用户名为空或仅包含空白字符时抛出</exception>
    public Task<Account> LoginAsync(string username)
    {
        // 验证用户名是否有效
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("用户名不能为空", nameof(username));
        }

        // 创建离线账号
        var account = new Account
        {
            Name = username.Trim(),
            Uuid = GenerateRandomUuid(),
            AccessToken = GenerateOfflineAccessToken(),
            Type = AccountType.Offline
        };

        return Task.FromResult(account);
    }

    /// <summary>
    /// 生成随机UUID
    /// 使用加密安全的随机数生成器创建UUID v4格式
    /// 返回无冒号的32位十六进制字符串格式
    /// </summary>
    /// <returns>无冒号格式的UUID字符串（32位十六进制字符）</returns>
    private string GenerateRandomUuid()
    {
        // 使用加密安全的随机数生成器
        var bytes = new byte[16];
        RandomNumberGenerator.Fill(bytes);

        // 设置UUID版本4的标志位（第6字节的高4位为0100，即版本4）
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x40);
        // 设置变体标志位（第8字节的高2位为10）
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);

        // 转换为无冒号的十六进制字符串格式
        var sb = new StringBuilder(32);
        for (int i = 0; i < 16; i++)
        {
            sb.Append(bytes[i].ToString("x2"));
        }

        return sb.ToString();
    }

    /// <summary>
    /// 生成离线访问令牌
    /// 离线模式下令牌仅作为占位符使用
    /// </summary>
    /// <returns>生成的离线访问令牌</returns>
    private string GenerateOfflineAccessToken()
    {
        // 生成一个随机的访问令牌作为占位符
        var bytes = new byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes);
    }
}