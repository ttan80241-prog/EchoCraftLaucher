using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using EchoCL.UI.Helpers;
using EchoCL.ViewModels;

namespace EchoCL.UI.Pages;

public partial class ServerMOTDPage : Page
{
    private ServerMOTDViewModel? _viewModel;

    public ServerMOTDPage()
    {
        InitializeComponent();
        DataContextChanged += ServerMOTDPage_DataContextChanged;
        Loaded += ServerMOTDPage_Loaded;
    }

    private void ServerMOTDPage_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateHistoryVisibility();
    }

    private void ServerMOTDPage_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel != null)
        {
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            if (_viewModel.HistoryServers != null)
                _viewModel.HistoryServers.CollectionChanged -= HistoryServers_CollectionChanged;
        }

        _viewModel = e.NewValue as ServerMOTDViewModel;

        if (_viewModel != null)
        {
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            if (_viewModel.HistoryServers != null)
                _viewModel.HistoryServers.CollectionChanged += HistoryServers_CollectionChanged;

            UpdateMotdDisplay();
            UpdateHistoryVisibility();
        }
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ServerMOTDViewModel.Motd))
        {
            UpdateMotdDisplay();
        }
        else if (e.PropertyName == nameof(ServerMOTDViewModel.Version))
        {
            VersionText.Text = _viewModel?.Version ?? string.Empty;
        }
        else if (e.PropertyName == nameof(ServerMOTDViewModel.OnlinePlayers))
        {
            OnlinePlayersText.Text = _viewModel?.OnlinePlayers.ToString() ?? "0";
        }
        else if (e.PropertyName == nameof(ServerMOTDViewModel.MaxPlayers))
        {
            MaxPlayersText.Text = _viewModel?.MaxPlayers.ToString() ?? "0";
        }
        else if (e.PropertyName == nameof(ServerMOTDViewModel.Latency))
        {
            LatencyText.Text = _viewModel?.Latency.ToString() ?? "0";
        }
        else if (e.PropertyName == nameof(ServerMOTDViewModel.ServerIcon))
        {
            ServerIconImage.Source = _viewModel?.ServerIcon;
        }
        else if (e.PropertyName == nameof(ServerMOTDViewModel.Motd) ||
                 e.PropertyName == nameof(ServerMOTDViewModel.Version))
        {
            UpdateResultVisibility();
        }
    }

    private void HistoryServers_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        UpdateHistoryVisibility();
    }

    private void UpdateMotdDisplay()
    {
        if (_viewModel == null || string.IsNullOrEmpty(_viewModel.Motd))
        {
            ResultPanel.Visibility = Visibility.Collapsed;
            return;
        }

        var isDark = true;
        var bg = System.Windows.Application.Current.Resources["ThemeBackground"];
        if (bg is System.Windows.Media.Brush brush && brush is System.Windows.Media.SolidColorBrush solidBrush)
        {
            var brightness = (solidBrush.Color.R * 299 + solidBrush.Color.G * 587 + solidBrush.Color.B * 114) / 1000;
            isDark = brightness < 128;
        }

        MotdHelper.RenderMotd(MotdTextBlock, _viewModel.Motd, isDark);
        VersionText.Text = _viewModel.Version ?? string.Empty;
        OnlinePlayersText.Text = _viewModel.OnlinePlayers.ToString();
        MaxPlayersText.Text = _viewModel.MaxPlayers.ToString();
        LatencyText.Text = _viewModel.Latency.ToString();
        ServerIconImage.Source = _viewModel.ServerIcon;

        UpdateResultVisibility();
    }

    private void UpdateResultVisibility()
    {
        ResultPanel.Visibility = !string.IsNullOrEmpty(_viewModel?.Motd) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateHistoryVisibility()
    {
        if (_viewModel?.HistoryServers is ObservableCollection<string> collection)
        {
            var hasItems = collection.Count > 0;
            HistoryItemsControl.Visibility = hasItems ? Visibility.Visible : Visibility.Collapsed;
            EmptyHistoryText.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (NavigationService != null && NavigationService.CanGoBack)
            NavigationService.GoBack();
    }
}
