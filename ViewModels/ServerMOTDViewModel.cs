using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Services;

namespace EchoCL.ViewModels;

public partial class ServerMOTDViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private string _serverAddress = string.Empty;

    [ObservableProperty]
    private int _serverPort = 25565;

    [ObservableProperty]
    private bool _isQuerying;

    [ObservableProperty]
    private string _status = "请输入服务器地址进行查询";

    [ObservableProperty]
    private string _motd = string.Empty;

    [ObservableProperty]
    private int _onlinePlayers;

    [ObservableProperty]
    private int _maxPlayers;

    [ObservableProperty]
    private string _version = string.Empty;

    [ObservableProperty]
    private long _latency;

    [ObservableProperty]
    private BitmapImage? _serverIcon;

    public ObservableCollection<string> HistoryServers { get; } = new();

    public ServerMOTDViewModel(INavigationService navigationService, IDialogService dialogService)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    private async Task QueryServer()
    {
        if (string.IsNullOrWhiteSpace(ServerAddress))
        {
            _dialogService.ShowWarning("请输入服务器地址", "提示");
            return;
        }

        IsQuerying = true;
        Status = "正在查询服务器...";
        ServerIcon = null;

        try
        {
            using var pingService = new McPingService(ServerAddress, ServerPort);
            var result = await pingService.PingAsync();

            if (result != null)
            {
                Motd = result.Description ?? "无描述";
                OnlinePlayers = result.Players?.Online ?? 0;
                MaxPlayers = result.Players?.Max ?? 0;
                Version = result.Version?.Name ?? "未知版本";
                Latency = result.Latency;
                Status = "查询成功";

                if (!string.IsNullOrEmpty(result.Favicon))
                {
                    try
                    {
                        var base64Data = result.Favicon.Split(',').Last();
                        var imageBytes = Convert.FromBase64String(base64Data);
                        using var stream = new MemoryStream(imageBytes);
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.StreamSource = stream;
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        ServerIcon = bitmap;
                    }
                    catch
                    {
                    }
                }

                if (!HistoryServers.Contains($"{ServerAddress}:{ServerPort}"))
                {
                    HistoryServers.Insert(0, $"{ServerAddress}:{ServerPort}");
                    if (HistoryServers.Count > 10)
                        HistoryServers.RemoveAt(HistoryServers.Count - 1);
                }
            }
            else
            {
                Status = "无法连接到服务器";
                _dialogService.ShowError("无法连接到服务器，请检查地址和网络", "错误");
            }
        }
        catch (Exception ex)
        {
            Status = $"查询失败：{ex.Message}";
            _dialogService.ShowError($"查询服务器失败：{ex.Message}", "错误");
        }
        finally
        {
            IsQuerying = false;
        }
    }

    [RelayCommand]
    private void ConnectHistory(string? address)
    {
        if (!string.IsNullOrEmpty(address))
        {
            var parts = address.Split(':');
            ServerAddress = parts[0];
            if (parts.Length > 1 && int.TryParse(parts[1], out var port))
                ServerPort = port;
            _ = QueryServer();
        }
    }

    [RelayCommand]
    private void ClearHistory()
    {
        HistoryServers.Clear();
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.GoBack();
    }
}
