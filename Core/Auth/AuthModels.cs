using System;
using System.Text.Json.Serialization;

namespace EchoCL.Core.Auth;

/// <summary>
/// 账号类型枚举
/// </summary>
public enum AccountType
{
    /// <summary>
    /// 离线账号
    /// </summary>
    Offline,

    /// <summary>
    /// 微软账号
    /// </summary>
    Microsoft
}

/// <summary>
/// 账号基类
/// 包含账号的基本信息，如用户名、UUID、访问令牌和账号类型
/// </summary>
public class Account
{
    /// <summary>
    /// 账号名称（玩家昵称）
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 账号唯一标识符（UUID）
    /// 存储格式为无冒号的32位十六进制字符串
    /// </summary>
    public string Uuid { get; set; } = string.Empty;

    /// <summary>
    /// 访问令牌
    /// 用于游戏启动时的身份验证
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// 账号类型
    /// 区分离线账号和微软账号
    /// </summary>
    public AccountType Type { get; set; } = AccountType.Offline;
}

/// <summary>
/// 微软账号类
/// 继承自Account基类，增加刷新令牌和过期时间属性
/// </summary>
public class MicrosoftAccount : Account
{
    /// <summary>
    /// 刷新令牌
    /// 用于在访问令牌过期后获取新的访问令牌
    /// </summary>
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>
    /// 访问令牌过期时间
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// 构造函数
    /// 设置账号类型为微软账号
    /// </summary>
    public MicrosoftAccount()
    {
        Type = AccountType.Microsoft;
    }
}

/// <summary>
/// 设备码响应模型
/// 用于微软设备码登录流程的第一步
/// </summary>
public class DeviceCodeResponse
{
    /// <summary>
    /// 设备码
    /// 用于后续轮询授权状态
    /// </summary>
    [JsonPropertyName("device_code")]
    public string DeviceCode { get; set; } = string.Empty;

    /// <summary>
    /// 用户码
    /// 用户需要在浏览器中输入的验证码
    /// </summary>
    [JsonPropertyName("user_code")]
    public string UserCode { get; set; } = string.Empty;

    /// <summary>
    /// 验证URL
    /// 用户需要访问的验证页面地址
    /// </summary>
    [JsonPropertyName("verification_uri")]
    public string VerificationUrl { get; set; } = string.Empty;

    /// <summary>
    /// 过期时间（秒）
    /// 设备码的有效期
    /// </summary>
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }

    /// <summary>
    /// 轮询间隔（秒）
    /// 客户端轮询授权状态的最小间隔时间
    /// </summary>
    [JsonPropertyName("interval")]
    public int Interval { get; set; }
}

/// <summary>
/// Xbox令牌模型
/// 用于存储Xbox Live认证返回的令牌信息
/// </summary>
public class XboxToken
{
    /// <summary>
    /// Xbox令牌
    /// 用于后续XSTS认证
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// 用户哈希
    /// 用于Minecraft认证
    /// </summary>
    public string UserHash { get; set; } = string.Empty;

    /// <summary>
    /// 令牌过期时间
    /// </summary>
    public DateTime ExpiresAt { get; set; }
}

/// <summary>
/// Minecraft认证响应模型
/// 用于存储Minecraft服务返回的认证信息
/// </summary>
public class MinecraftAuthResponse
{
    /// <summary>
    /// 访问令牌
    /// 用于Minecraft游戏的身份验证
    /// </summary>
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// 过期时间（秒）
    /// 访问令牌的有效期
    /// </summary>
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }

    /// <summary>
    /// 用户名
    /// Minecraft玩家昵称
    /// </summary>
    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// 用户UUID
    /// Minecraft账号的唯一标识符
    /// </summary>
    [JsonPropertyName("uuid")]
    public string UUID { get; set; } = string.Empty;
}

/// <summary>
/// 微软令牌响应模型
/// 用于存储OAuth令牌交换返回的信息
/// </summary>
public class MicrosoftTokenResponse
{
    /// <summary>
    /// 访问令牌
    /// </summary>
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// 令牌类型
    /// 通常为 "Bearer"
    /// </summary>
    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = string.Empty;

    /// <summary>
    /// 过期时间（秒）
    /// </summary>
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }

    /// <summary>
    /// 刷新令牌
    /// 用于获取新的访问令牌
    /// </summary>
    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>
    /// 错误信息
    /// 当请求失败时返回的错误代码
    /// </summary>
    [JsonPropertyName("error")]
    public string? Error { get; set; }

    /// <summary>
    /// 错误描述
    /// 当请求失败时返回的错误详情
    /// </summary>
    [JsonPropertyName("error_description")]
    public string? ErrorDescription { get; set; }
}

/// <summary>
/// Xbox认证响应模型
/// 用于存储Xbox Live认证返回的信息
/// </summary>
internal class XboxAuthResponse
{
    /// <summary>
    /// 令牌信息
    /// </summary>
    [JsonPropertyName("Token")]
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// 显示声明信息
    /// 包含用户哈希等信息
    /// </summary>
    [JsonPropertyName("DisplayClaims")]
    public XboxDisplayClaims? DisplayClaims { get; set; }
}

/// <summary>
/// Xbox显示声明信息
/// </summary>
internal class XboxDisplayClaims
{
    /// <summary>
    /// 用户信息列表
    /// 包含用户哈希等信息
    /// </summary>
    [JsonPropertyName("xui")]
    public List<XboxUserInfo>? Xui { get; set; }
}

/// <summary>
/// Xbox用户信息
/// </summary>
internal class XboxUserInfo
{
    /// <summary>
    /// 用户哈希
    /// </summary>
    [JsonPropertyName("uhs")]
    public string UserHash { get; set; } = string.Empty;
}

/// <summary>
/// Minecraft所有权响应模型
/// 用于验证用户是否拥有Minecraft游戏
/// </summary>
internal class MinecraftOwnershipResponse
{
    /// <summary>
    /// 物品列表
    /// 包含用户拥有的游戏项目
    /// </summary>
    [JsonPropertyName("items")]
    public List<MinecraftOwnershipItem>? Items { get; set; }

    /// <summary>
    /// 签名
    /// </summary>
    [JsonPropertyName("signature")]
    public string? Signature { get; set; }

    /// <summary>
    /// 密钥ID
    /// </summary>
    [JsonPropertyName("keyId")]
    public string? KeyId { get; set; }

    /// <summary>
    /// 请求ID
    /// </summary>
    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }
}

/// <summary>
/// Minecraft所有权项目
/// </summary>
internal class MinecraftOwnershipItem
{
    /// <summary>
    /// 名称
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>
    /// 签名
    /// </summary>
    [JsonPropertyName("signature")]
    public string? Signature { get; set; }
}

/// <summary>
/// Minecraft玩家档案响应模型
/// 用于获取玩家的UUID和昵称
/// </summary>
public class MinecraftProfileResponse
{
    /// <summary>
    /// 玩家ID（UUID）
    /// </summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// 玩家名称
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}