using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using EchoCL.Models;
using EchoCL.Services;

namespace EchoCL.UI.Pages;

public partial class ResourceDetailPage : Page
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IAggregateSearchService _searchService;
    private ResourceItem? _resource;

    public ResourceDetailPage(INavigationService navigationService, IDialogService dialogService, IAggregateSearchService searchService)
    {
        InitializeComponent();
        _navigationService = navigationService;
        _dialogService = dialogService;
        _searchService = searchService;
        BackButton.Click += BackButton_Click;
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        _navigationService.GoBack();
    }

    public void LoadResource(ResourceItem resource)
    {
        _resource = resource;
        UpdateResourceInfo(resource);
        _ = LoadVersionsAsync(resource);
    }

    private void UpdateResourceInfo(ResourceItem resource)
    {
        ResourceName.Text = resource.Name;
        SourceTag.Text = resource.Source.ToString();
        AuthorText.Text = resource.Author;
        SummaryText.Text = resource.Summary;

        if (!string.IsNullOrEmpty(resource.IconUrl))
        {
            try
            {
                IconImage.Source = new ImageSourceConverter().ConvertFromString(resource.IconUrl) as ImageSource;
            }
            catch
            {
                IconImage.Source = null;
            }
        }

        LoadersPanel.Children.Clear();
        foreach (var loader in resource.Loaders)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(5, 2, 5, 2),
                Margin = new Thickness(0, 0, 6, 0)
            };
            border.Child = new TextBlock
            {
                Text = loader.ToString(),
                FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102))
            };
            LoadersPanel.Children.Add(border);
        }
    }

    private async System.Threading.Tasks.Task LoadVersionsAsync(ResourceItem resource)
    {
        StatusText.Text = "正在加载版本列表...";
        VersionsPanel.Children.Clear();

        try
        {
            var versions = await _searchService.GetVersionsAsync(resource);
            
            foreach (var version in versions.OrderByDescending(v => v.ReleaseDate))
            {
                VersionsPanel.Children.Add(CreateVersionCard(version));
            }

            StatusText.Text = versions.Count > 0 ? $"共 {versions.Count} 个版本" : "暂无版本";
        }
        catch (Exception ex)
        {
            StatusText.Text = "加载失败";
            _dialogService.ShowError($"加载版本列表失败：{ex.Message}", "错误");
        }
    }

    private UIElement CreateVersionCard(ResourceVersion version)
    {
        var card = new Border
        {
            Background = new SolidColorBrush(Colors.White),
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(0, 0, 0, 8),
            Padding = new Thickness(14),
            BorderBrush = new SolidColorBrush(Color.FromRgb(224, 224, 224)),
            BorderThickness = new Thickness(1)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });

        var leftPanel = new StackPanel();
        Grid.SetColumn(leftPanel, 0);

        var headerPanel = new StackPanel { Orientation = Orientation.Horizontal };
        headerPanel.Children.Add(new TextBlock
        {
            Text = version.Name,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Colors.Black)
        });

        foreach (var loader in version.Loaders)
        {
            var loaderBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(5, 1.5, 5, 1.5),
                Margin = new Thickness(8, 2, 4, 0)
            };
            loaderBorder.Child = new TextBlock
            {
                Text = loader.ToString(),
                FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102))
            };
            headerPanel.Children.Add(loaderBorder);
        }
        leftPanel.Children.Add(headerPanel);

        leftPanel.Children.Add(new TextBlock
        {
            Text = version.VersionNumber,
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102)),
            Margin = new Thickness(0, 3, 0, 0)
        });

        var gameVersionsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
        gameVersionsPanel.Children.Add(new TextBlock
        {
            Text = "Minecraft: ",
            FontSize = 10,
            Foreground = new SolidColorBrush(Color.FromRgb(153, 153, 153))
        });

        foreach (var gameVersion in version.GameVersions)
        {
            var versionBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(4, 1, 4, 1),
                Margin = new Thickness(2, 0, 2, 0)
            };
            versionBorder.Child = new TextBlock
            {
                Text = gameVersion,
                FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102))
            };
            gameVersionsPanel.Children.Add(versionBorder);
        }
        leftPanel.Children.Add(gameVersionsPanel);

        leftPanel.Children.Add(new TextBlock
        {
            Text = $"发布时间: {version.ReleaseDate:yyyy-MM-dd HH:mm}",
            FontSize = 10,
            Foreground = new SolidColorBrush(Color.FromRgb(153, 153, 153)),
            Margin = new Thickness(0, 3, 0, 0)
        });

        grid.Children.Add(leftPanel);

        var rightPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(rightPanel, 1);
        var downloadButton = new Button
        {
            Content = "下载",
            Height = 30,
            Padding = new Thickness(16, 0, 16, 0),
            FontSize = 12,
            Background = new SolidColorBrush(Color.FromRgb(66, 133, 244)),
            Foreground = new SolidColorBrush(Colors.White),
            BorderBrush = Brushes.Transparent,
            Cursor = Cursors.Hand
        };
        downloadButton.Style = (Style)FindResource("AccentButton") ?? new Style(typeof(Button));
        downloadButton.Click += async (s, e) => await DownloadVersionAsync(version);
        rightPanel.Children.Add(downloadButton);

        grid.Children.Add(rightPanel);

        card.Child = grid;
        return card;
    }

    private async System.Threading.Tasks.Task DownloadVersionAsync(ResourceVersion version)
    {
        if (_resource == null) return;

        var ext = Path.GetExtension(version.FileName);
        if (string.IsNullOrEmpty(ext))
            ext = ".jar";

        var savePath = _dialogService.SaveFileDialog($"文件|*{ext}|所有文件|*.*", "保存文件", version.FileName);
        if (string.IsNullOrEmpty(savePath))
            return;

        try
        {
            await _searchService.DownloadVersionAsync(version, savePath);
            _dialogService.ShowInfo($"{version.Name}\n\n已保存到：{savePath}", "下载完成");
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"下载失败：{ex.Message}", "错误");
        }
    }
}
