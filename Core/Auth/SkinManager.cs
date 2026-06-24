using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EchoCL.Core.Auth;

/// <summary>
/// 皮肤信息
/// </summary>
public class SkinInfo
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("variant")]
    public string? Variant { get; set; }

    [JsonPropertyName("alias")]
    public string? Alias { get; set; }
}

/// <summary>
/// 披风信息
/// </summary>
public class CapeInfo
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("alias")]
    public string? Alias { get; set; }
}

/// <summary>
/// 玩家档案
/// </summary>
public class PlayerProfile
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("skins")]
    public List<SkinInfo> Skins { get; set; } = new();

    [JsonPropertyName("capes")]
    public List<CapeInfo> Capes { get; set; } = new();
}

/// <summary>
/// 皮肤管理器
/// 提供皮肤和披风的获取、上传、重置功能
/// </summary>
public class SkinManager
{
    private const string ProfileEndpoint = "https://api.minecraftservices.com/minecraft/profile";
    private const string SkinUploadEndpoint = "https://api.minecraftservices.com/minecraft/profile/skins";
    private const string SkinResetEndpoint = "https://api.minecraftservices.com/user/profile/skin/active";
    private const string SessionServerEndpoint = "https://sessionserver.mojang.com/session/minecraft/profile";

    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;

    public SkinManager()
    {
        _httpClient = new HttpClient();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };
    }

    /// <summary>
    /// 获取玩家档案（包含皮肤和披风信息）
    /// </summary>
    public async Task<PlayerProfile?> GetProfileAsync(string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ProfileEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return null;

        var content = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<PlayerProfile>(content, _jsonOptions);
    }

    /// <summary>
    /// 通过UUID获取皮肤信息（无需登录）
    /// </summary>
    public async Task<PlayerProfile?> GetProfileByUuidAsync(string uuid)
    {
        try
        {
            var url = $"{SessionServerEndpoint}/{uuid}";
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return null;

            var content = await response.Content.ReadAsStringAsync();
            var sessionProfile = JsonSerializer.Deserialize<SessionProfile>(content, _jsonOptions);

            if (sessionProfile?.Properties == null)
                return null;

            var texturesProp = sessionProfile.Properties.FirstOrDefault(p => p.Name == "textures");
            if (texturesProp == null || string.IsNullOrEmpty(texturesProp.Value))
                return null;

            var decoded = Convert.FromBase64String(texturesProp.Value);
            var texturesJson = System.Text.Encoding.UTF8.GetString(decoded);
            var textures = JsonSerializer.Deserialize<TextureData>(texturesJson, _jsonOptions);

            var profile = new PlayerProfile
            {
                Id = sessionProfile.Id,
                Name = sessionProfile.Name
            };

            if (textures?.Textures?.Skin != null)
            {
                profile.Skins.Add(new SkinInfo
                {
                    Url = textures.Textures.Skin.Url,
                    Variant = textures.Textures.Skin.Metadata?.Model == "slim" ? "slim" : "classic",
                    State = "ACTIVE"
                });
            }

            if (textures?.Textures?.Cape != null)
            {
                profile.Capes.Add(new CapeInfo
                {
                    Url = textures.Textures.Cape.Url,
                    State = "ACTIVE"
                });
            }

            return profile;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 上传皮肤
    /// </summary>
    public async Task<bool> UploadSkinAsync(string accessToken, string imagePath, string variant = "")
    {
        if (!File.Exists(imagePath))
            throw new FileNotFoundException("皮肤图片不存在", imagePath);

        using var request = new HttpRequestMessage(HttpMethod.Put, SkinUploadEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(variant), "variant");

        var imageBytes = await File.ReadAllBytesAsync(imagePath);
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(imageContent, "file", Path.GetFileName(imagePath));

        request.Content = content;

        var response = await _httpClient.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

    /// <summary>
    /// 重置皮肤
    /// </summary>
    public async Task<bool> ResetSkinAsync(string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, SkinResetEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await _httpClient.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

    /// <summary>
    /// 下载皮肤图片
    /// </summary>
    public async Task<byte[]?> DownloadSkinAsync(string skinUrl)
    {
        try
        {
            var response = await _httpClient.GetAsync(skinUrl);
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadAsByteArrayAsync();
        }
        catch
        {
            return null;
        }
    }

    private class SessionProfile
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("properties")]
        public List<SessionProperty>? Properties { get; set; }
    }

    private class SessionProperty
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("value")]
        public string? Value { get; set; }
    }

    private class TextureData
    {
        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; }

        [JsonPropertyName("profileId")]
        public string? ProfileId { get; set; }

        [JsonPropertyName("profileName")]
        public string? ProfileName { get; set; }

        [JsonPropertyName("textures")]
        public TextureList? Textures { get; set; }
    }

    private class TextureList
    {
        [JsonPropertyName("SKIN")]
        public SkinTexture? Skin { get; set; }

        [JsonPropertyName("CAPE")]
        public CapeTexture? Cape { get; set; }
    }

    private class SkinTexture
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }

        [JsonPropertyName("metadata")]
        public SkinMetadata? Metadata { get; set; }
    }

    private class CapeTexture
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }

    private class SkinMetadata
    {
        [JsonPropertyName("model")]
        public string? Model { get; set; }
    }
}
