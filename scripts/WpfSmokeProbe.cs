// Compiled into the unmodified fixture only during CI smoke verification.
internal static class WpfSmokeProbe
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
        _timer?.Stop();
        var report = global::System.Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT")
            ?? throw new global::System.InvalidOperationException("The smoke report path is required.");
        var window = global::System.Windows.Application.Current.MainWindow;
        try
        {
            var label = Find<global::System.Windows.Controls.TextBlock>(window);
            var button = Find<global::System.Windows.Controls.Button>(window);
            var before = label.Text;
            button.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            window.UpdateLayout();
            using var bitmap = new global::SkiaSharp.SKBitmap(480, 320);
            using var canvas = new global::SkiaSharp.SKCanvas(bitmap);
            canvas.Clear(global::SkiaSharp.SKColors.White);
            new global::RPF.Wpf.Skia.SkiaVisualRenderer().Render(window, canvas);
            using var image = global::SkiaSharp.SKImage.FromBitmap(bitmap);
            using var png = image.Encode(global::SkiaSharp.SKEncodedImageFormat.Png, 100);
            global::System.IO.File.WriteAllBytes(report + ".png", png.ToArray());
            global::System.IO.File.WriteAllText(report, $"before={before}\nafter={label.Text}\nwidth={window.ActualWidth}\nheight={window.ActualHeight}\n");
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
        if (root is T match)
        {
            return match;
        }

        for (var index = 0; index < global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = FindOrDefault<T>(global::System.Windows.Media.VisualTreeHelper.GetChild(root, index));
            if (child is not null)
            {
                return child;
            }
        }

        throw new global::System.InvalidOperationException("The fixture visual is missing: " + typeof(T).Name);
    }

    private static T? FindOrDefault<T>(global::System.Windows.DependencyObject root) where T : global::System.Windows.DependencyObject
    {
        if (root is T match)
        {
            return match;
        }

        for (var index = 0; index < global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = FindOrDefault<T>(global::System.Windows.Media.VisualTreeHelper.GetChild(root, index));
            if (child is not null)
            {
                return child;
            }
        }

        return null;
    }
}
