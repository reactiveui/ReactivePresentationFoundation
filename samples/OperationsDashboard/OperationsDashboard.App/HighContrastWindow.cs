using System.ComponentModel;

namespace OperationsDashboard.App;

/// <summary>Displays the current contrast setting and live system color resources.</summary>
public sealed class HighContrastWindow : Window
{
    private readonly TextBlock _status = new() { Margin = new Thickness(0, 12, 0, 12) };
    private bool _subscribed;

    /// <summary>Initializes the system contrast preview.</summary>
    public HighContrastWindow()
    {
        Title = "Nexus Operations · high contrast";
        Width = 620;
        Height = 760;
        SetResourceReference(BackgroundProperty, SystemColors.WindowBrushKey);
        SetResourceReference(ForegroundProperty, SystemColors.WindowTextBrushKey);

        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = "System contrast", FontSize = 24 });
        panel.Children.Add(_status);
        panel.Children.Add(new TextBlock
        {
            Text = "Change contrast in your operating system settings to see the current value here. Refresh reads the current setting again.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16),
        });
        panel.Children.Add(new TextBlock
        {
            Text = "The preview uses the framework's system-color resources; desktop palette support varies by platform.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16),
        });

        var previewText = new TextBlock
        {
            Text = "SystemColors.WindowTextBrush on SystemColors.WindowBrush",
            TextWrapping = TextWrapping.Wrap,
        };
        previewText.SetResourceReference(TextBlock.ForegroundProperty, SystemColors.WindowTextBrushKey);
        var preview = new Border
        {
            Child = previewText,
            Padding = new Thickness(20),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 0, 16),
        };
        preview.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        preview.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowTextBrushKey);
        panel.Children.Add(preview);

        panel.Children.Add(CreatePreview(
            "SystemColors.HighlightTextBrush on SystemColors.HighlightBrush",
            SystemColors.HighlightBrushKey,
            SystemColors.HighlightTextBrushKey));
        panel.Children.Add(CreatePreview(
            "SystemColors.ControlTextBrush on SystemColors.ControlBrush",
            SystemColors.ControlBrushKey,
            SystemColors.ControlTextBrushKey));
        panel.Children.Add(CreateBorderPreview("Active window border", SystemColors.ActiveBorderBrushKey));
        panel.Children.Add(CreateBorderPreview("Inactive window border", SystemColors.InactiveBorderBrushKey));

        var refresh = new Button
        {
            Content = "Refresh contrast status",
            Padding = new Thickness(12, 6, 12, 6),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        refresh.Click += RefreshClicked;
        panel.Children.Add(refresh);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

        Loaded += WindowLoaded;
        Unloaded += WindowUnloaded;
        Closed += WindowClosed;
        RefreshStatus();
    }

    private void RefreshClicked(object sender, RoutedEventArgs e) => RefreshStatus();

    private void WindowLoaded(object sender, RoutedEventArgs e)
    {
        if (!_subscribed)
        {
            SystemParameters.StaticPropertyChanged += SystemParameterChanged;
            _subscribed = true;
        }

        RefreshStatus();
    }

    private void WindowUnloaded(object sender, RoutedEventArgs e) => Unsubscribe();

    private void WindowClosed(object? sender, EventArgs e) => Unsubscribe();

    private void Unsubscribe()
    {
        if (_subscribed)
        {
            SystemParameters.StaticPropertyChanged -= SystemParameterChanged;
            _subscribed = false;
        }
    }

    private void SystemParameterChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(SystemParameters.HighContrast))
        {
            _ = Dispatcher.BeginInvoke((Action)RefreshWhileLoaded);
        }
    }

    private void RefreshWhileLoaded()
    {
        if (_subscribed)
        {
            RefreshStatus();
        }
    }

    private void RefreshStatus() => _status.Text = $"SystemParameters.HighContrast: {SystemParameters.HighContrast}";

    private static Border CreatePreview(string caption, ResourceKey background, ResourceKey foreground)
    {
        var text = new TextBlock { Text = caption, TextWrapping = TextWrapping.Wrap };
        text.SetResourceReference(TextBlock.ForegroundProperty, foreground);
        var border = new Border { Child = text, Padding = new Thickness(20), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 16) };
        border.SetResourceReference(Border.BackgroundProperty, background);
        border.SetResourceReference(Border.BorderBrushProperty, foreground);
        return border;
    }

    private static Border CreateBorderPreview(string caption, ResourceKey borderBrush)
    {
        var border = CreatePreview(caption, SystemColors.WindowBrushKey, SystemColors.WindowTextBrushKey);
        border.BorderThickness = new Thickness(4);
        border.SetResourceReference(Border.BorderBrushProperty, borderBrush);
        return border;
    }
}
