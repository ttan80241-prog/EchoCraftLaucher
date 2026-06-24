using EchoCL.Models.Account;

namespace EchoCL.Services.Interfaces;

public interface IAuthenticationService
{
    Task<DeviceCodeResult?> GetDeviceCodeAsync();
    Task<MicrosoftAuthResult?> PollDeviceCodeAsync(DeviceCodeResult deviceCode, CancellationToken cancellationToken);
    Task<MinecraftProfile?> GetMinecraftProfileAsync(string accessToken);
    Task<MicrosoftAuthResult?> AuthenticateWithWebViewAsync();
    Task<YggdrasilAuthResult?> AuthenticateWithYggdrasilAsync(string server, string email, string password);
    Task<MicrosoftAuthResult?> RefreshTokenAsync(string refreshToken);
}
