// Test-only probe for the migration fixture's application resources and shared window.
internal static class MigrationFixtureProbe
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
        if (global::System.Windows.Application.Current.MainWindow is not global::RPF.MigrationSample.MainWindow window || !window.IsLoaded) return;
        _timer?.Stop();
        var report = global::System.Environment.GetEnvironmentVariable("RPF_SMOKE_REPORT")
            ?? throw new global::System.InvalidOperationException("The smoke report path is required.");
        try
        {
            var resources = global::System.Windows.Application.Current.Resources;
            var applicationResources = resources.MergedDictionaries.Count == 1 &&
                resources["SurfaceBrush"] is global::System.Windows.Media.SolidColorBrush && resources["Headline"] is global::System.Windows.Style;
            var button = FindButton(window);
            var before = window.PressSummary;
            button.RaiseEvent(new global::System.Windows.RoutedEventArgs(global::System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
            global::System.IO.File.WriteAllText(report, $"application-resources={applicationResources}\nbefore={before}\nafter={window.PressSummary}\n");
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

    private static global::System.Windows.Controls.Button FindButton(global::System.Windows.DependencyObject root)
    {
        if (root is global::System.Windows.Controls.Button { Content: "Press me" } button) return button;
        for (var index = 0; index < global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = global::System.Windows.Media.VisualTreeHelper.GetChild(root, index);
            var result = FindButtonOrNull(child);
            if (result is not null) return result;
        }

        throw new global::System.InvalidOperationException("Migration button was not found.");
    }

    private static global::System.Windows.Controls.Button? FindButtonOrNull(global::System.Windows.DependencyObject root)
    {
        if (root is global::System.Windows.Controls.Button { Content: "Press me" } button) return button;
        for (var index = 0; index < global::System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var result = FindButtonOrNull(global::System.Windows.Media.VisualTreeHelper.GetChild(root, index));
            if (result is not null) return result;
        }

        return null;
    }
}
