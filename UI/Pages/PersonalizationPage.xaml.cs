using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EchoCL.ViewModels;

namespace EchoCL.UI.Pages;

public partial class PersonalizationPage : Page
{
    public PersonalizationPage()
    {
        InitializeComponent();
        DataContextChanged += PersonalizationPage_DataContextChanged;
    }

    private void PersonalizationPage_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            vm.PropertyChanged += Vm_PropertyChanged;
            UpdateDisplayValues(vm);
        }
    }

    private void Vm_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            if (e.PropertyName == nameof(PersonalizationViewModel.SelectedTheme) ||
                e.PropertyName == nameof(PersonalizationViewModel.BackgroundImage) ||
                e.PropertyName == nameof(PersonalizationViewModel.BackgroundOpacity) ||
                e.PropertyName == nameof(PersonalizationViewModel.FontFamily) ||
                e.PropertyName == nameof(PersonalizationViewModel.FontSize))
            {
                UpdateDisplayValues(vm);
            }
        }
    }

    private void UpdateDisplayValues(PersonalizationViewModel vm)
    {
        try
        {
            CurrentThemeText.Text = $"当前主题：{vm.SelectedTheme}";
            BgImageText.Text = string.IsNullOrEmpty(vm.BackgroundImage) ? "未设置背景" : vm.BackgroundImage;
            OpacityText.Text = $"{(int)(vm.BackgroundOpacity * 100)}%";
            FontSizeText.Text = $"{vm.FontSize}px";
            
            PreviewText.FontFamily = new FontFamily(vm.FontFamily);
            PreviewText.FontSize = vm.FontSize;
        }
        catch
        {
        }
    }

    private void ThemeLight_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            vm.SelectedTheme = "Light";
        }
    }

    private void ThemeDark_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            vm.SelectedTheme = "Dark";
        }
    }

    private void ThemeBlue_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            vm.SelectedTheme = "Blue";
        }
    }

    private void ThemePurple_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            vm.SelectedTheme = "Purple";
        }
    }

    private void ThemeGreen_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            vm.SelectedTheme = "Green";
        }
    }

    private void ThemeRed_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            vm.SelectedTheme = "Red";
        }
    }

    private void ThemeOrange_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            vm.SelectedTheme = "Orange";
        }
    }

    private void ThemePink_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            vm.SelectedTheme = "Pink";
        }
    }

    private void ThemeTeal_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is PersonalizationViewModel vm)
        {
            vm.SelectedTheme = "Teal";
        }
    }
}
