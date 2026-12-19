using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace KenoraCast.UI;
public sealed partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; }
    public MainWindow(MainViewModel viewModel) { ViewModel = viewModel; InitializeComponent(); }
}

public sealed class MetricTile : Control
{
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(MetricTile), new PropertyMetadata(string.Empty));
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(string), typeof(MetricTile), new PropertyMetadata(string.Empty));
    public MetricTile() { DefaultStyleKey = typeof(MetricTile); }
}
