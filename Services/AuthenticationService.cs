using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Web;
using EchoCL.Configs;
using EchoCL.Models.Account;
using EchoCL.Services.Interfaces;

namespace EchoCL.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly IHttpClientService _httpClientService;
    private const string ClientId = "000000004C12AE6F";
    private const string Scope = "XboxLive.signin offline_access";

    public AuthenticationService(IHttpClientService httpClientService)
    {
        _httpClientService = httpClientService;
    }

    public async Task<DeviceCodeResult?> GetDeviceCodeAsync()
    {
        try
        {
            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "client_id", ClientId },
                { "scope", Scope }
            });

            var response = await _httpClientService.PostAsync(
                "https://login.microsoftonline.com/consumers/oauth2/v2.0/devicecode",
                content,
                null,
                CancellationToken.None);

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            var result = System.Text.Json.JsonSerializer.Deserialize<DeviceCodeResponse>(json);
            if (result != null)
            {
                return new DeviceCodeResult
                {
                    DeviceCode = result.DeviceCode,
                    UserCode = result.UserCode,
                    VerificationUri = result.VerificationUri,
                    ExpiresIn = result.ExpiresIn,
                    Interval = result.Interval
                };
            }
        }
        catch { }
        return null;
    }

    public async Task<MicrosoftAuthResult?> PollDeviceCodeAsync(DeviceCodeResult deviceCode, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(deviceCode.Interval * 1000, cancellationToken);

            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "grant_type", "urn:ietf:params:oauth:grant-type:device_code" },
                { "client_id", ClientId },
                { "device_code", deviceCode.DeviceCode }
            });

            var response = await _httpClientService.PostAsync(
                "https://login.microsoftonline.com/consumers/oauth2/v2.0/token",
                content,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var error = System.Text.Json.JsonSerializer.Deserialize<ErrorResponse>(json);

                if (error?.Error == "authorization_declined" ||
                    error?.Error == "bad_verification_code" ||
                    error?.Error == "expired_token")
                {
                    return null;
                }

                if (error?.Error == "slow_down")
                    deviceCode.Interval += 5;

                continue;
            }

            var tokenResponse = await response.Content.ReadAsStringAsync();
            var token = System.Text.Json.JsonSerializer.Deserialize<TokenResponse>(tokenResponse);
            if (token == null) return null;

            return await CompleteAuthFlow(token);
        }
        return null;
    }

    public async Task<MicrosoftAuthResult?> AuthenticateWithWebViewAsync()
    {
        return null;
    }

    public async Task<YggdrasilAuthResult?> AuthenticateWithYggdrasilAsync(string server, string email, string password)
    {
        try
        {
            var body = new
            {
                agent = new
                {
                    name = "Minecraft",
                    version = 1
                },
                username = email,
                password = password,
                requestUser = true
            };

            var jsonContent = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClientService.PostAsync($"{server}/authenticate", jsonContent, null, CancellationToken.None);
            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            var result = System.Text.Json.JsonSerializer.Deserialize<YggdrasilAuthResponse>(json);
            if (result != null)
            {
                return new YggdrasilAuthResult
                {
                    Name = result.SelectedProfile?.Name ?? string.Empty,
                    Uuid = result.SelectedProfile?.Id ?? string.Empty,
                    AccessToken = result.AccessToken
                };
            }
        }
        catch { }
        return null;
    }

    public async Task<MinecraftProfile?> GetMinecraftProfileAsync(string accessToken)
    {
        return await GetMinecraftProfile(accessToken);
    }

    public async Task<MicrosoftAuthResult?> DeviceCodeLoginAsync(CancellationToken cancellationToken = default)
    {
        var deviceCode = await GetDeviceCode(cancellationToken);
        if (deviceCode == null) return null;

        return await PollToken(deviceCode.DeviceCode, deviceCode.Interval, cancellationToken);
    }

    public async Task<MicrosoftAuthResult?> AuthorizationCodeLoginAsync(string authorizationCode)
    {
        var tokenResponse = await ExchangeAuthorizationCode(authorizationCode);
        if (tokenResponse == null) return null;

        return await CompleteAuthFlow(tokenResponse);
    }

    public async Task<MicrosoftAuthResult?> RefreshTokenAsync(string refreshToken)
    {
        var tokenResponse = await RefreshAccessToken(refreshToken);
        if (tokenResponse == null) return null;

        return await CompleteAuthFlow(tokenResponse);
    }

    public async Task<MinecraftProfile?> GetMinecraftProfile(string accessToken)
    {
        try
        {
            var response = await _httpClientService.GetAsync(
                "https://api.minecraftservices.com/minecraft/profile",
                new Dictionary<string, string>
                {
                    { "Authorization", $"Bearer {accessToken}" }
                });

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            return System.Text.Json.JsonSerializer.Deserialize<MinecraftProfile>(json);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> CheckGameOwnership(string accessToken)
    {
        try
        {
            var response = await _httpClientService.GetAsync(
                "https://api.minecraftservices.com/entitlements/mcstore",
                new Dictionary<string, string>
                {
                    { "Authorization", $"Bearer {accessToken}" }
                });

            if (!response.IsSuccessStatusCode)
                return false;

            var json = await response.Content.ReadAsStringAsync();
            var entitlements = System.Text.Json.JsonSerializer.Deserialize<EntitlementsResponse>(json);
            return entitlements?.Items?.Any(i => i.Name == "game_minecraft") ?? false;
        }
        catch
        {
            return false;
        }
    }

    private async Task<DeviceCodeResponse?> GetDeviceCode(CancellationToken cancellationToken)
    {
        try
        {
            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "client_id", ClientId },
                { "scope", Scope }
            });

            var response = await _httpClientService.PostAsync(
                "https://login.microsoftonline.com/consumers/oauth2/v2.0/devicecode",
                content,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            return System.Text.Json.JsonSerializer.Deserialize<DeviceCodeResponse>(json);
        }
        catch
        {
            return null;
        }
    }

    private async Task<MicrosoftAuthResult?> PollToken(string deviceCode, int interval, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(interval * 1000, cancellationToken);

            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "grant_type", "urn:ietf:params:oauth:grant-type:device_code" },
                { "client_id", ClientId },
                { "device_code", deviceCode }
            });

            var response = await _httpClientService.PostAsync(
                "https://login.microsoftonline.com/consumers/oauth2/v2.0/token",
                content,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var error = System.Text.Json.JsonSerializer.Deserialize<ErrorResponse>(json);

                if (error?.Error == "authorization_declined" ||
                    error?.Error == "bad_verification_code" ||
                    error?.Error == "expired_token")
                {
                    return null;
                }

                if (error?.Error == "slow_down")
                    interval += 5;

                continue;
            }

            var tokenResponse = await response.Content.ReadAsStringAsync();
            var token = System.Text.Json.JsonSerializer.Deserialize<TokenResponse>(tokenResponse);
            if (token == null) return null;

            return await CompleteAuthFlow(token);
        }

        return null;
    }

    private async Task<TokenResponse?> ExchangeAuthorizationCode(string authorizationCode)
    {
        try
        {
            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "client_id", ClientId },
                { "code", authorizationCode },
                { "grant_type", "authorization_code" },
                { "redirect_uri", "https://login.microsoftonline.com/common/oauth2/nativeclient" },
                { "scope", Scope }
            });

            var response = await _httpClientService.PostAsync(
                "https://login.microsoftonline.com/consumers/oauth2/v2.0/token",
                content,
                null);

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            return System.Text.Json.JsonSerializer.Deserialize<TokenResponse>(json);
        }
        catch
        {
            return null;
        }
    }

    private async Task<TokenResponse?> RefreshAccessToken(string refreshToken)
    {
        try
        {
            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "client_id", ClientId },
                { "refresh_token", refreshToken },
                { "grant_type", "refresh_token" },
                { "scope", Scope }
            });

            var response = await _httpClientService.PostAsync(
                "https://login.microsoftonline.com/consumers/oauth2/v2.0/token",
                content,
                null);

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            return System.Text.Json.JsonSerializer.Deserialize<TokenResponse>(json);
        }
        catch
        {
            return null;
        }
    }

    private async Task<MicrosoftAuthResult?> CompleteAuthFlow(TokenResponse token)
    {
        var xblResponse = await AuthenticateXbox(token.AccessToken);
        if (xblResponse == null) return null;

        var xstsResponse = await AuthenticateXsts(xblResponse.Token);
        if (xstsResponse == null) return null;

        var mcResponse = await AuthenticateMinecraft(xblResponse.Uhs, xstsResponse.Token);
        if (mcResponse == null) return null;

        var profile = await GetMinecraftProfile(mcResponse.AccessToken);

        return new MicrosoftAuthResult
        {
            AccessToken = mcResponse.AccessToken,
            RefreshToken = token.RefreshToken,
            ExpiresAt = DateTime.Now.AddSeconds(mcResponse.ExpiresIn),
            Uuid = profile?.Id ?? string.Empty,
            PlayerName = profile?.Name ?? string.Empty
        };
    }

    private async Task<XboxResponse?> AuthenticateXbox(string accessToken)
    {
        try
        {
            var body = new
            {
                Properties = new
                {
                    AuthMethod = "RPS",
                    SiteName = "user.auth.xboxlive.com",
                    RpsTicket = $"d={accessToken}"
                },
                RelyingParty = "http://auth.xboxlive.com",
                TokenType = "JWT"
            };

            var jsonContent = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClientService.PostAsync(
                "https://user.auth.xboxlive.com/user/authenticate",
                jsonContent,
                null);

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            var xblResponse = System.Text.Json.JsonSerializer.Deserialize<XboxResponse>(json);
            if (xblResponse != null && xblResponse.DisplayClaims?.Xui != null && xblResponse.DisplayClaims.Xui.Count > 0)
            {
                xblResponse.Uhs = xblResponse.DisplayClaims.Xui[0].Uhs;
            }
            return xblResponse;
        }
        catch
        {
            return null;
        }
    }

    private async Task<XboxResponse?> AuthenticateXsts(string xblToken)
    {
        try
        {
            var body = new
            {
                Properties = new
                {
                    SandboxId = "RETAIL",
                    UserTokens = new[] { xblToken }
                },
                RelyingParty = "rp://api.minecraftservices.com/",
                TokenType = "JWT"
            };

            var jsonContent = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClientService.PostAsync(
                "https://xsts.auth.xboxlive.com/xsts/authorize",
                jsonContent,
                null);

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            var xstsResponse = System.Text.Json.JsonSerializer.Deserialize<XboxResponse>(json);
            if (xstsResponse != null && xstsResponse.DisplayClaims?.Xui != null && xstsResponse.DisplayClaims.Xui.Count > 0)
            {
                xstsResponse.Uhs = xstsResponse.DisplayClaims.Xui[0].Uhs;
            }
            return xstsResponse;
        }
        catch
        {
            return null;
        }
    }

    private async Task<MinecraftTokenResponse?> AuthenticateMinecraft(string uhs, string xstsToken)
    {
        try
        {
            var body = new
            {
                IdentityToken = $"XBL3.0 x={uhs};{xstsToken}"
            };

            var jsonContent = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClientService.PostAsync(
                "https://api.minecraftservices.com/authentication/login_with_xbox",
                jsonContent,
                null);

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            return System.Text.Json.JsonSerializer.Deserialize<MinecraftTokenResponse>(json);
        }
        catch
        {
            return null;
        }
    }

    private class DeviceCodeResponse
    {
        public string DeviceCode { get; set; } = string.Empty;
        public string UserCode { get; set; } = string.Empty;
        public string VerificationUri { get; set; } = string.Empty;
        public int ExpiresIn { get; set; }
        public int Interval { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    private class TokenResponse
    {
        public string TokenType { get; set; } = string.Empty;
        public string Scope { get; set; } = string.Empty;
        public int ExpiresIn { get; set; }
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
    }

    private class ErrorResponse
    {
        public string Error { get; set; } = string.Empty;
        public string ErrorDescription { get; set; } = string.Empty;
    }

    private class XboxResponse
    {
        public string Token { get; set; } = string.Empty;
        public string Uhs { get; set; } = string.Empty;
        public XboxDisplayClaims DisplayClaims { get; set; } = new();
    }

    private class XboxDisplayClaims
    {
        public List<XboxXui> Xui { get; set; } = new();
    }

    private class XboxXui
    {
        public string Uhs { get; set; } = string.Empty;
    }

    private class MinecraftTokenResponse
    {
        public string Username { get; set; } = string.Empty;
        public string AccessToken { get; set; } = string.Empty;
        public string TokenType { get; set; } = string.Empty;
        public int ExpiresIn { get; set; }
    }

    private class EntitlementsResponse
    {
        public List<EntitlementItem> Items { get; set; } = new();
    }

    private class EntitlementItem
    {
        public string Name { get; set; } = string.Empty;
    }

    private class YggdrasilAuthResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public YggdrasilProfile? SelectedProfile { get; set; }
    }

    private class YggdrasilProfile
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
