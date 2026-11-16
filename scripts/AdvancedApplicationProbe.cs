// Test-only instrumentation compiled after the ordinary WPF application is built.
internal static class AdvancedApplicationProbe
{
    private static global::System.Windows.Threading.DispatcherTimer? _timer;
#if !RPF_DASHBOARD_APP_PROBE
    [global::System.Runtime.CompilerServices.ModuleInitializer]
#endif
    internal static void Initialize()
    {
        _timer = new(global::System.Windows.Threading.DispatcherPriority.Normal) { Interval = global::System.TimeSpan.FromMilliseconds(500) };
        _timer.Tick += Observe;
        _timer.Start();
    }

    private static void Observe(object? sender, global::System.EventArgs args)
    {
        var window = global::System.Windows.Application.Current.MainWindow;
        if (window is null || !window.IsLoaded) return;
        _timer?.Stop();
        var report = global::System.Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT") ?? throw new global::System.InvalidOperationException("Missing report path.");
        try
        {
            window.UpdateLayout();
            var values = new global::System.Collections.Generic.List<string>();
            if (window.GetType().Namespace == "ControlGallery") Gallery(window, values);
            else Board(window, values);
            window.UpdateLayout();
            Capture(window, report);
            global::System.IO.File.WriteAllLines(report, values);
        }
        catch (global::System.Exception error) { global::System.IO.File.WriteAllText(report, "error=" + error); }
        finally { window.Close(); }
    }

    private static T Named<T>(global::System.Windows.FrameworkElement root, string name) where T : global::System.Windows.DependencyObject
        => (T)(root.FindName(name) ?? throw new global::System.InvalidOperationException("Missing " + name));

    private static void Gallery(global::System.Windows.Window window, global::System.Collections.Generic.List<string> values)
    {
        var editor = Named<global::System.Windows.Controls.TextBox>(window, "Editor");
        var preview = Named<global::System.Windows.Controls.TextBlock>(window, "Preview");
        var action = Named<global::System.Windows.Controls.Button>(window, "Action");
        var choice = Named<global::System.Windows.Controls.CheckBox>(window, "EnabledChoice");
        var entries = Named<global::System.Windows.Controls.ItemsControl>(window, "EntriesView");
        var summary = Named<global::System.Windows.Controls.ContentControl>(window, "SummaryView");
        var heading = Named<global::System.Windows.Controls.Label>(window, "Heading");
        var inspectBindings = Named<global::System.Windows.Controls.Button>(window, "InspectBindings");
        var bindingDiagnostics = Named<global::System.Windows.Controls.TextBlock>(window, "BindingDiagnosticsText");
        values.Add("initial-items=" + entries.Items.Count);
        values.Add("initial-preview-brush=" + (preview.Foreground is global::System.Windows.Media.SolidColorBrush accent && accent.Color == global::System.Windows.Media.Color.FromRgb(0x43, 0xb5, 0xcc)));
        _ = choice.Focus();
        var unfocusedBackground = editor.Background;
        _ = editor.Focus();
        values.Add("focus-style=" + !global::System.Object.ReferenceEquals(unfocusedBackground, editor.Background));
        editor.SelectAll();
        Insert(editor, "Café 漢字 🚀");
        values.Add("unicode-bound=" + (preview.Text == "Café 漢字 🚀"));
        values.Add("selection-collapsed=" + (editor.SelectionLength == 0));
        Backspace(editor);
        values.Add("unicode-backspace=" + (preview.Text == "Café 漢字 "));
        Insert(editor, "🚀");
        action.ApplyTemplate();
        var surface = (global::System.Windows.Controls.Border)(action.Template?.FindName("ActionSurface", action) ?? throw new global::System.InvalidOperationException("Missing named template border."));
        var before = surface.Opacity;
        choice.IsChecked = false;
        values.Add("checkbox-bound=" + !action.IsEnabled);
        values.Add("template-trigger=" + (surface.Opacity != before));
        choice.IsChecked = true;
        values.Add("template-rollback=" + (surface.Opacity == before));
        _ = choice.Focus();
        values.Add("focus-style-rollback=" + global::System.Object.ReferenceEquals(unfocusedBackground, editor.Background));
        action.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        values.Add("added-items=" + entries.Items.Count);
        values.Add("summary=" + summary.Content);
        inspectBindings.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        values.Add("editor-binding=" + (global::System.Windows.Data.BindingOperations.GetBinding(editor, global::System.Windows.Controls.TextBox.TextProperty) is { Mode: global::System.Windows.Data.BindingMode.TwoWay, UpdateSourceTrigger: global::System.Windows.Data.UpdateSourceTrigger.PropertyChanged }));
        values.Add("preview-binding=" + global::System.Windows.Data.BindingOperations.IsDataBound(preview, global::System.Windows.Controls.TextBlock.TextProperty));
        values.Add("action-binding=" + global::System.Windows.Data.BindingOperations.IsDataBound(action, global::System.Windows.UIElement.IsEnabledProperty));
        values.Add("binding-diagnostics=" + bindingDiagnostics.Text);
        values.Add("implicit-style=" + (heading.Style is not null));
        var previous = preview.Foreground;
        window.Resources["Accent"] = new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Colors.Red);
        values.Add("dynamic-resource=" + !global::System.Object.ReferenceEquals(previous, preview.Foreground));
        values.Add("layout=" + (editor.ActualWidth > 100 && action.ActualHeight > 10));
        window.UpdateLayout(); values.Add("item-glyphs=" + CountTexts(entries, "Café 漢字 🚀"));
    }

    internal static void Board(global::System.Windows.Window window, global::System.Collections.Generic.List<string> values)
    {
        var editor = Named<global::System.Windows.Controls.TextBox>(window, "NewTask");
        var add = Named<global::System.Windows.Controls.Button>(window, "AddTask");
        var filter = Named<global::System.Windows.Controls.CheckBox>(window, "HideCompletedChoice");
        var projects = Named<global::System.Windows.Controls.ItemsControl>(window, "ProjectsView");
        var summary = Named<global::System.Windows.Controls.TextBlock>(window, "BoardSummary");
        values.Add("projects=" + projects.Items.Count);
        values.Add("initial-cards=" + CountNamed(projects, "TaskTitle"));
        editor.SelectAll();
        Insert(editor, "Review café 🚀");
        add.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        window.UpdateLayout();
        values.Add("added-cards=" + CountNamed(projects, "TaskTitle"));
        values.Add("summary-after-add=" + summary.Text);
        filter.IsChecked = true;
        window.UpdateLayout();
        values.Add("filtered-cards=" + CountNamed(projects, "TaskTitle"));
        values.Add("completed-statuses=" + CountTexts(projects, "Completed"));
        filter.IsChecked = false;
        window.UpdateLayout();
        var title = FindNamed<global::System.Windows.Controls.TextBox>(projects, "TaskTitle");
        title.SelectAll();
        Insert(title, "Nested Unicode 漢字");
        var model = title.DataContext;
        values.Add("nested-two-way=" + (model?.GetType().GetProperty("Title")?.GetValue(model)?.ToString() == "Nested Unicode 漢字"));
        var done = FindNamed<global::System.Windows.Controls.CheckBox>(projects, "Completed");
        done.IsChecked = true;
        window.UpdateLayout();
        values.Add("summary-after-complete=" + summary.Text);
        values.Add("converted-completed=" + CountTexts(projects, "Completed"));
        add.ApplyTemplate();
        values.Add("merged-theme=" + (add.Style is not null && add.Template?.FindName("Surface", add) is global::System.Windows.Controls.Border));
        values.Add("layout=" + (editor.ActualWidth > 100 && projects.ActualHeight > 20));
    }

    // Synthetic committed text: this deliberately does not claim OS keyboard injection.
    private static void Insert(global::System.Windows.Controls.TextBox editor, string text)
    {
        _ = editor.Focus();
#if RPF_PORTABLE
        editor.RaiseEvent(new global::System.Windows.Input.TextCompositionEventArgs(text) { RoutedEvent = global::System.Windows.UIElement.TextInputEvent });
#else
        var composition = new global::System.Windows.Input.TextComposition(global::System.Windows.Input.InputManager.Current, editor, text);
        _ = global::System.Windows.Input.TextCompositionManager.StartComposition(composition);
#endif
    }

    private static void Backspace(global::System.Windows.Controls.TextBox editor)
    {
#if RPF_PORTABLE
        editor.RaiseEvent(new global::System.Windows.Input.KeyEventArgs(global::System.Windows.Input.Key.Back) { RoutedEvent = global::System.Windows.UIElement.KeyDownEvent });
#else
        var source = global::System.Windows.PresentationSource.FromVisual(editor) ?? throw new global::System.InvalidOperationException("The editor is not attached to a native presentation source.");
        editor.RaiseEvent(new global::System.Windows.Input.KeyEventArgs(global::System.Windows.Input.Keyboard.PrimaryDevice, source, 0, global::System.Windows.Input.Key.Back) { RoutedEvent = global::System.Windows.Input.Keyboard.KeyDownEvent });
#endif
    }

    private static T FindNamed<T>(global::System.Windows.DependencyObject root, string name) where T : global::System.Windows.FrameworkElement
    {
        if (root is T element && element.Name == name) return element;
        for (var index = 0; index < global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = FindOptional<T>(global::System.Windows.Media.VisualTreeHelper.GetChild(root, index), name);
            if (child is not null) return child;
        }
        throw new global::System.InvalidOperationException("Missing realized visual " + name);
    }

    private static T? FindOptional<T>(global::System.Windows.DependencyObject root, string name) where T : global::System.Windows.FrameworkElement
    {
        if (root is T element && element.Name == name) return element;
        for (var index = 0; index < global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = FindOptional<T>(global::System.Windows.Media.VisualTreeHelper.GetChild(root, index), name);
            if (child is not null) return child;
        }
        return null;
    }

    private static int CountNamed(global::System.Windows.DependencyObject root, string name)
    {
        var count = root is global::System.Windows.FrameworkElement element && element.Name == name ? 1 : 0;
        for (var index = 0; index < global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
            count += CountNamed(global::System.Windows.Media.VisualTreeHelper.GetChild(root, index), name);
        return count;
    }

    private static int CountTexts(global::System.Windows.DependencyObject root, string text)
    {
        var count = root is global::System.Windows.Controls.TextBlock block && block.Text == text ? 1 : 0;
        for (var index = 0; index < global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
            count += CountTexts(global::System.Windows.Media.VisualTreeHelper.GetChild(root, index), text);
        return count;
    }

    internal static void Capture(global::System.Windows.Window window, string report)
    {
        var width = (int)window.Width;
        var height = (int)window.Height;
#if RPF_PORTABLE
        using var bitmap = new global::SkiaSharp.SKBitmap(width, height);
        using var canvas = new global::SkiaSharp.SKCanvas(bitmap);
        canvas.Clear(global::SkiaSharp.SKColors.White);
        new global::RPF.Wpf.Skia.SkiaVisualRenderer().Render(window, canvas);
        using var image = global::SkiaSharp.SKImage.FromBitmap(bitmap);
        using var png = image.Encode(global::SkiaSharp.SKEncodedImageFormat.Png, 100);
        global::System.IO.File.WriteAllBytes(report + ".png", png.ToArray());
#else
        var visual = (global::System.Windows.FrameworkElement)window.Content;
        visual.Measure(new(width, height));
        visual.Arrange(new(0, 0, width, height));
        visual.UpdateLayout();
        var bitmap = new global::System.Windows.Media.Imaging.RenderTargetBitmap(width, height, 96, 96, global::System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new global::System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(global::System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using var stream = global::System.IO.File.Create(report + ".png");
        encoder.Save(stream);
#endif
    }
}






