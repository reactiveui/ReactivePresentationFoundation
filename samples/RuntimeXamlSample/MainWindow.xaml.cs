using System.Windows;
using System.Windows.Controls;

namespace RuntimeXamlSample;

public partial class MainWindow : Window
{
    private const string RuntimeXaml = """
        <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                Padding="18"
                Background="#FFFFFF"
                BorderBrush="#4C51BF"
                BorderThickness="2"
                CornerRadius="8">
          <StackPanel Orientation="Vertical">
            <TextBlock Text="Portable runtime graph"
                       FontFamily="Arial"
                       FontSize="22"
                       FontWeight="SemiBold"
                       Foreground="#2D3748" />
            <TextBlock Text="Created from the standard WPF presentation namespace with implicit collection content and converter-backed values."
                       Margin="0,8,0,14"
                       TextWrapping="Wrap"
                       Foreground="#4A5568" />
            <ProgressBar Minimum="0" Maximum="100" Value="72" Height="18" />
            <CheckBox Content="Runtime Boolean state" IsChecked="True" Margin="0,14,0,10" />
            <Button Content="Runtime routed event" Padding="10,6" HorizontalAlignment="Left" />
          </StackPanel>
        </Border>
        """;

    private int _activationCount;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => LoadGraphs();

    private void OnReloadSource(object sender, RoutedEventArgs e) => LoadGraphs();

    private void OnRoundTripAgain(object sender, RoutedEventArgs e)
    {
        if (RoundTripHost.Content is not FrameworkElement)
        {
            LoadGraphs();
            return;
        }

        // Serialize a newly parsed, unattached graph. Serializing the element hosted by
        // RoundTripHost would expose its Parent relationship to generic XAML readers.
        var serialized = RuntimeXamlAdapter.Save(ParseGraph(SerializedXamlText.Text, wireEvents: false));
        var reparsed = ParseGraph(serialized);
        RoundTripHost.Content = reparsed;
        SerializedXamlText.Text = serialized;
        UpdateStatus(SourceHost.Content, reparsed, "Repeated round trip");
    }

    private void LoadGraphs()
    {
        var source = ParseGraph(RuntimeXaml);
        var serialized = RuntimeXamlAdapter.Save(ParseGraph(RuntimeXaml, wireEvents: false));
        var roundTrip = ParseGraph(serialized);

        SourceHost.Content = source;
        RoundTripHost.Content = roundTrip;
        SerializedXamlText.Text = serialized;
        UpdateStatus(source, roundTrip, "Source round trip");
    }

    private FrameworkElement ParseGraph(string xaml, bool wireEvents = true)
    {
        if (RuntimeXamlAdapter.Parse(xaml) is not FrameworkElement root)
        {
            throw new InvalidOperationException("Runtime XAML did not produce a FrameworkElement root.");
        }

        if (wireEvents)
        {
            WireRuntimeButton(root);
        }

        return root;
    }

    private void WireRuntimeButton(FrameworkElement root)
    {
        var panel = ((Border)root).Child as StackPanel;
        if (panel?.Children[^1] is Button button)
        {
            button.Click += OnRuntimeButtonClick;
        }
    }

    private void OnRuntimeButtonClick(object sender, RoutedEventArgs e)
    {
        _activationCount++;
        StatusText.Text = $"Runtime button routed successfully. Activations: {_activationCount}.";
    }

    private void UpdateStatus(object? source, object? roundTrip, string operation)
    {
        var sourceShape = Describe(source);
        var roundTripShape = Describe(roundTrip);
        var equivalent = sourceShape.IsExpected &&
            roundTripShape.IsExpected &&
            sourceShape.ComparisonKey == roundTripShape.ComparisonKey;
        StatusText.Text = equivalent
            ? $"{operation}: PASS | {sourceShape.Description}"
            : $"{operation}: FAIL | source={sourceShape.Description} | round-trip={roundTripShape.Description}";
    }

    private static (bool IsExpected, string ComparisonKey, string Description) Describe(object? value)
    {
        if (value is not Border { Child: StackPanel panel } border ||
            panel.Children.Count != 5 ||
            panel.Children[0] is not TextBlock title ||
            panel.Children[1] is not TextBlock description ||
            panel.Children[2] is not ProgressBar progress ||
            panel.Children[3] is not CheckBox checkBox ||
            panel.Children[4] is not Button button)
        {
            var actualType = value?.GetType().Name ?? "null";
            return (false, string.Empty, actualType);
        }

        var comparisonKey =
            $"padding={border.Padding}|background={border.Background}|border-brush={border.BorderBrush}|" +
            $"border-thickness={border.BorderThickness}|corner-radius={border.CornerRadius}|orientation={panel.Orientation}|" +
            $"title={title.Text}|title-font={title.FontFamily}|title-size={title.FontSize}|title-weight={title.FontWeight}|title-foreground={title.Foreground}|" +
            $"description={description.Text}|description-margin={description.Margin}|description-wrapping={description.TextWrapping}|description-foreground={description.Foreground}|" +
            $"progress-minimum={progress.Minimum}|progress-maximum={progress.Maximum}|progress-value={progress.Value}|progress-height={progress.Height}|" +
            $"check-content={checkBox.Content}|check-state={checkBox.IsChecked}|check-margin={checkBox.Margin}|" +
            $"button-content={button.Content}|button-padding={button.Padding}|button-alignment={button.HorizontalAlignment}";

        var summary = $"{border.GetType().Name}/{panel.Orientation}; children={panel.Children.Count}; " +
            $"title={title.Text}; font={title.FontFamily}; size={title.FontSize}; " +
            $"description-margin={description.Margin}; progress={progress.Value}; " +
            $"checked={checkBox.IsChecked}; action={button.Content}";

        return (true, comparisonKey, summary);
    }
}
