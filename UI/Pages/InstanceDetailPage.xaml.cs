using System.Windows;
using System.Windows.Controls;
using EchoCL.ViewModels;
using EchoCL.Helpers;

namespace EchoCL.UI.Pages;

public partial class InstanceDetailPage : Page
{
    public InstanceDetailPage()
    {
        InitializeComponent();
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (NavigationService != null && NavigationService.CanGoBack)
            NavigationService.GoBack();
    }

    private void JavaComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is InstanceDetailViewModel vm && e.AddedItems.Count > 0)
        {
            if (e.AddedItems[0] is JavaDisplayItem item)
            {
                vm.Instance!.JavaPath = item.Path;
            }
        }
    }
}
