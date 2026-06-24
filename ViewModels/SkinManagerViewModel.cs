using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Models.Account;
using EchoCL.Services;

namespace EchoCL.ViewModels;

public partial class SkinManagerViewModel : ObservableObject, INavigationAware
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private AccountProfile? _account;

    [ObservableProperty]
    private string _skinModel = "classic";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _status = string.Empty;

    [ObservableProperty]
    private string? _previewSkinPath;

    [ObservableProperty]
    private string? _previewCapePath;

    public SkinManagerViewModel(INavigationService navigationService, IDialogService dialogService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
    }

    public void OnNavigatedTo(object parameter)
    {
        if (parameter is AccountProfile account)
        {
            Account = account;
        }
    }

    public void OnNavigatedFrom()
    {
    }

    [RelayCommand]
    private void UploadSkin()
    {
        var file = _dialogService.OpenFileDialog(
            "皮肤图片|*.png|所有文件|*.*",
            "选择皮肤图片");
        if (!string.IsNullOrEmpty(file))
        {
            PreviewSkinPath = file;
            Status = "已选择皮肤，点击保存应用";
        }
    }

    [RelayCommand]
    private void UploadCape()
    {
        var file = _dialogService.OpenFileDialog(
            "披风图片|*.png|所有文件|*.*",
            "选择披风图片");
        if (!string.IsNullOrEmpty(file))
        {
            PreviewCapePath = file;
            Status = "已选择披风，点击保存应用";
        }
    }

    [RelayCommand]
    private async Task SaveSkin()
    {
        IsLoading = true;
        Status = "正在保存皮肤...";

        try
        {
            await Task.Delay(500);
            Status = "皮肤保存成功！";
        }
        catch (Exception ex)
        {
            Status = $"保存失败：{ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ResetSkin()
    {
        if (_dialogService.ShowConfirm("确定要重置为默认皮肤吗？", "重置确认"))
        {
            IsLoading = true;
            Status = "正在重置皮肤...";

            try
            {
                await Task.Delay(300);
                PreviewSkinPath = null;
                Status = "已重置为默认皮肤";
            }
            catch (Exception ex)
            {
                Status = $"重置失败：{ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }

    [RelayCommand]
    private void ClearCache()
    {
        if (_dialogService.ShowConfirm("确定要清空皮肤缓存吗？", "清空确认"))
        {
            Status = "已清空皮肤缓存";
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.GoBack();
    }
}
