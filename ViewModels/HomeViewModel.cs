using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EchoCL.Configs;
using EchoCL.Helpers;
using EchoCL.Models.Instance;
using EchoCL.Models.Launch;
using EchoCL.Services;
using EchoCL.Services.Interfaces;

namespace EchoCL.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IHttpClientService _httpClientService;
    private readonly IGameLauncherService _gameLauncherService;
    private readonly IDatabaseService _databaseService;
    private readonly ConfigManager _configManager;

    [ObservableProperty]
    private bool _isLoadingNews;

    [ObservableProperty]
    private string _newsStatus = "加载中...";

    [ObservableProperty]
    private string _selectedVersion = string.Empty;

    [ObservableProperty]
    private string _javaPath = string.Empty;

    [ObservableProperty]
    private bool _isLaunching;

    [ObservableProperty]
    private string _statusText = "就绪";

    public ObservableCollection<NewsItem> NewsItems { get; } = new();
    public ObservableCollection<string> LocalVersions { get; } = new();
    public ObservableCollection<string> RecentAccounts { get; } = new();

    public HomeViewModel(INavigationService navigationService, IDialogService dialogService, 
                        IHttpClientService httpClientService, IGameLauncherService gameLauncherService,
                        IDatabaseService databaseService, ConfigManager configManager)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _httpClientService = httpClientService;
        _gameLauncherService = gameLauncherService;
        _databaseService = databaseService;
        _configManager = configManager;

        _gameLauncherService.LogOutput += OnLogOutput;
        _gameLauncherService.ErrorOutput += OnErrorOutput;
        _gameLauncherService.GameExited += OnGameExited;

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await LoadMinecraftNewsAsync();
        LoadLocalVersions();
        DetectJavaPath();
        await LoadRecentAccounts();
    }

    private async Task LoadMinecraftNewsAsync()
    {
        IsLoadingNews = true;
        NewsStatus = "加载中...";

        try
        {
            var newsUrl = "https://launchercontent.mojang.com/news.json";
            var response = await _httpClientService.GetAsync(newsUrl);

            if (!response.IsSuccessStatusCode)
            {
                NewsStatus = "网络错误：无法获取新闻";
                return;
            }

            var content = await response.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(content);
            var entries = new List<NewsItem>();

            if (doc.RootElement.TryGetProperty("entries", out var entriesArray))
            {
                foreach (var item in entriesArray.EnumerateArray())
                {
                    var title = item.GetPropertyOrDefault("title")?.GetString() ?? string.Empty;
                    var category = item.GetPropertyOrDefault("category")?.GetString() ?? string.Empty;
                    var dateRaw = item.GetPropertyOrDefault("date")?.GetString() ?? string.Empty;
                    var text = item.GetPropertyOrDefault("text")?.GetString() ?? string.Empty;
                    var readMoreUrl = item.GetPropertyOrDefault("readMoreUrl")?.GetString() ?? string.Empty;

                    var dateText = string.Empty;
                    if (DateTime.TryParse(dateRaw, out var dt))
                        dateText = dt.ToString("yyyy-MM-dd");

                    entries.Add(new NewsItem
                    {
                        Title = title,
                        Category = category,
                        DateText = dateText,
                        Description = StripHtml(text),
                        Url = string.IsNullOrEmpty(readMoreUrl)
                            ? "https://www.minecraft.net/article"
                            : readMoreUrl!
                    });

                    if (entries.Count >= 15) break;
                }
            }

            await DispatcherHelper.RunOnUiAsync(() =>
            {
                NewsItems.Clear();
                foreach (var entry in entries) NewsItems.Add(entry);
                NewsStatus = entries.Count == 0 ? "暂无新闻" : string.Empty;
            });
        }
        catch (HttpRequestException hrex)
        {
            NewsStatus = "网络错误：无法获取新闻";
            StatusText = $"新闻加载失败：{hrex.Message}";
        }
        catch (Exception ex)
        {
            NewsStatus = "加载失败：点击刷新重试";
            StatusText = $"新闻加载异常：{ex.Message}";
        }
        finally
        {
            IsLoadingNews = false;
        }
    }

    private async Task LoadRecentAccounts()
    {
        try
        {
            var accounts = await _databaseService.GetAllAccountsAsync();
            foreach (var account in accounts.Take(5))
            {
                RecentAccounts.Add(account.Name);
            }
        }
        catch
        {
        }
    }

    private static string StripHtml(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var text = raw
            .Replace("<br>", "\n", StringComparison.OrdinalIgnoreCase)
            .Replace("<br/>", "\n", StringComparison.OrdinalIgnoreCase)
            .Replace("<br />", "\n", StringComparison.OrdinalIgnoreCase)
            .Replace("</p>", "\n\n", StringComparison.OrdinalIgnoreCase);

        var result = new System.Text.StringBuilder(capacity: text.Length);
        bool insideTag = false;
        foreach (var ch in text)
        {
            switch (ch)
            {
                case '<': insideTag = true; continue;
                case '>': insideTag = false; continue;
            }
            if (!insideTag) result.Append(ch);
        }

        var decoded = System.Net.WebUtility.HtmlDecode(result.ToString());
        var lines = decoded!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" ", lines.Select(l => l.Trim()).Where(l => l.Length > 0));
    }

    private void LoadLocalVersions()
    {
        LocalVersions.Clear();
        var mcPath = Path.Combine(_configManager.Current.GameRootPath, "versions");

        if (Directory.Exists(mcPath))
        {
            foreach (var dir in Directory.GetDirectories(mcPath))
            {
                var id = Path.GetFileName(dir);
                var jsonPath = Path.Combine(dir, $"{id}.json");
                if (File.Exists(jsonPath))
                    LocalVersions.Add(id);
            }
        }

        if (LocalVersions.Count > 0)
            SelectedVersion = LocalVersions[0];
    }

    private void DetectJavaPath()
    {
        var javas = JavaDetector.ScanJavaInstallations();
        if (javas.Count > 0)
        {
            JavaPath = javas[0].Path;
            StatusText = $"已检测到 Java {javas[0].Version}";
        }
        else
        {
            StatusText = "未检测到 Java";
        }
    }

    [RelayCommand]
    private async Task RefreshNews()
    {
        await LoadMinecraftNewsAsync();
    }

    [RelayCommand]
    private void BrowseJava()
    {
        var path = _dialogService.OpenFileDialog(
            "Java 可执行文件|java.exe;javaw.exe|所有可执行文件|*.exe",
            "选择 Java 可执行文件");
        if (!string.IsNullOrEmpty(path))
        {
            JavaPath = path;
            StatusText = $"Java 路径：{path}";
        }
    }

    [RelayCommand]
    private async Task LaunchGame()
    {
        if (string.IsNullOrEmpty(SelectedVersion))
        {
            _dialogService.ShowWarning("请先选择一个版本！", "提示");
            return;
        }

        if (string.IsNullOrEmpty(JavaPath) || !File.Exists(JavaPath))
        {
            var continueLaunch = _dialogService.ShowConfirm(
                "Java 路径无效或为空，是否继续尝试启动？",
                "Java 路径提示");
            if (!continueLaunch) return;
        }

        IsLaunching = true;
        StatusText = $"正在启动 {SelectedVersion}...";

        try
        {
            var instance = new GameInstance
            {
                Id = "temp",
                Name = "QuickLaunch",
                VersionId = SelectedVersion,
                GameDir = _configManager.Current.GameRootPath,
                JavaPath = JavaPath
            };

            var settings = new LaunchSettings
            {
                JavaPath = JavaPath,
                MinMemory = 2048,
                MaxMemory = 4096,
                PlayerName = "Player",
                PlayerUuid = "00000000-0000-0000-0000-000000000000",
                AccessToken = "0",
                UserType = "offline",
                WindowWidth = 854,
                WindowHeight = 480,
                LauncherName = "EchoCL",
                LauncherVersion = "1.0.0",
                GcType = "G1GC"
            };

            var result = await _gameLauncherService.LaunchGameAsync(instance, settings);
            if (result != null)
            {
                StatusText = $"游戏已启动 (PID: {result.ProcessId})";
            }
            else
            {
                StatusText = "启动失败";
            }
        }
        catch (Exception ex)
        {
            StatusText = $"启动失败：{ex.Message}";
            _dialogService.ShowError($"启动 Minecraft 失败：\n{ex.Message}", "错误");
        }
        finally
        {
            IsLaunching = false;
        }
    }

    private void OnLogOutput(string message)
    {
        DispatcherHelper.RunOnUiSync(() =>
        {
            StatusText = message;
        });
    }

    private void OnErrorOutput(string message)
    {
        DispatcherHelper.RunOnUiSync(() =>
        {
            StatusText = $"错误: {message}";
        });
    }

    private void OnGameExited(int exitCode)
    {
        DispatcherHelper.RunOnUiSync(() =>
        {
            StatusText = exitCode == 0 ? "游戏已正常退出" : $"游戏异常退出 (代码: {exitCode})";
        });
    }

    [RelayCommand]
    private void OpenNewsUrl(string? url)
    {
        if (string.IsNullOrEmpty(url)) return;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url)
            { UseShellExecute = true });
        }
        catch
        {
            _dialogService.ShowError("无法打开浏览器", "错误");
        }
    }

    [RelayCommand]
    private void GoToInstanceManager()
    {
        _navigationService.NavigateTo<InstanceListViewModel>();
    }

    [RelayCommand]
    private void GoToAccountManager()
    {
        _navigationService.NavigateTo<AccountListViewModel>();
    }
}

public class NewsItem
{
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string DateText { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string CategoryAndDate =>
        string.IsNullOrEmpty(Category)
            ? DateText
            : string.IsNullOrEmpty(DateText)
                ? Category
                : $"{Category} · {DateText}";
}

internal static class JsonExtensions
{
    public static JsonElement? GetPropertyOrDefault(this JsonElement element, string propertyName)
    {
        if (element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(propertyName, out var value))
            return value;
        return null;
    }
}
