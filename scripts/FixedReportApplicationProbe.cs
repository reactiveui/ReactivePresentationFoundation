// Test-only probe for the showcase's fixed-report workspace.
using System.Runtime.CompilerServices;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Threading;

namespace OperationsDashboard.App;

internal static class FixedReportApplicationProbe
{
    private static DispatcherTimer? _timer;
    private static FixedReportWindow? _window;
    private static int _stage;
    private static int _ticks;

    [ModuleInitializer]
    internal static void Initialize()
    {
        if (Environment.GetEnvironmentVariable("RPF_FIXED_REPORT_REPORT") is null) return;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _timer.Tick += Tick;
        _timer.Start();
    }

    private static void Tick(object? sender, EventArgs e)
    {
        try
        {
            if (++_ticks > 200) throw new TimeoutException("Fixed report did not become ready.");
            if (_stage == 0)
            {
                if (Application.Current?.MainWindow is not MainWindow main || !main.IsLoaded) return;
                Click(Descendants(main), "Fixed report");
                _window = main.LiveViews.OfType<FixedReportWindow>().Single();
                _stage = 1;
                _ticks = 0;
                return;
            }

            if (_window is null || !_window.IsLoaded || _ticks < 8) return;
            _window.UpdateLayout();
            var controls = Descendants(_window).ToArray();
            var viewer = controls.OfType<DocumentViewer>().Single();
            if (!viewer.IsLoaded) return;
            if (_stage == 1)
            {
                if (viewer.Document is not FixedDocument document || document.Pages.Count != 2)
                    throw new InvalidOperationException("The two-page fixed document was not displayed.");
                Click(controls, "Inspect accessible text");
                AssertReadingOrder(controls.OfType<TextBox>().Single().Text);
                var page = document.Pages[0].GetPageRoot(false) ?? throw new InvalidOperationException("The first fixed page was unavailable.");
                var point = page.TranslatePoint(new Point(50, 55), viewer);
                for (var click = 0; click < 2; click++)
                {
                    viewer.DispatchPointerMoved(point);
                    viewer.DispatchPointerPressed(point);
                    viewer.DispatchPointerReleased(point);
                }

                Click(controls, "Inspect accessible text");
                var wordSelection = SelectionText(controls.OfType<TextBox>().Single().Text);
                if (!wordSelection.Contains("SERVICE", StringComparison.Ordinal) || wordSelection.Contains("REPORT", StringComparison.Ordinal))
                    throw new InvalidOperationException($"Double-click did not select the heading word: {wordSelection}");
                Click(controls, "Select all");
                Click(controls, "Inspect accessible text");
                var selection = SelectionText(controls.OfType<TextBox>().Single().Text);
                AssertReadingOrder(selection);
                Click(controls, "Document sequence");
                _stage = 2;
                _ticks = 0;
                return;
            }

            if (viewer.Document is not FixedDocumentSequence sequence || sequence.References.Count != 2)
                throw new InvalidOperationException("The two-document sequence was not displayed.");
            Click(controls, "Inspect accessible text");
            AssertReadingOrder(controls.OfType<TextBox>().Single().Text);
            Click(controls, "Find");
            if (viewer.Template?.FindName("PART_FindToolBarHost", viewer) is not ContentControl { Content: { } findBar })
                throw new InvalidOperationException("The find toolbar did not open.");
            var findBox = (TextBox)findBar.GetType().GetProperty("FindTextBox", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(findBar)!;
            var findNext = (Button)findBar.GetType().GetProperty("FindNextButton", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(findBar)!;
            findBox.Text = "maintenance";
            findNext.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, findNext));
            Click(controls, "Inspect accessible text");
            var found = SelectionText(controls.OfType<TextBox>().Single().Text);
            if (!found.Contains("maintenance", StringComparison.Ordinal))
                throw new InvalidOperationException($"Find did not select the expected word: {found}");
            Click(controls, "Select all");
            Click(controls, "Inspect accessible text");
            var sequenceSelection = SelectionText(controls.OfType<TextBox>().Single().Text);
            AssertReadingOrder(sequenceSelection);
            Click(controls, "Copy selection");
            AssertReadingOrder(Clipboard.GetText());
            Write("document=True\nsequence=True\nreading-order=True\nselection=True\nsequence-selection=True\nword-selection=True\nfind=True\ncopy=True\n");
            _timer!.Stop();
            Application.Current.Shutdown();
        }
        catch (Exception error)
        {
            Write(error.ToString());
            _timer!.Stop();
            Application.Current.Shutdown();
        }
    }

    private static void AssertReadingOrder(string text)
    {
        var heading = text.IndexOf("SERVICE REPORT", StringComparison.Ordinal);
        var summary = text.IndexOf("Shift summary", StringComparison.Ordinal);
        var systems = text.IndexOf("All systems", StringComparison.Ordinal);
        var next = text.IndexOf("FOLLOW-UP", StringComparison.Ordinal);
        if (heading < 0 || summary <= heading || systems <= summary || next <= systems)
            throw new InvalidOperationException($"The fixed report text was absent or out of reading order: {text}");
    }

    private static string SelectionText(string output)
    {
        const string Marker = "Selection:";
        var start = output.IndexOf(Marker, StringComparison.Ordinal);
        if (start < 0) throw new InvalidOperationException($"The selection output was unavailable: {output}");
        return output[(start + Marker.Length)..];
    }

    private static void Click(IEnumerable<DependencyObject> controls, string label)
    {
        var button = controls.OfType<ButtonBase>().Single(item => Equals(item.Content, label));
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject item)
    {
        yield return item;
        IEnumerable<DependencyObject> children = item switch
        {
            Panel panel => panel.Children.Cast<DependencyObject>(),
            Decorator { Child: { } child } => [child],
            ContentControl { Content: DependencyObject child } => [child],
            _ => [],
        };
        foreach (var child in children)
        foreach (var descendant in Descendants(child)) yield return descendant;
    }

    private static void Write(string text) => File.WriteAllText(Environment.GetEnvironmentVariable("RPF_FIXED_REPORT_REPORT")!, text);
}
