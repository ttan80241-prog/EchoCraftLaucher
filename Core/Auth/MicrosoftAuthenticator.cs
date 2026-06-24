using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace EchoCL.Core.Auth;

/// <summary>
/// 微软账号认证器
/// 实现完整的微软设备码OAuth登录流程，包括Xbox和Minecraft认证
/// </summary>
public class MicrosoftAuthenticator
{
    /// <summary>
    /// 微软OAuth客户端ID
    /// </summary>
    private const string ClientId = "00000000402b5d4f";

    /// <summary>
    /// 微软OAuth作用域
    /// </summary>
    private const string Scopes = "XboxLive.signin offline_access";

    /// <summary>
    /// 微软设备码端点
    /// </summary>
    private const string DeviceCodeEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/devicecode";

    /// <summary>
    /// 微软令牌端点
    /// </summary>
    private const string TokenEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/token";

    /// <summary>
    /// Xbox认证端点
    /// </summary>
    private const string XboxAuthEndpoint = "https://user.auth.xboxlive.com/user/authenticate";

    /// <summary>
    /// Xbox XSTS认证端点
    /// </summary>
    private const string XstsAuthEndpoint = "https://xsts.auth.xboxlive.com/xsts/authorize";

    /// <summary>
    /// Minecraft认证端点
    /// </summary>
    private const string MinecraftAuthEndpoint = "https://api.minecraftservices.com/authentication/login_with_xbox";

    /// <summary>
    /// Minecraft所有权验证端点
    /// </summary>
    private const string MinecraftOwnershipEndpoint = "https://api.minecraftservices.com/entitlements/mcstore";

    /// <summary>
    /// Minecraft玩家档案端点
    /// </summary>
    private const string MinecraftProfileEndpoint = "https://api.minecraftservices.com/minecraft/profile";

    /// <summary>
    /// HTTP客户端实例
    /// </summary>
    private readonly HttpClient _httpClient;

    /// <summary>
    /// JSON序列化选项
    /// </summary>
    private readonly JsonSerializerOptions _jsonOptions;

    /// <summary>
    /// 构造函数
    /// 初始化HTTP客户端和JSON序列化选项
    /// </summary>
    public MicrosoftAuthenticator()
    {
        _httpClient = new HttpClient();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };
    }

    /// <summary>
    /// 获取设备码
    /// 调用微软OAuth设备码端点，获取用于用户授权的设备码和用户码
    /// </summary>
    /// <returns>设备码响应对象，包含设备码、用户码和验证URL等信息</returns>
    /// <exception cref="HttpRequestException">当HTTP请求失败时抛出</exception>
    public async Task<DeviceCodeResponse> GetDeviceCodeAsync()
    {
        // 构建请求内容
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = ClientId,
            ["scope"] = Scopes
        });

        // 发送请求
        var response = await _httpClient.PostAsync(DeviceCodeEndpoint, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        // 检查响应状态
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"获取设备码失败: {(int)response.StatusCode} {response.StatusCode}\n{responseContent}");
        }

        // 解析响应
        var deviceCodeResponse = JsonSerializer.Deserialize<DeviceCodeResponse>(responseContent, _jsonOptions);
        if (deviceCodeResponse == null)
        {
            throw new JsonException("无法解析设备码响应");
        }

        return deviceCodeResponse;
    }

    /// <summary>
    /// 轮询用户授权状态
    /// 持续轮询微软令牌端点，直到用户完成授权或授权超时
    /// </summary>
    /// <param name="deviceCode">设备码</param>
    /// <param name="interval">轮询间隔（秒），默认使用设备码响应中的间隔</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>微软令牌响应，包含访问令牌和刷新令牌</returns>
    /// <exception cref="InvalidOperationException">当授权被拒绝或超时时抛出</exception>
    /// <exception cref="HttpRequestException">当HTTP请求失败时抛出</exception>
    public async Task<MicrosoftTokenResponse> PollAuthorizationAsync(string deviceCode, int interval = 5, CancellationToken cancellationToken = default)
    {
        // 构建请求内容
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code",
            ["client_id"] = ClientId,
            ["device_code"] = deviceCode
        });

        // 持续轮询直到授权成功或失败
        while (!cancellationToken.IsCancellationRequested)
        {
            var response = await _httpClient.PostAsync(TokenEndpoint, content, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            // 解析响应
            var tokenResponse = JsonSerializer.Deserialize<MicrosoftTokenResponse>(responseContent, _jsonOptions);
            if (tokenResponse == null)
            {
                throw new JsonException("无法解析令牌响应");
            }

            // 检查是否授权成功
            if (!string.IsNullOrEmpty(tokenResponse.AccessToken))
            {
                return tokenResponse;
            }

            // 检查错误类型
            if (!string.IsNullOrEmpty(tokenResponse.Error))
            {
                // 如果用户尚未完成授权，继续等待
                if (tokenResponse.Error == "authorization_pending")
                {
                    await Task.Delay(interval * 1000, cancellationToken);
                    continue;
                }

                // 其他错误直接抛出
                var errorMessage = tokenResponse.Error switch
                {
                    "authorization_declined" => "用户拒绝了授权请求",
                    "expired_token" => "设备码已过期，请重新获取",
                    "bad_verification_code" => "无效的设备码",
                    _ => $"授权失败: {tokenResponse.Error} - {tokenResponse.ErrorDescription}"
                };
                throw new InvalidOperationException(errorMessage);
            }

            // 等待后继续轮询
            await Task.Delay(interval * 1000, cancellationToken);
        }

        throw new OperationCanceledException("授权操作已取消");
    }

    /// <summary>
    /// 使用微软访问令牌交换Xbox令牌
    /// 调用Xbox Live认证端点获取Xbox令牌
    /// </summary>
    /// <param name="msAccessToken">微软访问令牌</param>
    /// <returns>Xbox令牌对象，包含令牌和用户哈希</returns>
    /// <exception cref="HttpRequestException">当HTTP请求失败时抛出</exception>
    public async Task<XboxToken> ExchangeXboxTokenAsync(string msAccessToken)
    {
        // 构建请求体
        var requestBody = new
        {
            Properties = new
            {
                AuthMethod = "RPS",
                SiteName = "user.auth.xboxlive.com",
                RpsTicket = $"d={msAccessToken}"
            },
            RelyingParty = "http://auth.xboxlive.com",
            TokenType = "JWT"
        };

        var content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            "application/json");

        // 发送请求
        var response = await _httpClient.PostAsync(XboxAuthEndpoint, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        // 检查响应状态
        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = (int)response.StatusCode switch
            {
                400 => $"Xbox认证请求格式错误: {responseContent}",
                401 => "Xbox认证失败，访问令牌无效",
                403 => "Xbox认证被拒绝，账号可能受限",
                404 => "Xbox认证端点不存在",
                429 => "Xbox认证请求过于频繁，请稍后重试",
                >= 500 => $"Xbox认证服务器错误: {(int)response.StatusCode}",
                _ => $"Xbox认证失败: {(int)response.StatusCode} {response.StatusCode}\n{responseContent}"
            };
            throw new HttpRequestException(errorMessage);
        }

        // 解析响应
        var xboxResponse = JsonSerializer.Deserialize<XboxAuthResponse>(responseContent, _jsonOptions);
        if (xboxResponse == null || string.IsNullOrEmpty(xboxResponse.Token))
        {
            throw new JsonException("无法解析Xbox认证响应");
        }

        // 提取用户哈希
        var userHash = xboxResponse.DisplayClaims?.Xui?.FirstOrDefault()?.UserHash;
        if (string.IsNullOrEmpty(userHash))
        {
            throw new InvalidOperationException("无法获取Xbox用户哈希");
        }

        return new XboxToken
        {
            Token = xboxResponse.Token,
            UserHash = userHash,
            ExpiresAt = DateTime.UtcNow.AddHours(1) // Xbox令牌通常有效期为1小时
        };
    }

    /// <summary>
    /// 使用Xbox令牌交换XSTS令牌
    /// 调用XSTS认证端点获取XSTS令牌
    /// </summary>
    /// <param name="xboxToken">Xbox令牌</param>
    /// <returns>XSTS令牌对象，包含令牌和用户哈希</returns>
    /// <exception cref="HttpRequestException">当HTTP请求失败时抛出</exception>
    /// <exception cref="InvalidOperationException">当账号年龄受限时抛出</exception>
    public async Task<XboxToken> ExchangeXstsTokenAsync(XboxToken xboxToken)
    {
        // 构建请求体
        var requestBody = new
        {
            Properties = new
            {
                SandboxId = "RETAIL",
                UserTokens = new[] { xboxToken.Token }
            },
            RelyingParty = "rp://api.minecraftservices.com/",
            TokenType = "JWT"
        };

        var content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            "application/json");

        // 发送请求
        var response = await _httpClient.PostAsync(XstsAuthEndpoint, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        // 检查响应状态
        if (!response.IsSuccessStatusCode)
        {
            // 特殊处理XSTS错误
            if ((int)response.StatusCode == 401)
            {
                // 尝试解析错误详情
                try
                {
                    var errorResponse = JsonSerializer.Deserialize<XstsErrorResponse>(responseContent, _jsonOptions);
                    var errorMessage = errorResponse?.XErr switch
                    {
                        2148916233 => "账号未关联Xbox Live账号",
                        2148916235 => "Xbox Live在当前地区不可用",
                        2148916236 => "需要完成Xbox账号验证（如年龄验证）",
                        2148916237 => "账号年龄受限，需要成年人账号授权",
                        2148916238 => "账号属于未成年人，需要家长同意",
                        _ => $"XSTS认证失败: {errorResponse?.XErr} - {errorResponse?.Message}"
                    };
                    throw new InvalidOperationException(errorMessage);
                }
                catch (JsonException)
                {
                    throw new HttpRequestException($"XSTS认证失败: 401 Unauthorized\n{responseContent}");
                }
            }

            var errorMsg = (int)response.StatusCode switch
            {
                400 => $"XSTS认证请求格式错误: {responseContent}",
                403 => "XSTS认证被拒绝，账号可能受限",
                404 => "XSTS认证端点不存在",
                429 => "XSTS认证请求过于频繁，请稍后重试",
                >= 500 => $"XSTS认证服务器错误: {(int)response.StatusCode}",
                _ => $"XSTS认证失败: {(int)response.StatusCode} {response.StatusCode}\n{responseContent}"
            };
            throw new HttpRequestException(errorMsg);
        }

        // 解析响应
        var xstsResponse = JsonSerializer.Deserialize<XboxAuthResponse>(responseContent, _jsonOptions);
        if (xstsResponse == null || string.IsNullOrEmpty(xstsResponse.Token))
        {
            throw new JsonException("无法解析XSTS认证响应");
        }

        // 提取用户哈希
        var userHash = xstsResponse.DisplayClaims?.Xui?.FirstOrDefault()?.UserHash;
        if (string.IsNullOrEmpty(userHash))
        {
            throw new InvalidOperationException("无法获取XSTS用户哈希");
        }

        return new XboxToken
        {
            Token = xstsResponse.Token,
            UserHash = userHash,
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        };
    }

    /// <summary>
    /// 使用XSTS令牌获取Minecraft访问令牌
    /// 调用Minecraft认证端点获取Minecraft访问令牌
    /// </summary>
    /// <param name="xstsToken">XSTS令牌</param>
    /// <param name="userHash">用户哈希</param>
    /// <returns>Minecraft认证响应，包含访问令牌</returns>
    /// <exception cref="HttpRequestException">当HTTP请求失败时抛出</exception>
    public async Task<MinecraftAuthResponse> GetMinecraftTokenAsync(string xstsToken, string userHash)
    {
        // 构建请求体
        var requestBody = new
        {
            identityToken = $"XBL3.0 x={userHash};{xstsToken}",
            ensureLegacyEnabled = true
        };

        var content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            "application/json");

        // 发送请求
        var response = await _httpClient.PostAsync(MinecraftAuthEndpoint, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        // 检查响应状态
        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = (int)response.StatusCode switch
            {
                400 => $"Minecraft认证请求格式错误: {responseContent}",
                401 => "Minecraft认证失败，XSTS令牌无效",
                403 => "Minecraft认证被拒绝，账号可能未购买游戏",
                404 => "Minecraft认证端点不存在",
                429 => "Minecraft认证请求过于频繁，请稍后重试",
                >= 500 => $"Minecraft认证服务器错误: {(int)response.StatusCode}",
                _ => $"Minecraft认证失败: {(int)response.StatusCode} {response.StatusCode}\n{responseContent}"
            };
            throw new HttpRequestException(errorMessage);
        }

        // 解析响应
        var mcResponse = JsonSerializer.Deserialize<MinecraftAuthResponse>(responseContent, _jsonOptions);
        if (mcResponse == null || string.IsNullOrEmpty(mcResponse.AccessToken))
        {
            throw new JsonException("无法解析Minecraft认证响应");
        }

        return mcResponse;
    }

    /// <summary>
    /// 校验游戏所有权
    /// 检查用户是否拥有Minecraft游戏
    /// </summary>
    /// <param name="mcAccessToken">Minecraft访问令牌</param>
    /// <returns>如果用户拥有游戏返回true，否则返回false</returns>
    /// <exception cref="HttpRequestException">当HTTP请求失败时抛出</exception>
    public async Task<bool> CheckGameOwnershipAsync(string mcAccessToken)
    {
        // 创建带有认证头的请求
        using var request = new HttpRequestMessage(HttpMethod.Get, MinecraftOwnershipEndpoint);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", mcAccessToken);

        // 发送请求
        var response = await _httpClient.SendAsync(request);
        var responseContent = await response.Content.ReadAsStringAsync();

        // 检查响应状态
        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = (int)response.StatusCode switch
            {
                401 => "访问令牌无效或已过期",
                403 => "无权访问游戏所有权信息",
                404 => "游戏所有权端点不存在",
                429 => "请求过于频繁，请稍后重试",
                >= 500 => $"服务器错误: {(int)response.StatusCode}",
                _ => $"校验游戏所有权失败: {(int)response.StatusCode} {response.StatusCode}\n{responseContent}"
            };
            throw new HttpRequestException(errorMessage);
        }

        // 解析响应
        var ownershipResponse = JsonSerializer.Deserialize<MinecraftOwnershipResponse>(responseContent, _jsonOptions);
        if (ownershipResponse == null)
        {
            throw new JsonException("无法解析游戏所有权响应");
        }

        // 检查是否拥有游戏
        return ownershipResponse.Items != null && ownershipResponse.Items.Count > 0;
    }

    /// <summary>
    /// 获取玩家档案
    /// 获取玩家的UUID和昵称信息
    /// </summary>
    /// <param name="mcAccessToken">Minecraft访问令牌</param>
    /// <returns>玩家档案响应，包含UUID和昵称</returns>
    /// <exception cref="HttpRequestException">当HTTP请求失败时抛出</exception>
    public async Task<MinecraftProfileResponse> GetPlayerProfileAsync(string mcAccessToken)
    {
        // 创建带有认证头的请求
        using var request = new HttpRequestMessage(HttpMethod.Get, MinecraftProfileEndpoint);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", mcAccessToken);

        // 发送请求
        var response = await _httpClient.SendAsync(request);
        var responseContent = await response.Content.ReadAsStringAsync();

        // 检查响应状态
        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = (int)response.StatusCode switch
            {
                401 => "访问令牌无效或已过期",
                403 => "无权访问玩家档案信息",
                404 => "玩家档案不存在，可能未购买游戏",
                429 => "请求过于频繁，请稍后重试",
                >= 500 => $"服务器错误: {(int)response.StatusCode}",
                _ => $"获取玩家档案失败: {(int)response.StatusCode} {response.StatusCode}\n{responseContent}"
            };
            throw new HttpRequestException(errorMessage);
        }

        // 解析响应
        var profileResponse = JsonSerializer.Deserialize<MinecraftProfileResponse>(responseContent, _jsonOptions);
        if (profileResponse == null)
        {
            throw new JsonException("无法解析玩家档案响应");
        }

        return profileResponse;
    }

    /// <summary>
    /// 执行完整的微软登录流程
    /// 包括获取设备码、轮询授权、交换令牌和获取玩家信息
    /// </summary>
    /// <param name="onDeviceCodeReceived">设备码接收回调，用于通知用户输入验证码</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>微软账号对象，包含完整的账号信息</returns>
    /// <exception cref="InvalidOperationException">当授权失败或游戏所有权验证失败时抛出</exception>
    /// <exception cref="HttpRequestException">当HTTP请求失败时抛出</exception>
    public async Task<MicrosoftAccount> LoginAsync(Action<DeviceCodeResponse>? onDeviceCodeReceived = null, CancellationToken cancellationToken = default)
    {
        // 步骤1: 获取设备码
        var deviceCodeResponse = await GetDeviceCodeAsync();

        // 通知用户设备码信息
        onDeviceCodeReceived?.Invoke(deviceCodeResponse);

        // 步骤2: 轮询授权状态
        var msTokenResponse = await PollAuthorizationAsync(
            deviceCodeResponse.DeviceCode,
            deviceCodeResponse.Interval,
            cancellationToken);

        // 步骤3: 交换Xbox令牌
        var xboxToken = await ExchangeXboxTokenAsync(msTokenResponse.AccessToken);

        // 步骤4: 交换XSTS令牌
        var xstsToken = await ExchangeXstsTokenAsync(xboxToken);

        // 步骤5: 获取Minecraft令牌
        var mcAuthResponse = await GetMinecraftTokenAsync(xstsToken.Token, xstsToken.UserHash);

        // 步骤6: 校验游戏所有权
        var hasOwnership = await CheckGameOwnershipAsync(mcAuthResponse.AccessToken);
        if (!hasOwnership)
        {
            throw new InvalidOperationException("该账号未拥有Minecraft游戏，请先购买游戏");
        }

        // 步骤7: 获取玩家档案
        var profile = await GetPlayerProfileAsync(mcAuthResponse.AccessToken);

        // 创建微软账号对象
        return new MicrosoftAccount
        {
            Name = profile.Name,
            Uuid = profile.Id,
            AccessToken = mcAuthResponse.AccessToken,
            RefreshToken = msTokenResponse.RefreshToken,
            ExpiresAt = DateTime.UtcNow.AddSeconds(mcAuthResponse.ExpiresIn),
            Type = AccountType.Microsoft
        };
    }

    /// <summary>
    /// 使用刷新令牌获取新的访问令牌
    /// 当访问令牌过期时，可以使用刷新令牌获取新的访问令牌
    /// </summary>
    /// <param name="refreshToken">刷新令牌</param>
    /// <returns>微软账号对象，包含更新后的账号信息</returns>
    /// <exception cref="HttpRequestException">当HTTP请求失败时抛出</exception>
    public async Task<MicrosoftAccount> RefreshTokenAsync(string refreshToken)
    {
        // 构建请求内容
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = ClientId,
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["scope"] = Scopes
        });

        // 发送请求
        var response = await _httpClient.PostAsync(TokenEndpoint, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        // 检查响应状态
        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = (int)response.StatusCode switch
            {
                400 => $"刷新令牌请求格式错误或令牌已过期: {responseContent}",
                401 => "刷新令牌无效或已过期",
                403 => "刷新令牌被拒绝",
                404 => "令牌端点不存在",
                429 => "刷新令牌请求过于频繁，请稍后重试",
                >= 500 => $"服务器错误: {(int)response.StatusCode}",
                _ => $"刷新令牌失败: {(int)response.StatusCode} {response.StatusCode}\n{responseContent}"
            };
            throw new HttpRequestException(errorMessage);
        }

        // 解析响应
        var msTokenResponse = JsonSerializer.Deserialize<MicrosoftTokenResponse>(responseContent, _jsonOptions);
        if (msTokenResponse == null || string.IsNullOrEmpty(msTokenResponse.AccessToken))
        {
            throw new JsonException("无法解析刷新令牌响应");
        }

        // 重新执行认证流程
        var xboxToken = await ExchangeXboxTokenAsync(msTokenResponse.AccessToken);
        var xstsToken = await ExchangeXstsTokenAsync(xboxToken);
        var mcAuthResponse = await GetMinecraftTokenAsync(xstsToken.Token, xstsToken.UserHash);

        // 校验游戏所有权
        var hasOwnership = await CheckGameOwnershipAsync(mcAuthResponse.AccessToken);
        if (!hasOwnership)
        {
            throw new InvalidOperationException("该账号未拥有Minecraft游戏，请先购买游戏");
        }

        // 获取玩家档案
        var profile = await GetPlayerProfileAsync(mcAuthResponse.AccessToken);

        // 创建微软账号对象
        return new MicrosoftAccount
        {
            Name = profile.Name,
            Uuid = profile.Id,
            AccessToken = mcAuthResponse.AccessToken,
            RefreshToken = msTokenResponse.RefreshToken,
            ExpiresAt = DateTime.UtcNow.AddSeconds(mcAuthResponse.ExpiresIn),
            Type = AccountType.Microsoft
        };
    }
}

/// <summary>
/// XSTS错误响应模型
/// 用于解析XSTS认证失败时的错误详情
/// </summary>
internal class XstsErrorResponse
{
    /// <summary>
    /// 错误代码
    /// </summary>
    [JsonPropertyName("XErr")]
    public long? XErr { get; set; }

    /// <summary>
    /// 错误消息
    /// </summary>
    [JsonPropertyName("Message")]
    public string? Message { get; set; }
}