using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CompatibilityControls;

public partial class MetricCard : UserControl
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(MetricCard), new FrameworkPropertyMetadata("Metric", OnPublicPropertyChanged));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(string), typeof(MetricCard), new FrameworkPropertyMetadata("0", OnPublicPropertyChanged));

    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(
        nameof(Unit), typeof(string), typeof(MetricCard), new FrameworkPropertyMetadata(string.Empty, OnPublicPropertyChanged));

    public static readonly DependencyProperty AccentProperty = DependencyProperty.Register(
        nameof(Accent), typeof(Brush), typeof(MetricCard), new FrameworkPropertyMetadata(Brushes.SteelBlue, OnPublicPropertyChanged));

    public MetricCard() => InitializeComponent();

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public Brush Accent
    {
        get => (Brush)GetValue(AccentProperty);
        set => SetValue(AccentProperty, value);
    }

    public int PublicPropertyChanges { get; private set; }

    public bool VerifyContract(string title, string value, string unit) =>
        MetricTitle.Text == title && MetricValue.Text == value && MetricUnit.Text == unit &&
        ReferenceEquals(FindName(nameof(MetricValue)), MetricValue) &&
        ReferenceEquals(MetricTitle.Foreground, Resources["CardForeground"]) &&
        ReferenceEquals(Frame.BorderBrush, Accent) && PublicPropertyChanges > 0;

    private static void OnPublicPropertyChanged(DependencyObject target, DependencyPropertyChangedEventArgs e) =>
        ((MetricCard)target).PublicPropertyChanges++;
}
