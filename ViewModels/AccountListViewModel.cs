using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Helpers;
using EchoCL.Models.Account;
using EchoCL.Services;
using EchoCL.Services.Interfaces;

namespace EchoCL.ViewModels;

public partial class AccountListViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IDatabaseService _databaseService;
    private readonly IAuthenticationService _authenticationService;

    [ObservableProperty]
    private AccountProfile? _selectedAccount;

    [ObservableProperty]
    private bool _isLoading;

    public ObservableCollection<AccountProfile> Accounts { get; } = new();

    public AccountListViewModel(INavigationService navigationService, IDialogService dialogService,
                                IDatabaseService databaseService, IAuthenticationService authenticationService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _databaseService = databaseService;
        _authenticationService = authenticationService;

        _ = LoadAccountsAsync();
    }

    private async Task LoadAccountsAsync()
    {
        IsLoading = true;
        try
        {
            var accounts = await _databaseService.GetAllAccountsAsync();
            Accounts.Clear();
            foreach (var account in accounts)
            {
                account.IsSelected = false;
                Accounts.Add(account);
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"加载账号失败：{ex.Message}", "错误");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void AddMicrosoftAccount()
    {
        _navigationService.NavigateTo<AccountLoginViewModel>("microsoft");
    }

    [RelayCommand]
    private async Task AddOfflineAccount()
    {
        var name = _dialogService.ShowInput("请输入玩家名称：", "添加离线账号", "Player");
        if (!string.IsNullOrEmpty(name))
        {
            var account = new AccountProfile
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                AccountType = "Offline",
                Uuid = Guid.NewGuid().ToString("N"),
                CreatedAt = DateTime.Now
            };

            await _databaseService.SaveAccountAsync(account);
            Accounts.Add(account);
            SelectedAccount = account;
        }
    }

    [RelayCommand]
    private void AddYggdrasilAccount()
    {
        _navigationService.NavigateTo<AccountLoginViewModel>("yggdrasil");
    }

    [RelayCommand]
    private void SelectAccount(AccountProfile? account)
    {
        if (account != null)
        {
            foreach (var acc in Accounts)
                acc.IsSelected = false;
            account.IsSelected = true;
            SelectedAccount = account;
        }
    }

    [RelayCommand]
    private void EditAccount(AccountProfile? account)
    {
        _dialogService.ShowInfo("编辑账号功能开发中...", "提示");
    }

    [RelayCommand]
    private async Task DeleteAccount(AccountProfile? account)
    {
        if (account != null && _dialogService.ShowConfirm(
                $"确定要删除账号 \"{account.Name}\" 吗？",
                "删除确认"))
        {
            await _databaseService.DeleteAccountAsync(account.Id);
            Accounts.Remove(account);
            SelectedAccount = null;
        }
    }

    [RelayCommand]
    private void ManageSkin(AccountProfile? account)
    {
        if (account != null)
        {
            _navigationService.NavigateTo<SkinManagerViewModel>(account);
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.GoBack();
    }

    [RelayCommand]
    private async Task RefreshToken(AccountProfile? account)
    {
        if (account != null && !string.IsNullOrEmpty(account.RefreshToken) && account.AccountType == "Microsoft")
        {
            try
            {
                var result = await _authenticationService.RefreshTokenAsync(account.RefreshToken);
                if (result != null)
                {
                    account.AccessToken = result.AccessToken;
                    account.RefreshToken = result.RefreshToken;
                    account.ExpiresAt = result.ExpiresAt;
                    await _databaseService.UpdateAccountTokenAsync(account.Id, result.AccessToken, result.ExpiresAt);
                    _dialogService.ShowInfo("令牌刷新成功", "提示");
                }
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"令牌刷新失败：{ex.Message}", "错误");
            }
        }
    }
}
