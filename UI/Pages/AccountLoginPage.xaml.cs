using System.Windows;
using System.Windows.Controls;

namespace EchoCL.UI.Pages;

public partial class AccountLoginPage : Page
{
    public AccountLoginPage()
    {
        InitializeComponent();
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (NavigationService != null && NavigationService.CanGoBack)
            NavigationService.GoBack();
    }
}
