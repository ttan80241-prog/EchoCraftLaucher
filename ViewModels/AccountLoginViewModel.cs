using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Models.Account;
using EchoCL.Services;
using EchoCL.Services.Interfaces;
using System.Diagnostics;

namespace EchoCL.ViewModels;

public partial class AccountLoginViewModel : ObservableObject, INavigationAware
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IAuthenticationService _authService;
    private readonly IDatabaseService _databaseService;

    [ObservableProperty]
    private string _loginType = string.Empty;

    [ObservableProperty]
    private string _status = string.Empty;

    [ObservableProperty]
    private bool _isLoggingIn;

    [ObservableProperty]
    private string _deviceCode = string.Empty;

    [ObservableProperty]
    private string _verificationUrl = string.Empty;

    [ObservableProperty]
    private string _yggdrasilServer = "https://authserver.mojang.com";

    [ObservableProperty]
    private string _yggdrasilEmail = string.Empty;

    [ObservableProperty]
    private string _yggdrasilPassword = string.Empty;

    [ObservableProperty]
    private string _offlineUsername = string.Empty;

    public AccountLoginViewModel(INavigationService navigationService, IDialogService dialogService,
                                IAuthenticationService authService, IDatabaseService databaseService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _authService = authService;
        _databaseService = databaseService;
    }

    public void OnNavigatedTo(object parameter)
    {
        if (parameter is string type)
        {
            LoginType = type;
            Status = string.Empty;
        }
    }

    public void OnNavigatedFrom()
    {
    }

    [RelayCommand]
    private async Task LoginWithDeviceCode()
    {
        IsLoggingIn = true;
        Status = "正在获取设备码...";

        try
        {
            var deviceCodeResult = await _authService.GetDeviceCodeAsync();
            if (deviceCodeResult == null)
            {
                Status = "获取设备码失败";
                return;
            }

            DeviceCode = deviceCodeResult.UserCode;
            VerificationUrl = deviceCodeResult.VerificationUri;
            Status = "请打开上面的链接，输入设备码完成授权";

            Status = "正在等待用户授权...";
            var authResult = await _authService.PollDeviceCodeAsync(deviceCodeResult, CancellationToken.None);
            
            if (authResult != null)
            {
                Status = "正在获取 Minecraft 配置文件...";
                var profile = await _authService.GetMinecraftProfileAsync(authResult.AccessToken);
                
                if (profile != null)
                {
                    var account = new AccountProfile
                    {
                        Id = Guid.NewGuid().ToString(),
                        Name = profile.Name,
                        PlayerName = profile.Name,
                        Uuid = profile.Id,
                        AccountType = "Microsoft",
                        AccessToken = authResult.AccessToken,
                        RefreshToken = authResult.RefreshToken,
                        ExpiresAt = DateTime.Now.AddSeconds(authResult.ExpiresIn),
                        CreatedAt = DateTime.Now
                    };

                    await _databaseService.SaveAccountAsync(account);
                    Status = "登录成功！";
                    await Task.Delay(500);
                    _navigationService.GoBack();
                    return;
                }
            }

            Status = "登录失败或被取消";
        }
        catch (OperationCanceledException)
        {
            Status = "登录已取消";
        }
        catch (Exception ex)
        {
            Status = $"登录失败：{ex.Message}";
        }
        finally
        {
            IsLoggingIn = false;
        }
    }

    [RelayCommand]
    private async Task LoginWithWebView2()
    {
        IsLoggingIn = true;
        Status = "正在打开登录窗口...";

        try
        {
            var authResult = await _authService.AuthenticateWithWebViewAsync();
            if (authResult == null)
            {
                Status = "登录被取消";
                return;
            }

            Status = "正在获取 Minecraft 配置文件...";
            var profile = await _authService.GetMinecraftProfileAsync(authResult.AccessToken);
            
            if (profile != null)
            {
                var account = new AccountProfile
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = profile.Name,
                    PlayerName = profile.Name,
                    Uuid = profile.Id,
                    AccountType = "Microsoft",
                    AccessToken = authResult.AccessToken,
                    RefreshToken = authResult.RefreshToken,
                    ExpiresAt = DateTime.Now.AddSeconds(authResult.ExpiresIn),
                    CreatedAt = DateTime.Now
                };

                await _databaseService.SaveAccountAsync(account);
                Status = "登录成功！";
                await Task.Delay(500);
                _navigationService.GoBack();
                return;
            }

            Status = "获取配置文件失败";
        }
        catch (Exception ex)
        {
            Status = $"登录失败：{ex.Message}";
        }
        finally
        {
            IsLoggingIn = false;
        }
    }

    [RelayCommand]
    private async Task LoginOffline()
    {
        if (string.IsNullOrEmpty(OfflineUsername))
        {
            _dialogService.ShowWarning("请输入用户名", "提示");
            return;
        }

        IsLoggingIn = true;
        Status = "正在创建离线账号...";

        try
        {
            var uuid = Guid.NewGuid().ToString().Replace("-", "");
            
            var account = new AccountProfile
            {
                Id = Guid.NewGuid().ToString(),
                Name = OfflineUsername,
                PlayerName = OfflineUsername,
                Uuid = uuid,
                AccountType = "Offline",
                AccessToken = uuid,
                CreatedAt = DateTime.Now
            };

            await _databaseService.SaveAccountAsync(account);
            Status = "创建成功！";
            await Task.Delay(500);
            _navigationService.GoBack();
        }
        catch (Exception ex)
        {
            Status = $"创建失败：{ex.Message}";
        }
        finally
        {
            IsLoggingIn = false;
        }
    }

    [RelayCommand]
    private async Task LoginYggdrasil()
    {
        if (string.IsNullOrEmpty(YggdrasilEmail) || string.IsNullOrEmpty(YggdrasilPassword))
        {
            _dialogService.ShowWarning("请输入邮箱和密码", "提示");
            return;
        }

        IsLoggingIn = true;
        Status = "正在登录...";

        try
        {
            var result = await _authService.AuthenticateWithYggdrasilAsync(
                YggdrasilServer, YggdrasilEmail, YggdrasilPassword);

            if (result != null)
            {
                var account = new AccountProfile
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = result.Name,
                    PlayerName = result.Name,
                    Uuid = result.Uuid,
                    AccountType = "Auth",
                    AccessToken = result.AccessToken,
                    CreatedAt = DateTime.Now
                };

                await _databaseService.SaveAccountAsync(account);
                Status = "登录成功！";
                await Task.Delay(500);
                _navigationService.GoBack();
            }
            else
            {
                Status = "登录失败";
            }
        }
        catch (Exception ex)
        {
            Status = $"登录失败：{ex.Message}";
        }
        finally
        {
            IsLoggingIn = false;
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        _navigationService.GoBack();
    }

    [RelayCommand]
    private void CopyDeviceCode()
    {
        if (!string.IsNullOrEmpty(DeviceCode))
        {
            System.Windows.Clipboard.SetText(DeviceCode);
            _dialogService.ShowInfo("设备码已复制到剪贴板", "已复制");
        }
    }

    [RelayCommand]
    private void OpenVerificationUrl()
    {
        if (!string.IsNullOrEmpty(VerificationUrl))
        {
            Process.Start(new ProcessStartInfo(VerificationUrl) { UseShellExecute = true });
        }
    }
}
