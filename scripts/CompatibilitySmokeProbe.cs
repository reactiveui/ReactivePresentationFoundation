// Test-only instrumentation; the application and control sources are unchanged WPF.
internal static class CompatibilitySmokeProbe
{
    private static global::System.Windows.Threading.DispatcherTimer? _timer;

    [global::System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Initialize()
    {
        _timer = new(global::System.Windows.Threading.DispatcherPriority.Normal)
        {
            Interval = global::System.TimeSpan.FromMilliseconds(500),
        };
        _timer.Tick += Observe;
        _timer.Start();
    }

    private static void Observe(object? sender, global::System.EventArgs args)
    {
        var window = global::System.Windows.Application.Current.MainWindow;
        if (window is null || !window.IsLoaded) return;
        _timer?.Stop();
        var report = global::System.Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT")
            ?? throw new global::System.InvalidOperationException("The smoke report path is required.");
        try
        {
            window.UpdateLayout();
            var card = window.Content as global::CompatibilityControls.CompatibilityCard
                ?? throw new global::System.InvalidOperationException("The reusable control is missing.");
            var status = (global::System.Windows.Controls.TextBlock)(card.FindName("Status") ?? throw new global::System.InvalidOperationException("Missing Status"));
            var button = (global::System.Windows.Controls.Button)(card.FindName("Action") ?? throw new global::System.InvalidOperationException("Missing Action"));
            var heading = (global::System.Windows.Controls.Label)(card.FindName("Heading") ?? throw new global::System.InvalidOperationException("Missing Heading"));
            var choice = (global::System.Windows.Controls.CheckBox)(card.FindName("Choice") ?? throw new global::System.InvalidOperationException("Missing Choice"));
            var items = (global::System.Windows.Controls.ItemsControl)(card.FindName("RowsView") ?? throw new global::System.InvalidOperationException("Missing RowsView"));
            var before = status.Text;
            button.ApplyTemplate();
            var templateChildren = global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(button);
            var resource = card.FindResource("AccentBrush");
            var implicitStyle = heading.Style is not null;
            var previousBrush = status.Foreground;
            button.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            choice.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            // Native WPF's programmatic routed event does not invoke ToggleButton.OnClick.
            choice.IsChecked = true;
            card.Resources["DynamicBrush"] = new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Colors.Red);
            window.UpdateLayout();
            Capture(window, report);
            global::System.IO.File.WriteAllText(report,
                $"before={before}\nafter={status.Text}\nresource={(resource is global::System.Windows.Media.SolidColorBrush)}\nimplicit-style={implicitStyle}\nexplicit-style={button.Style is not null}\ntemplate={templateChildren > 0}\nitems={items.Items.Count}\nitem-titles={CountItemTitles(items)}\nchecked={choice.IsChecked}\ncheckbox-clicks={card.ChoiceClicks}\ndynamic-resource={(!global::System.Object.ReferenceEquals(previousBrush, status.Foreground))}\n");
        }
        catch (global::System.Exception error)
        {
            global::System.IO.File.WriteAllText(report, "error=" + error);
        }
        finally
        {
            window.Close();
        }
    }

    private static int CountItemTitles(global::System.Windows.DependencyObject root)
    {
        var count = root is global::System.Windows.Controls.TextBlock text && text.Text.EndsWith("reusable item", global::System.StringComparison.Ordinal) ? 1 : 0;
        for (var index = 0; index < global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            count += CountItemTitles(global::System.Windows.Media.VisualTreeHelper.GetChild(root, index));
        }

        return count;
    }

    private static void Capture(global::System.Windows.Window window, string report)
    {
#if RPF_PORTABLE_PROBE
        using var bitmap = new global::SkiaSharp.SKBitmap(480, 360);
        using var canvas = new global::SkiaSharp.SKCanvas(bitmap);
        canvas.Clear(global::SkiaSharp.SKColors.White);
        new global::RPF.Wpf.Skia.SkiaVisualRenderer().Render(window, canvas);
        using var image = global::SkiaSharp.SKImage.FromBitmap(bitmap);
        using var png = image.Encode(global::SkiaSharp.SKEncodedImageFormat.Png, 100);
        global::System.IO.File.WriteAllBytes(report + ".png", png.ToArray());
#else
        var visual = (global::System.Windows.FrameworkElement)window.Content;
        visual.Measure(new(480, 360));
        visual.Arrange(new(0, 0, 480, 360));
        visual.UpdateLayout();
        var bitmap = new global::System.Windows.Media.Imaging.RenderTargetBitmap(480, 360, 96, 96, global::System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new global::System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(global::System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using var stream = global::System.IO.File.Create(report + ".png");
        encoder.Save(stream);
#endif
    }
}
