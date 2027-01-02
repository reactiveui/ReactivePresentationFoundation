// Test-only probe compiled into the unchanged fixture for native Windows WPF verification.
internal static class WindowsWpfSmokeProbe
{
    private static global::System.Windows.Threading.DispatcherTimer? _timer;

    [global::System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Initialize()
    {
        // Session 0 has a desktop but no display device, and WPF then skips rendering, so RenderTargetBitmap stays empty.
        global::System.AppContext.SetSwitch("Switch.System.Windows.Media.ShouldRenderEvenWhenNoDisplayDevicesAreAvailable", true);
        _timer = new(global::System.Windows.Threading.DispatcherPriority.Normal)
        {
            Interval = global::System.TimeSpan.FromMilliseconds(500),
        };
        _timer.Tick += Observe;
        _timer.Start();
    }

    private static void Observe(object? sender, global::System.EventArgs args)
    {
        _timer?.Stop();
        var window = global::System.Windows.Application.Current.MainWindow;
        if (!window.IsLoaded)
        {
            window.Loaded += Loaded;
            return;
        }

        ObserveLoadedWindow(window);
    }

    private static void Loaded(object sender, global::System.Windows.RoutedEventArgs args)
    {
        var window = (global::System.Windows.Window)sender;
        window.Loaded -= Loaded;
        ObserveLoadedWindow(window);
    }

    private static void ObserveLoadedWindow(global::System.Windows.Window window)
    {
        var report = global::System.Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT")
            ?? throw new global::System.InvalidOperationException("The smoke report path is required.");
        try
        {
            window.ApplyTemplate();
            window.UpdateLayout();
            var visual = (global::System.Windows.FrameworkElement)window.Content;
            var label = Find<global::System.Windows.Controls.TextBlock>(visual);
            var button = Find<global::System.Windows.Controls.Button>(visual);
            var before = label.Text;
            button.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            window.UpdateLayout();
            visual.Measure(new(480, 320));
            visual.Arrange(new(0, 0, 480, 320));
            visual.UpdateLayout();
            var bitmap = new global::System.Windows.Media.Imaging.RenderTargetBitmap(480, 320, 96, 96, global::System.Windows.Media.PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new global::System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(global::System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using (var stream = global::System.IO.File.Create(report + ".png"))
            {
                encoder.Save(stream);
            }

            global::System.IO.File.WriteAllText(report, $"before={before}\nafter={label.Text}\nbackend=WindowsWpf\n");
        }
        catch (global::System.Exception error)
        {
            global::System.IO.File.WriteAllText(report, "error=" + error);
        }
        finally
        {
            var exitCode = global::System.Environment.GetEnvironmentVariable("RPF_SMOKE_EXIT_CODE");
            if (global::System.Int32.TryParse(exitCode, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture, out var code))
            {
                global::System.Windows.Application.Current.Shutdown(code);
            }
            else
            {
                window.Close();
            }
        }
    }

    private static T Find<T>(global::System.Windows.DependencyObject root) where T : global::System.Windows.DependencyObject
    {
        return FindOrDefault<T>(root) ?? throw new global::System.InvalidOperationException("Missing fixture visual: " + typeof(T).Name);
    }

    private static T? FindOrDefault<T>(global::System.Windows.DependencyObject root) where T : global::System.Windows.DependencyObject
    {
        if (root is T match) return match;
        for (var index = 0; index < global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = FindOrDefault<T>(global::System.Windows.Media.VisualTreeHelper.GetChild(root, index));
            if (child is not null) return child;
        }

        return null;
    }
}
