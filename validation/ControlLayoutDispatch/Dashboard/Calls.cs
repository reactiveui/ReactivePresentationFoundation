using OperationsDashboard.App;
using RPF.Presentation;
using RPF.Samples.LayoutControlLab;
using RPF.Wpf.Skia;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

public static class RefreshAuthorityCalls
{
    public static int RunDashboard()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        try
        {
            var window = new LayoutControlsWindow();
            window.Measure(new(540, 300));
            window.Arrange(new(0, 0, 540, 300));
            if (window.Content is not StackPanel panel || panel.Children[1] is not Border stage || stage.Child is not LayoutProbeControl probe ||
                panel.Children[2] is not Button resize || panel.Children[3] is not TextBlock status)
            {
                throw new InvalidOperationException("The real dashboard scene was not constructed.");
            }

            var before = new { probe.DesiredSize, probe.RenderSize, probe.MeasureCalls, probe.ArrangeCalls };
            resize.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var passed = probe.RenderSize.Equals(new Size(90, 50)) && probe.MeasureCalls > 0 && probe.ArrangeCalls > 0 &&
                status.Text.Contains("rendered 90×50", StringComparison.Ordinal);
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                before,
                after = new { probe.DesiredSize, probe.RenderSize, probe.MeasureCalls, probe.ArrangeCalls, status.Text },
                passed,
                scope = "Actual dashboard window constructor, layout and button routed-event callback with real Skia text measurement; no native window shown.",
            }));
            return passed ? 31 : 0;
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }
}
