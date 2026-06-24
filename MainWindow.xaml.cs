using System.Windows;
using System.Windows.Input;
using EchoCL.Services;
using EchoCL.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EchoCL;

public partial class MainWindow : Window
{
    private INavigationService? _navigationService;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _navigationService = App.Services.GetRequiredService<INavigationService>();
    }

    private void ResetNavButtons()
    {
        NavHome.IsChecked = false;
        NavInstances.IsChecked = false;
        NavMods.IsChecked = false;
        NavDownload.IsChecked = false;
        NavTools.IsChecked = false;
        NavSettings.IsChecked = false;
    }

    private void HomeButton_Click(object sender, RoutedEventArgs e)
    {
        ResetNavButtons();
        NavHome.IsChecked = true;
        _navigationService?.NavigateTo<HomeViewModel>();
    }

    private void InstanceButton_Click(object sender, RoutedEventArgs e)
    {
        ResetNavButtons();
        NavInstances.IsChecked = true;
        _navigationService?.NavigateTo<InstanceListViewModel>();
    }

    private void ModCenterButton_Click(object sender, RoutedEventArgs e)
    {
        ResetNavButtons();
        NavMods.IsChecked = true;
        _navigationService?.NavigateTo<ModManagerViewModel>();
    }

    private void DownloadCenterButton_Click(object sender, RoutedEventArgs e)
    {
        ResetNavButtons();
        NavDownload.IsChecked = true;
        _navigationService?.NavigateTo<DownloadCenterViewModel>();
    }

    private void ToolsButton_Click(object sender, RoutedEventArgs e)
    {
        ResetNavButtons();
        NavTools.IsChecked = true;
        _navigationService?.NavigateTo<ToolListViewModel>();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        ResetNavButtons();
        NavSettings.IsChecked = true;
        _navigationService?.NavigateTo<PersonalizationViewModel>();
    }

    private void AccountPanel_Click(object sender, MouseButtonEventArgs e)
    {
        _navigationService?.NavigateTo<AccountListViewModel>();
    }

    private void DownloadBar_Click(object sender, MouseButtonEventArgs e)
    {
        _navigationService?.NavigateTo<DownloadManagerViewModel>();
    }

    private void DownloadManagerButton_Click(object sender, RoutedEventArgs e)
    {
        _navigationService?.NavigateTo<DownloadManagerViewModel>();
    }

    public void SetDownloadProgress(double progress, string status)
    {
        if (ProgressContainer.ActualWidth > 0)
        {
            ProgressBar.Width = progress * ProgressContainer.ActualWidth;
        }
        DownloadStatusText.Text = status;
    }

    private void NavDownload_Checked(object sender, RoutedEventArgs e)
    {

    }
}
