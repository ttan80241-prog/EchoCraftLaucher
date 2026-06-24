using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using EchoCL.ViewModels;

namespace EchoCL.UI.Pages;

public partial class DownloadCenterPage : Page
{
    private DownloadCenterViewModel? _viewModel;

    public DownloadCenterPage()
    {
        InitializeComponent();
        DragEnter += Page_DragEnter;
        DragOver += Page_DragOver;
        DragLeave += Page_DragLeave;
        DataContextChanged += DownloadCenterPage_DataContextChanged;
        Loaded += DownloadCenterPage_Loaded;
    }

    private void DownloadCenterPage_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateLoadingState();
    }

    private void DownloadCenterPage_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel != null)
        {
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
        }

        _viewModel = e.NewValue as DownloadCenterViewModel;

        if (_viewModel != null)
        {
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            UpdateLoadingState();
        }
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DownloadCenterViewModel.IsLoading))
        {
            UpdateLoadingState();
        }
    }

    private void UpdateLoadingState()
    {
        if (_viewModel?.IsLoading == true)
        {
            LoadingPanel.Visibility = Visibility.Visible;
            var storyboard = (Storyboard)FindResource("LoadingSpinAnimation");
            storyboard.Begin();
        }
        else
        {
            LoadingPanel.Visibility = Visibility.Collapsed;
            var storyboard = (Storyboard)FindResource("LoadingSpinAnimation");
            storyboard.Stop();
        }
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is DownloadCenterViewModel vm)
        {
            vm.SearchCommand.Execute(null);
        }
    }

    private void Page_DragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop)!;
            if (files.Length > 0 && IsModpackFile(files[0]))
            {
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
    }

    private void Page_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop)!;
            if (files.Length > 0 && IsModpackFile(files[0]))
            {
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }
    }

    private void Page_DragLeave(object sender, DragEventArgs e)
    {
    }

    private void Page_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop)!;
            if (files.Length > 0 && IsModpackFile(files[0]))
            {
                ImportModpack(files[0]);
            }
        }
    }

    private bool IsModpackFile(string filePath)
    {
        var ext = Path.GetExtension(filePath).ToLower();
        return ext == ".zip" || ext == ".mrpack" || ext == ".curseforge" ||
               ext == ".mmc-export" || ext == ".minecraft";
    }

    private void ImportModpack(string filePath)
    {
        if (DataContext is DownloadCenterViewModel vm)
        {
            MessageBox.Show($"检测到整合包：\n{filePath}\n\n即将开始导入...", "导入整合包",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
