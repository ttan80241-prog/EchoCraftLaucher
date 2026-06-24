using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace EchoCL.UI.Controls;

public partial class PathSettingControl : UserControl
{
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(PathSettingControl),
            new PropertyMetadata(string.Empty, OnLabelChanged));

    public static readonly DependencyProperty PathProperty =
        DependencyProperty.Register(nameof(Path), typeof(string), typeof(PathSettingControl),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPathChanged));

    public static readonly DependencyProperty ChooseCommandProperty =
        DependencyProperty.Register(nameof(ChooseCommand), typeof(ICommand), typeof(PathSettingControl));

    public static readonly DependencyProperty ChooseParameterProperty =
        DependencyProperty.Register(nameof(ChooseParameter), typeof(object), typeof(PathSettingControl));

    public static readonly DependencyProperty OpenCommandProperty =
        DependencyProperty.Register(nameof(OpenCommand), typeof(ICommand), typeof(PathSettingControl));

    public static readonly DependencyProperty OpenParameterProperty =
        DependencyProperty.Register(nameof(OpenParameter), typeof(object), typeof(PathSettingControl));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public new string Path
    {
        get => (string)GetValue(PathProperty);
        set => SetValue(PathProperty, value);
    }

    public ICommand ChooseCommand
    {
        get => (ICommand)GetValue(ChooseCommandProperty);
        set => SetValue(ChooseCommandProperty, value);
    }

    public object ChooseParameter
    {
        get => GetValue(ChooseParameterProperty);
        set => SetValue(ChooseParameterProperty, value);
    }

    public ICommand OpenCommand
    {
        get => (ICommand)GetValue(OpenCommandProperty);
        set => SetValue(OpenCommandProperty, value);
    }

    public object OpenParameter
    {
        get => GetValue(OpenParameterProperty);
        set => SetValue(OpenParameterProperty, value);
    }

    public PathSettingControl()
    {
        InitializeComponent();
    }

    private static void OnLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PathSettingControl ctrl)
        {
            ctrl.LabelText.Text = e.NewValue?.ToString() ?? string.Empty;
        }
    }

    private static void OnPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PathSettingControl ctrl)
        {
            ctrl.PathTextBox.Text = e.NewValue?.ToString() ?? string.Empty;
        }
    }

    private void ChooseBtn_Click(object sender, RoutedEventArgs e)
    {
        if (ChooseCommand != null && ChooseCommand.CanExecute(ChooseParameter))
        {
            ChooseCommand.Execute(ChooseParameter);
        }
    }

    private void OpenBtn_Click(object sender, RoutedEventArgs e)
    {
        if (OpenCommand != null && OpenCommand.CanExecute(OpenParameter))
        {
            OpenCommand.Execute(OpenParameter);
        }
    }
}
