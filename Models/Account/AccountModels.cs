namespace EchoCL.Models.Account;

public enum AccountType
{
    Offline,
    Microsoft,
    Yggdrasil
}

public class AccountProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string PlayerName { get; set; } = string.Empty;
    public string? Uuid { get; set; }
    public string AccountType { get; set; } = "Offline";
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? SkinUrl { get; set; }
    public string? CapeUrl { get; set; }
    public bool IsSelected { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? LastUsedAt { get; set; }
    public bool IsLocked { get; set; }
    public byte[]? PasswordHash { get; set; }
}

public class OfflineAccountProfile : AccountProfile
{
    public OfflineAccountProfile()
    {
        AccountType = "Offline";
    }

    public string? LocalSkinPath { get; set; }
    public string? LocalCapePath { get; set; }
    public string SkinModel { get; set; } = "classic";
}

public class MicrosoftAccountProfile : AccountProfile
{
    public MicrosoftAccountProfile()
    {
        AccountType = "Microsoft";
    }

    public string Xuid { get; set; } = string.Empty;
    public bool OwnsGame { get; set; }
    public bool NeedReLogin { get; set; }
}

public class YggdrasilAccountProfile : AccountProfile
{
    public YggdrasilAccountProfile()
    {
        AccountType = "Yggdrasil";
    }

    public string ApiBaseUrl { get; set; } = string.Empty;
    public string ServerName { get; set; } = string.Empty;
    public string ClientToken { get; set; } = string.Empty;
    public bool NeedReLogin { get; set; }
}

public class SkinInfo
{
    public string Url { get; set; } = string.Empty;
    public string Model { get; set; } = "classic";
    public string? LocalPath { get; set; }
    public bool IsSlim => Model == "slim";
}

public class CapeInfo
{
    public string Url { get; set; } = string.Empty;
    public string? LocalPath { get; set; }
    public string Alias { get; set; } = string.Empty;
}

public class MicrosoftAuthResult
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public long ExpiresIn { get; set; }
    public string Uuid { get; set; } = string.Empty;
    public string PlayerName { get; set; } = string.Empty;
}

public class MinecraftProfile
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<SkinData> Skins { get; set; } = new();
    public List<CapeData> Capes { get; set; } = new();
}

public class SkinData
{
    public string Id { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Variant { get; set; } = string.Empty;
    public string Alias { get; set; } = string.Empty;
}

public class CapeData
{
    public string Id { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public class DeviceCodeResult
{
    public string DeviceCode { get; set; } = string.Empty;
    public string UserCode { get; set; } = string.Empty;
    public string VerificationUri { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
    public int Interval { get; set; }
}

public class YggdrasilAuthResult
{
    public string Name { get; set; } = string.Empty;
    public string Uuid { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
}
