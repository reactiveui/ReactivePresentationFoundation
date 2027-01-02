// Test-only instrumentation; the application and control sources are unchanged WPF.
internal static class CompatibilitySmokeProbe
{
    private static global::System.Windows.Threading.DispatcherTimer? _timer;

    [global::System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Initialize()
    {
#if !RPF_PORTABLE
        // Session 0 has a desktop but no display device, and WPF then skips rendering, so RenderTargetBitmap stays empty.
        global::System.AppContext.SetSwitch("Switch.System.Windows.Media.ShouldRenderEvenWhenNoDisplayDevicesAreAvailable", true);
#endif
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
            var card = window.FindName("Card") as global::CompatibilityControls.CompatibilityCard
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
            var panelReport = ObservePanels(window);
            panelReport += ObserveUniformGrid(window);
            Capture(window, report);
            global::System.IO.File.WriteAllText(report,
                $"before={before}\nafter={status.Text}\nresource={(resource is global::System.Windows.Media.SolidColorBrush)}\nimplicit-style={implicitStyle}\nexplicit-style={button.Style is not null}\ntemplate={templateChildren > 0}\nitems={items.Items.Count}\nitem-titles={CountItemTitles(items)}\nchecked={choice.IsChecked}\ncheckbox-clicks={card.ChoiceClicks}\ndynamic-resource={(!global::System.Object.ReferenceEquals(previousBrush, status.Foreground))}\n{panelReport}");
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

    private static bool Near(double actual, double expected) => global::System.Math.Abs(actual - expected) < 0.01;

    private static string ObserveUniformGrid(global::System.Windows.Window window)
    {
        var grid = (global::System.Windows.Controls.Primitives.UniformGrid)(window.FindName("UniformSample") ?? throw new global::System.InvalidOperationException("Missing UniformSample"));
        var first = (global::System.Windows.FrameworkElement)(window.FindName("UniformFirst") ?? throw new global::System.InvalidOperationException("Missing UniformFirst"));
        var last = (global::System.Windows.FrameworkElement)(window.FindName("UniformLast") ?? throw new global::System.InvalidOperationException("Missing UniformLast"));
        var firstPoint = Position(first, grid);
        var lastPoint = Position(last, grid);
        var valid = grid.Rows == 2 && grid.Columns == 3 && grid.FirstColumn == 1 && grid.Children.Count == 5 &&
            Near(firstPoint.X, 80) && Near(firstPoint.Y, 0) && Near(first.ActualWidth, 80) && Near(first.ActualHeight, 20) &&
            Near(lastPoint.X, 160) && Near(lastPoint.Y, 20);
        return $"uniform-grid={valid}\n";
    }

    private static string ObservePanels(global::System.Windows.Window window)
    {
        var canvas = (global::System.Windows.Controls.Canvas)(window.FindName("CanvasSample") ?? throw new global::System.InvalidOperationException("Missing CanvasSample"));
        var first = (global::System.Windows.Controls.Border)(window.FindName("CanvasLeftTop") ?? throw new global::System.InvalidOperationException("Missing CanvasLeftTop"));
        var second = (global::System.Windows.Controls.Border)(window.FindName("CanvasRightBottom") ?? throw new global::System.InvalidOperationException("Missing CanvasRightBottom"));
        var dock = (global::System.Windows.Controls.DockPanel)(window.FindName("DockSample") ?? throw new global::System.InvalidOperationException("Missing DockSample"));
        var fill = (global::System.Windows.Controls.Border)(window.FindName("DockFill") ?? throw new global::System.InvalidOperationException("Missing DockFill"));
        var left = (global::System.Windows.Controls.Border)(window.FindName("DockLeft") ?? throw new global::System.InvalidOperationException("Missing DockLeft"));
        var bound = (global::System.Windows.Controls.Border)(window.FindName("CanvasBoundLeft") ?? throw new global::System.InvalidOperationException("Missing CanvasBoundLeft"));
        var bindingInitial = global::System.Windows.Controls.Canvas.GetLeft(bound) == 30 && Position(bound, canvas).X == 30;
        var offsets = global::System.Windows.Controls.Canvas.GetLeft(first) == 10
            && global::System.Windows.Controls.Canvas.GetTop(first) == 5
            && global::System.Windows.Controls.Canvas.GetRight(second) == 10
            && global::System.Windows.Controls.Canvas.GetBottom(second) == 5
            && Position(first, canvas) == new global::System.Windows.Point(10, 5)
            && Position(second, canvas) == new global::System.Windows.Point(210, 20);
        global::System.Windows.Controls.Canvas.SetLeft(first, 35);
        global::System.Windows.Controls.Canvas.SetTop(first, 10);
        global::System.Windows.Controls.Canvas.SetRight(second, 25);
        global::System.Windows.Controls.Canvas.SetBottom(second, 10);
        window.UpdateLayout();
        var moved = global::System.Windows.Controls.Canvas.GetLeft(first) == 35
            && global::System.Windows.Controls.Canvas.GetTop(first) == 10
            && global::System.Windows.Controls.Canvas.GetRight(second) == 25
            && global::System.Windows.Controls.Canvas.GetBottom(second) == 10
            && Position(first, canvas) == new global::System.Windows.Point(35, 10)
            && Position(second, canvas) == new global::System.Windows.Point(195, 15);
        var filledHeight = fill.ActualHeight;
        var dockLeft = global::System.Windows.Controls.DockPanel.GetDock(left) == global::System.Windows.Controls.Dock.Left;
        dock.LastChildFill = false;
        global::System.Windows.Controls.DockPanel.SetDock(fill, global::System.Windows.Controls.Dock.Top);
        fill.Height = 5;
        window.UpdateLayout();
        var lastChild = filledHeight == 20 && fill.ActualHeight == 5 && !dock.LastChildFill;
        left.Width = 35;
        window.UpdateLayout();
        var bindingUpdated = bindingInitial && global::System.Windows.Controls.Canvas.GetLeft(bound) == 35 && Position(bound, canvas).X == 35;
        var dockAttached = dockLeft && global::System.Windows.Controls.DockPanel.GetDock(fill) == global::System.Windows.Controls.Dock.Top;
        var clipping = canvas.ClipToBounds && !first.ClipToBounds;
        canvas.ClipToBounds = false;
        window.UpdateLayout();
        clipping = clipping && !canvas.ClipToBounds;
        return $"canvas-offsets={offsets}\ncanvas-movement={moved}\ncanvas-size={canvas.ActualWidth == 240 && canvas.ActualHeight == 40}\ndock-attached={dockAttached}\ndock-last-child-fill={lastChild}\ncanvas-binding={bindingUpdated}\ncanvas-clipping={clipping}\n";
    }

    private static global::System.Windows.Point Position(global::System.Windows.FrameworkElement child, global::System.Windows.FrameworkElement parent)
    {
#if RPF_PORTABLE
        return new(child.Bounds.X, child.Bounds.Y);
#else
        return child.TransformToAncestor(parent).Transform(new global::System.Windows.Point(0, 0));
#endif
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
#if RPF_PORTABLE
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
