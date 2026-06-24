using System.Windows;
using System.Windows.Controls;

namespace EchoCL.Services;

public interface IDialogService
{
    bool ShowConfirm(string message, string title = "提示");
    void ShowInfo(string message, string title = "信息");
    void ShowWarning(string message, string title = "警告");
    void ShowError(string message, string title = "错误");
    string? ShowInput(string message, string title = "输入", string defaultValue = "");
    string? OpenFileDialog(string filter = "所有文件|*.*", string title = "选择文件");
    string[]? OpenMultipleFiles(string filter = "所有文件|*.*", string title = "选择文件");
    string? SaveFileDialog(string filter = "所有文件|*.*", string title = "保存文件", string defaultExt = "");
    string? OpenFolderDialog(string title = "选择文件夹");
}

public class DialogService : IDialogService
{
    public bool ShowConfirm(string message, string title = "提示")
    {
        return MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
               == MessageBoxResult.Yes;
    }

    public void ShowInfo(string message, string title = "信息")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public void ShowWarning(string message, string title = "警告")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public void ShowError(string message, string title = "错误")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public string? ShowInput(string message, string title = "输入", string defaultValue = "")
    {
        var window = new Window
        {
            Title = title,
            Width = 400,
            Height = 200,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current.MainWindow,
            ResizeMode = ResizeMode.NoResize,
            Background = System.Windows.Media.Brushes.White
        };

        var grid = new Grid { Margin = new Thickness(20) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var textBlock = new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(textBlock, 0);
        grid.Children.Add(textBlock);

        var textBox = new TextBox
        {
            Text = defaultValue,
            Padding = new Thickness(8, 6, 8, 6),
            BorderBrush = System.Windows.Media.Brushes.LightGray,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 0, 12)
        };
        Grid.SetRow(textBox, 1);
        grid.Children.Add(textBox);

        var buttonPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var okButton = new Button
        {
            Content = "确定",
            Width = 80,
            Height = 32,
            Margin = new Thickness(0, 0, 8, 0),
            Background = System.Windows.Media.Brushes.DeepSkyBlue,
            Foreground = System.Windows.Media.Brushes.White,
            BorderThickness = new Thickness(0)
        };

        var cancelButton = new Button
        {
            Content = "取消",
            Width = 80,
            Height = 32,
            Background = System.Windows.Media.Brushes.White,
            BorderBrush = System.Windows.Media.Brushes.LightGray,
            BorderThickness = new Thickness(1)
        };

        okButton.Click += (_, _) => window.DialogResult = true;
        cancelButton.Click += (_, _) => window.DialogResult = false;

        buttonPanel.Children.Add(okButton);
        buttonPanel.Children.Add(cancelButton);
        Grid.SetRow(buttonPanel, 3);
        grid.Children.Add(buttonPanel);

        window.Content = grid;
        var result = window.ShowDialog();

        return result == true ? textBox.Text : null;
    }

    public string? OpenFileDialog(string filter = "所有文件|*.*", string title = "选择文件")
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = filter,
            Title = title
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string[]? OpenMultipleFiles(string filter = "所有文件|*.*", string title = "选择文件")
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = filter,
            Title = title,
            Multiselect = true
        };

        return dialog.ShowDialog() == true ? dialog.FileNames : null;
    }

    public string? SaveFileDialog(string filter = "所有文件|*.*", string title = "保存文件", string defaultExt = "")
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = filter,
            Title = title,
            DefaultExt = defaultExt
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? OpenFolderDialog(string title = "选择文件夹")
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = title
        };

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
}
