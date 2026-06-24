using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EchoCL.Services;
using EchoCL.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EchoCL.UI.Pages;

public partial class ToolListPage : Page
{
    public ToolListPage()
    {
        InitializeComponent();
    }

    private INavigationService Nav => App.Services.GetRequiredService<INavigationService>();

    private void ServerMOTD_Click(object sender, MouseButtonEventArgs e)
    {
        Nav.NavigateTo<ServerMOTDViewModel>();
    }

    private void LogViewer_Click(object sender, MouseButtonEventArgs e)
    {
        Nav.NavigateTo<LogViewerViewModel>();
    }

    private void CrashAnalyzer_Click(object sender, MouseButtonEventArgs e)
    {
        MessageBox.Show("崩溃分析工具开发中...", "提示");
    }

    private void SaveManager_Click(object sender, MouseButtonEventArgs e)
    {
        MessageBox.Show("存档管理工具开发中...", "提示");
    }
}
