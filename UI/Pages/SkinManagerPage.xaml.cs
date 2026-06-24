using System.Windows;
using System.Windows.Controls;

namespace EchoCL.UI.Pages;

public partial class SkinManagerPage : Page
{
    public SkinManagerPage()
    {
        InitializeComponent();
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (NavigationService != null && NavigationService.CanGoBack)
            NavigationService.GoBack();
    }
}
