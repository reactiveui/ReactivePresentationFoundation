// Test-only checks compiled into the identical native and portable sample.
namespace OperationsDashboard.App;

internal static class DashboardRichTextProbe
{
    internal static void Run(MainWindow owner, List<string> values)
    {
        var window = new RichTextWindow { Owner = owner };
        window.Show();
        window.UpdateLayout();
        var editor = window.ReportEditor;
        values.Add($"rich-layout={editor.ActualWidth > 600 && editor.ActualHeight > 200}");
        var inlines = editor.Document.Blocks.OfType<System.Windows.Documents.Paragraph>()
            .SelectMany(paragraph => Flatten(paragraph.Inlines)).ToArray();
        values.Add($"rich-image={inlines.OfType<System.Windows.Documents.InlineUIContainer>().Any(inline => inline.Child is System.Windows.Controls.Image)}");
        values.Add($"rich-hyperlink={inlines.OfType<System.Windows.Documents.Hyperlink>().Any(link => link.NavigateUri is not null)}");

        editor.Document = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("Ribbon selection")));
        editor.SelectAll();
        Click(window.Ribbon, "Bold");
        Click(window.Ribbon, "Italic");
        values.Add($"rich-ribbon={Equals(editor.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty), System.Windows.FontWeights.Bold) && Equals(editor.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontStyleProperty), System.Windows.FontStyles.Italic)}");
        editor.Document = new System.Windows.Documents.FlowDocument();
        Click(window.Ribbon, "Bold");
        Click(window.Ribbon, "Italic");
        Click(window.Ribbon, "Underline");
        values.Add($"rich-caret-format={Equals(editor.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty), System.Windows.FontWeights.Bold) && Equals(editor.Selection.GetPropertyValue(System.Windows.Documents.TextElement.FontStyleProperty), System.Windows.FontStyles.Italic)}");
        System.Windows.Clipboard.SetText("Future input");
        editor.Paste();
        editor.SelectAll();
        values.Add($"rich-future-input={new System.Windows.Documents.TextRange(editor.Document.ContentStart, editor.Document.ContentEnd).Text.Contains("Future input", StringComparison.Ordinal)}");

        var range = new System.Windows.Documents.TextRange(editor.Document.ContentStart, editor.Document.ContentEnd);
        foreach (var format in new[] { System.Windows.DataFormats.Text, System.Windows.DataFormats.Rtf, System.Windows.DataFormats.Xaml, System.Windows.DataFormats.XamlPackage })
        {
            using var stream = new System.IO.MemoryStream();
            range.Save(stream, format);
            stream.Position = 0;
            var restored = new System.Windows.Documents.FlowDocument();
            var destination = new System.Windows.Documents.TextRange(restored.ContentStart, restored.ContentEnd);
            destination.Load(stream, format);
            values.Add($"rich-stream-{format}={destination.Text.Contains("Future input", StringComparison.Ordinal)}");
        }

        editor.SelectAll();
        Click(window.Ribbon, "Copy");
        editor.Document = new System.Windows.Documents.FlowDocument();
        Click(window.Ribbon, "Paste");
        values.Add($"rich-clipboard={new System.Windows.Documents.TextRange(editor.Document.ContentStart, editor.Document.ContentEnd).Text.Contains("Future input", StringComparison.Ordinal)}");
        window.Close();
    }

    private static IEnumerable<System.Windows.Documents.Inline> Flatten(System.Windows.Documents.InlineCollection inlines)
    {
        foreach (var inline in inlines)
        {
            yield return inline;
            if (inline is System.Windows.Documents.Span span)
            {
                foreach (var child in Flatten(span.Inlines)) yield return child;
            }
        }
    }

    private static void Click(System.Windows.FrameworkElement element, string label)
    {
        var button = Descendants(element).OfType<System.Windows.Controls.Button>().Single(item => Equals(item.Content, label));
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
    }

    private static IEnumerable<System.Windows.DependencyObject> Descendants(System.Windows.DependencyObject element)
    {
        yield return element;
        IEnumerable<System.Windows.DependencyObject> children = element switch
        {
            System.Windows.Controls.Panel panel => panel.Children.Cast<System.Windows.DependencyObject>(),
            System.Windows.Controls.Border { Child: { } child } => [child],
            System.Windows.Controls.ContentControl { Content: System.Windows.DependencyObject child } => [child],
            _ => [],
        };
        foreach (var child in children)
        {
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }
}
