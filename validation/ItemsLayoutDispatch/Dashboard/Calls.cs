using OperationsDashboard.App;
using RPF.Presentation;
using RPF.Samples.LayoutControlLab;
using RPF.Wpf.Skia;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

// Actual SDK library-scene admission. No native window or complete dashboard executable/XAML build.
public static class ItemsDashboardCalls
{
    public static int Run()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        try
        {
            var window = new LayoutControlsWindow();
            window.Measure(new Size(540, 560));
            window.Arrange(new Rect(0, 0, 540, 560));
            if (window.Content is not StackPanel panel || panel.Children[2] is not Button resize ||
                panel.Children[5] is not Button mode || panel.Children[6] is not Border stage || panel.Children[7] is not TextBlock status)
                throw new InvalidOperationException("Dashboard layout modes were not actually constructed.");
            var observations = new List<object>();
            var passed = true;
            for (var index = 0; index < 6; index++)
            {
                if (stage.Child is not IContentLayoutProbe scene) throw new InvalidOperationException("Mode button did not retain a real scene.");
                var before = Describe(scene, status.Text);
                resize.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var after = Describe(scene, status.Text);
                var expectedUser = index is 1 or 3;
                var expectedItems = index >= 4;
                var expectedBase = index is 2 or 3 or 5;
                var identity = (scene is UserLayoutProbe) == expectedUser && (scene is ItemsLayoutProbe) == expectedItems && scene.ForwardToBase == expectedBase;
                var child = Child(scene.Element);
                var geometry = scene.Element.DesiredSize == scene.Extent &&
                    (expectedBase ? child?.RenderSize == scene.Extent : scene.Element.RenderSize == scene.Extent);
                var callbacks = scene.MeasureCalls > 0 && scene.ArrangeCalls > 0;
                passed &= identity && geometry && callbacks;
                observations.Add(new { index, identity, geometry, callbacks, before, after });
                mode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            Console.WriteLine(JsonSerializer.Serialize(new { passed, observations, scope = "Actual six-mode dashboard SDK library scene, Skia text measurement, layout and routed mode/resize Click callbacks; no native window or whole executable/XAML build." }));
            return passed ? 31 : 0;
        }
        finally { TextServices.Measurer = previous; }
    }

    private static FrameworkElement? Child(Control target) => target switch
    {
        ContentControl content => content.Content as FrameworkElement,
        ItemsControl items when items.Items.Count > 0 => items.Items[0] as FrameworkElement,
        _ => null,
    };

    private static object Describe(IContentLayoutProbe scene, string status) => new
    {
        type = scene.Element.GetType().Name, scene.ForwardToBase, scene.Extent,
        scene.Element.DesiredSize, scene.Element.RenderSize, scene.Element.Bounds,
        scene.MeasureCalls, scene.ArrangeCalls, childRendered = Child(scene.Element)?.RenderSize, status,
    };
}
