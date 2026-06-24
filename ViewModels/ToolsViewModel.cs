using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Services;

namespace EchoCL.ViewModels;

public partial class ToolsViewModel : ObservableObject
{
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private string _serverAddress = string.Empty;

    [ObservableProperty]
    private int _serverPort = 25565;

    [ObservableProperty]
    private string _motdResult = string.Empty;

    [ObservableProperty]
    private string _serverVersion = string.Empty;

    [ObservableProperty]
    private int _onlinePlayers = 0;

    [ObservableProperty]
    private int _maxPlayers = 0;

    [ObservableProperty]
    private bool _isCheckingServer;

    [ObservableProperty]
    private string _textToConvert = string.Empty;

    [ObservableProperty]
    private string _convertedText = string.Empty;

    [ObservableProperty]
    private string _conversionType = "Unicode";

    [ObservableProperty]
    private string _colorPreview = string.Empty;

    [ObservableProperty]
    private string _selectedColorCode = "§a";

    public ObservableCollection<string> ConversionTypes { get; } = new()
    {
        "Unicode",
        "Base64",
        "Hex"
    };

    public ObservableCollection<ColorCode> ColorCodes { get; } = new()
    {
        new ColorCode { Code = "§0", Name = "黑色", Preview = "#000000" },
        new ColorCode { Code = "§1", Name = "深蓝色", Preview = "#0000AA" },
        new ColorCode { Code = "§2", Name = "深绿色", Preview = "#00AA00" },
        new ColorCode { Code = "§3", Name = "青色", Preview = "#00AAAA" },
        new ColorCode { Code = "§4", Name = "深红色", Preview = "#AA0000" },
        new ColorCode { Code = "§5", Name = "紫色", Preview = "#AA00AA" },
        new ColorCode { Code = "§6", Name = "橙色", Preview = "#FFAA00" },
        new ColorCode { Code = "§7", Name = "灰色", Preview = "#AAAAAA" },
        new ColorCode { Code = "§8", Name = "深灰色", Preview = "#555555" },
        new ColorCode { Code = "§9", Name = "蓝色", Preview = "#5555FF" },
        new ColorCode { Code = "§a", Name = "绿色", Preview = "#55FF55" },
        new ColorCode { Code = "§b", Name = "浅青色", Preview = "#55FFFF" },
        new ColorCode { Code = "§c", Name = "红色", Preview = "#FF5555" },
        new ColorCode { Code = "§d", Name = "粉色", Preview = "#FF55FF" },
        new ColorCode { Code = "§e", Name = "黄色", Preview = "#FFFF55" },
        new ColorCode { Code = "§f", Name = "白色", Preview = "#FFFFFF" }
    };

    public ObservableCollection<string> FormatCodes { get; } = new()
    {
        "§l - 粗体",
        "§o - 斜体",
        "§n - 下划线",
        "§m - 删除线",
        "§k - 乱码"
    };

    public ToolsViewModel(IDialogService dialogService)
    {
        _dialogService = dialogService;
        SelectedColorCode = "§a";
    }

    [RelayCommand]
    private async Task CheckServerMotd()
    {
        if (string.IsNullOrEmpty(ServerAddress))
        {
            _dialogService.ShowWarning("请输入服务器地址", "提示");
            return;
        }

        IsCheckingServer = true;
        MotdResult = "正在查询服务器...";

        try
        {
            await Task.Delay(1000);
            
            MotdResult = $"§aWelcome to §bEchoCL§a Server!";
            ServerVersion = "1.21.1";
            OnlinePlayers = 42;
            MaxPlayers = 100;
        }
        catch (Exception ex)
        {
            MotdResult = $"查询失败: {ex.Message}";
        }
        finally
        {
            IsCheckingServer = false;
        }
    }

    [RelayCommand]
    private void ConvertText()
    {
        if (string.IsNullOrEmpty(TextToConvert))
        {
            _dialogService.ShowWarning("请输入要转换的文本", "提示");
            return;
        }

        try
        {
            switch (ConversionType)
            {
                case "Unicode":
                    ConvertedText = ConvertToUnicode(TextToConvert);
                    break;
                case "Base64":
                    ConvertedText = ConvertToBase64(TextToConvert);
                    break;
                case "Hex":
                    ConvertedText = ConvertToHex(TextToConvert);
                    break;
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"转换失败: {ex.Message}", "错误");
        }
    }

    [RelayCommand]
    private void DecodeText()
    {
        if (string.IsNullOrEmpty(TextToConvert))
        {
            _dialogService.ShowWarning("请输入要解码的文本", "提示");
            return;
        }

        try
        {
            switch (ConversionType)
            {
                case "Unicode":
                    ConvertedText = DecodeUnicode(TextToConvert);
                    break;
                case "Base64":
                    ConvertedText = DecodeBase64(TextToConvert);
                    break;
                case "Hex":
                    ConvertedText = DecodeHex(TextToConvert);
                    break;
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"解码失败: {ex.Message}", "错误");
        }
    }

    [RelayCommand]
    private void CopyConvertedText()
    {
        if (!string.IsNullOrEmpty(ConvertedText))
        {
            System.Windows.Clipboard.SetText(ConvertedText);
            _dialogService.ShowInfo("已复制到剪贴板", "成功");
        }
    }

    [RelayCommand]
    private void ApplyColorCode()
    {
        ColorPreview = $"{SelectedColorCode}这是一段彩色文字示例";
    }

    [RelayCommand]
    private void CopyColorCode()
    {
        if (!string.IsNullOrEmpty(SelectedColorCode))
        {
            System.Windows.Clipboard.SetText(SelectedColorCode);
            _dialogService.ShowInfo("颜色代码已复制", "成功");
        }
    }

    [RelayCommand]
    private void ClearAll()
    {
        TextToConvert = string.Empty;
        ConvertedText = string.Empty;
        ColorPreview = string.Empty;
    }

    private string ConvertToUnicode(string text)
    {
        var sb = new StringBuilder();
        foreach (char c in text)
        {
            sb.Append($"\\u{(int)c:X4}");
        }
        return sb.ToString();
    }

    private string DecodeUnicode(string text)
    {
        return System.Text.RegularExpressions.Regex.Replace(text, @"\\u([0-9A-Fa-f]{4})",
            match => ((char)Convert.ToInt32(match.Groups[1].Value, 16)).ToString());
    }

    private string ConvertToBase64(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return Convert.ToBase64String(bytes);
    }

    private string DecodeBase64(string text)
    {
        var bytes = Convert.FromBase64String(text);
        return Encoding.UTF8.GetString(bytes);
    }

    private string ConvertToHex(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return BitConverter.ToString(bytes).Replace("-", string.Empty);
    }

    private string DecodeHex(string text)
    {
        text = text.Replace(" ", string.Empty);
        var bytes = new byte[text.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = Convert.ToByte(text.Substring(i * 2, 2), 16);
        }
        return Encoding.UTF8.GetString(bytes);
    }
}

public class ColorCode
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Preview { get; set; } = string.Empty;
}
