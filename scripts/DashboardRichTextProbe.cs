// Test-only checks compiled into the identical native and portable sample.
namespace OperationsDashboard.App;

internal static class DashboardRichTextProbe
{
    internal static void Run(MainWindow owner, List<string> values)
    {
        DashboardApplicationProbe.Mark("rich text: open");
        var window = new RichTextWindow { Owner = owner };
        DashboardApplicationProbe.Mark("rich text: constructed");
        window.Show();
        DashboardApplicationProbe.Mark("rich text: shown");
        window.UpdateLayout();
        DashboardApplicationProbe.Mark("rich text: initial layout");
        var editor = window.ReportEditor;
        editor.ScrollToVerticalOffset(60);
        editor.UpdateLayout();
        values.Add($"rich-scroll-overflow={editor.VerticalOffset > 0}");
        editor.ScrollToVerticalOffset(0);
        editor.UpdateLayout();
        DashboardApplicationProbe.Mark("rich text: scrolling checked");
        var ribbonLabels = Descendants(window.Ribbon).OfType<System.Windows.Controls.TextBlock>().ToArray();
        values.Add($"rich-ribbon-contrast={ribbonLabels.Length > 0 && ribbonLabels.All(label => label.Foreground is System.Windows.Media.SolidColorBrush brush && brush.Color == System.Windows.Media.Colors.Black)}");
        var ribbonControls = Descendants(window.Ribbon).OfType<System.Windows.Controls.Control>()
            .Where(control => control is System.Windows.Controls.Button or System.Windows.Controls.ComboBox).ToArray();
        values.Add($"rich-ribbon-controls-contrast={ribbonControls.Length > 0 && ribbonControls.All(HasBlackForeground)}");
        var namedElements = Descendants(window).OfType<System.Windows.FrameworkElement>()
            .Where(element => element.Name.Length > 0).ToDictionary(element => element.Name);
        var transferLabel = namedElements.GetValueOrDefault("RichTextStreamLabel") as System.Windows.Controls.TextBlock;
        var formatCombo = namedElements.GetValueOrDefault("RichTextFormat") as System.Windows.Controls.ComboBox;
        var save = namedElements.GetValueOrDefault("RichTextSave") as System.Windows.Controls.Button;
        var load = namedElements.GetValueOrDefault("RichTextLoad") as System.Windows.Controls.Button;
        var inspect = namedElements.GetValueOrDefault("RichTextInspect") as System.Windows.Controls.Button;
        var status = namedElements.GetValueOrDefault("RichTextStatus") as System.Windows.Controls.TextBlock;
        values.Add($"rich-transfer-label-contrast={HasBlackForeground(transferLabel)}");
        values.Add($"rich-format-contrast={HasBlackForeground(formatCombo)}");
        values.Add($"rich-save-contrast={HasBlackForeground(save)}");
        values.Add($"rich-load-contrast={HasBlackForeground(load)}");
        values.Add($"rich-inspect-contrast={HasBlackForeground(inspect)}");
        values.Add($"rich-status-contrast={HasBlackForeground(status)}");
        values.Add($"rich-layout={editor.ActualWidth > 600 && editor.ActualHeight > 200}");
        CheckListExample(window, values);
        DashboardApplicationProbe.Mark("rich text: contrast checked");
        var inlines = editor.Document.Blocks.OfType<System.Windows.Documents.Paragraph>()
            .SelectMany(paragraph => Flatten(paragraph.Inlines)).ToArray();
        values.Add($"rich-image={inlines.OfType<System.Windows.Documents.InlineUIContainer>().Any(inline => inline.Child is System.Windows.Controls.Image)}");
        values.Add($"rich-hyperlink={inlines.OfType<System.Windows.Documents.Hyperlink>().Any(link => link.NavigateUri is not null)}");
        var links = inlines.OfType<System.Windows.Documents.Hyperlink>().ToArray();
        // The portable theme has a canonical blue; native WPF uses the current OS hot-track color.
#if RPF_PORTABLE
        var expectedLinkForeground = System.Windows.Media.Color.FromRgb(0, 102, 204);
#else
        var expectedLinkForeground = System.Windows.SystemColors.HotTrackColor;
#endif
        values.Add($"rich-hyperlink-foreground={links.Length > 0 && links.All(link => link.Foreground is System.Windows.Media.SolidColorBrush brush && brush.Color == expectedLinkForeground)}");
        values.Add($"rich-hyperlink-decoration={links.Length > 0 && links.All(link => link.GetValue(System.Windows.Documents.Inline.TextDecorationsProperty) is System.Windows.TextDecorationCollection decorations && decorations.Any(decoration => decoration.Location == System.Windows.TextDecorationLocation.Underline))}");

        var report = new System.Windows.Documents.TextRange(editor.Document.ContentStart, editor.Document.ContentEnd);
        CheckTransfer(window, values);
        DashboardApplicationProbe.Mark("rich text: report streams");
        foreach (var format in new[] { System.Windows.DataFormats.Rtf, System.Windows.DataFormats.XamlPackage })
        {
            using var stream = new System.IO.MemoryStream();
            report.Save(stream, format);
            stream.Position = 0;
            var restored = new System.Windows.Documents.FlowDocument();
            var destination = new System.Windows.Documents.TextRange(restored.ContentStart, restored.ContentEnd);
            destination.Load(stream, format);
            var restoredInlines = restored.Blocks.OfType<System.Windows.Documents.Paragraph>()
                .SelectMany(paragraph => Flatten(paragraph.Inlines)).ToArray();
            values.Add($"rich-report-text-{format}={destination.Text.Contains("OPERATIONS FIELD REPORT", StringComparison.Ordinal) && destination.Text.Contains("日本語", StringComparison.Ordinal)}");
            values.Add($"rich-report-image-{format}={restoredInlines.OfType<System.Windows.Documents.InlineUIContainer>().Any(inline => inline.Child is System.Windows.Controls.Image { Source: System.Windows.Media.Imaging.BitmapSource { PixelWidth: 144, PixelHeight: 48 } })}");
            values.Add($"rich-report-link-{format}={restoredInlines.OfType<System.Windows.Documents.Hyperlink>().Any(link => link.NavigateUri?.AbsoluteUri == "https://example.com/operations")}");
            values.Add($"rich-report-bold-{format}={restoredInlines.OfType<System.Windows.Documents.Run>().Any(run => run.Text.Contains("OPERATIONS FIELD REPORT", StringComparison.Ordinal) && run.FontWeight == System.Windows.FontWeights.Bold)}");
        }

        DashboardApplicationProbe.Mark("rich text: report clipboard");
        editor.SelectAll();
        System.Windows.Clipboard.Clear();
        Click(window.Ribbon, "Copy");
        editor.Document = new System.Windows.Documents.FlowDocument();
        Click(window.Ribbon, "Paste");
        var copiedInlines = editor.Document.Blocks.OfType<System.Windows.Documents.Paragraph>()
            .SelectMany(paragraph => Flatten(paragraph.Inlines)).ToArray();
        values.Add($"rich-report-clipboard-image={copiedInlines.OfType<System.Windows.Documents.InlineUIContainer>().Any(inline => inline.Child is System.Windows.Controls.Image)}");
        values.Add($"rich-report-clipboard-link={copiedInlines.OfType<System.Windows.Documents.Hyperlink>().Any(link => link.NavigateUri?.AbsoluteUri == "https://example.com/operations")}");

        DashboardApplicationProbe.Mark("rich text: editing");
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
        // Prepare stream content through editing; the dedicated copy/paste checks own the clipboard.
        editor.Selection.Text = "Future input";
        editor.SelectAll();
        values.Add($"rich-future-input={new System.Windows.Documents.TextRange(editor.Document.ContentStart, editor.Document.ContentEnd).Text.Contains("Future input", StringComparison.Ordinal)}");

        var range = new System.Windows.Documents.TextRange(editor.Document.ContentStart, editor.Document.ContentEnd);
        DashboardApplicationProbe.Mark("rich text: edited streams");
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

        DashboardApplicationProbe.Mark("rich text: edited clipboard");
        editor.SelectAll();
        System.Windows.Clipboard.Clear();
        Click(window.Ribbon, "Copy");
        editor.Document = new System.Windows.Documents.FlowDocument();
        Click(window.Ribbon, "Paste");
        values.Add($"rich-clipboard={new System.Windows.Documents.TextRange(editor.Document.ContentStart, editor.Document.ContentEnd).Text.Contains("Future input", StringComparison.Ordinal)}");
        window.Close();
        DashboardApplicationProbe.Mark("rich text: closed");
    }

    internal static void RunTransferExample(MainWindow owner, List<string> values)
    {
        var window = new RichTextWindow { Owner = owner };
        window.Show();
        window.UpdateLayout();
        CheckTransfer(window, values);
        window.Close();
    }

    private static void CheckTransfer(RichTextWindow window, List<string> values)
    {
        Click(window, "Inspect all formats");
        var status = Descendants(window).OfType<System.Windows.Controls.TextBlock>().Single(item => item.Name == "RichTextStatus");
        var transfer = status.Text.Split("Transfer formats ", StringSplitOptions.None);
        var document = window.ReportEditor.Document;
        var length = new System.Windows.Documents.TextRange(document.ContentStart, document.ContentEnd).Text.Length;
        values.Add($"rich-transfer-formats={transfer.Length == 2 && transfer[1].Contains(System.Windows.DataFormats.UnicodeText, StringComparison.Ordinal) && transfer[1].Contains(System.Windows.DataFormats.Rtf, StringComparison.Ordinal)}");
        values.Add($"rich-transfer-text={status.Text.EndsWith($"plain text {length:N0} characters", StringComparison.Ordinal)}");
    }

    internal static void RunListExample(MainWindow owner, List<string> values)
    {
        var window = new RichTextWindow { Owner = owner };
        window.Show();
        window.UpdateLayout();
        CheckListExample(window, values);
        window.Close();
    }

    internal static void RunSpellingExample(MainWindow owner, List<string> values)
    {
        var window = new RichTextWindow { Owner = owner };
        window.Show();
        Click(window, "Spelling example");
        var example = window.SpellingExampleWindow ?? throw new InvalidOperationException("The spelling example did not open.");
        example.UpdateLayout();
        var plain = example.PlainEditor;
        var rich = example.RichEditor;
        values.Add($"spell-check-open={ReferenceEquals(example.Owner, window)}");
        values.Add($"spell-check-enabled={System.Windows.Controls.SpellCheck.GetIsEnabled(plain) && System.Windows.Controls.SpellCheck.GetIsEnabled(rich)}");
        values.Add($"spell-check-errors={HasSpellingErrors(plain, rich)}");
        Click(example, "Switch plain direction");
        bool rightToLeft = plain.FlowDirection == System.Windows.FlowDirection.RightToLeft && HasSpellingErrors(plain, rich);
        Click(example, "Switch plain direction");
        values.Add($"spell-check-direction={rightToLeft && plain.FlowDirection == System.Windows.FlowDirection.LeftToRight}");
        string? plainSuggestion = FirstPlainSuggestion(plain);
        string? richSuggestion = FirstRichSuggestion(rich);
        values.Add($"spell-check-output={(!OperatingSystem.IsLinux() || (plainSuggestion == "doggy" && richSuggestion == "doggy"))}");
        Click(example, "Check spelling");
        values.Add($"spell-check-suggestions={!string.IsNullOrEmpty(plainSuggestion) && !string.IsNullOrEmpty(richSuggestion) && example.Status == $"Plain: First suggestion: {plainSuggestion} · Rich: First suggestion: {richSuggestion}"}");
        Click(example, "Correct first");
        string richText = new System.Windows.Documents.TextRange(rich.Document.ContentStart, rich.Document.ContentEnd).Text;
        values.Add($"spell-check-correct={plain.Text == $"the {plainSuggestion} cat" && richText.Contains($"the {richSuggestion} cat", StringComparison.Ordinal) && NoSpellingErrors(plain, rich)}");
        Click(example, "Reset spelling");
        bool restored = HasSpellingErrors(plain, rich);
        Click(example, "Ignore first");
        values.Add($"spell-check-ignore={restored && plain.Text == "the dgo cat" && NoSpellingErrors(plain, rich)}");
        Click(example, "Reset spelling");
        values.Add($"spell-check-reset={HasSpellingErrors(plain, rich)}");
        Click(example, "Try photo");
        string photoRichText = new System.Windows.Documents.TextRange(rich.Document.ContentStart, rich.Document.ContentEnd).Text;
        values.Add($"spell-check-photo={plain.Text == "photo" && photoRichText.Contains("photo", StringComparison.Ordinal) && NoSpellingErrors(plain, rich)}");
        if (OperatingSystem.IsLinux())
        {
            plain.Text = "ac";
            rich.Document = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("ac")));
        }

        values.Add($"spell-check-overlap={!OperatingSystem.IsLinux() || NoSpellingErrors(plain, rich)}");
        if (OperatingSystem.IsLinux())
        {
            plain.Text = "𐐨d";
            rich.Document = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("𐐨d")));
        }

        values.Add($"spell-check-utf8={!OperatingSystem.IsLinux() || (FirstPlainSuggestion(plain) == "qc" && FirstRichSuggestion(rich) == "qc")}");
        Click(example, "Try similar letters");
        values.Add($"spell-check-related={plain.Text == "ooo" && (!OperatingSystem.IsLinux() || (FirstPlainSuggestion(plain) == "ööö" && FirstRichSuggestion(rich) == "ööö"))}");
        bool budget = true;
        if (OperatingSystem.IsLinux())
        {
            plain.Text = "aaaaaa";
            rich.Document = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("aaaaaa")));
            var position = rich.GetNextSpellingErrorPosition(rich.Document.ContentStart, System.Windows.Documents.LogicalDirection.Forward);
            budget = ContainsSuggestion(plain.GetSpellingError(0), "xxxxxz") && position is not null && ContainsSuggestion(rich.GetSpellingError(position), "xxxxxz");
        }

        values.Add($"spell-check-budget={budget}");
        example.Close();
        values.Add($"spell-check-close={window.SpellingExampleWindow is null}");
        window.Close();
    }

    private static bool HasSpellingErrors(System.Windows.Controls.TextBox plain, System.Windows.Controls.RichTextBox rich) =>
        plain.GetNextSpellingErrorCharacterIndex(0, System.Windows.Documents.LogicalDirection.Forward) >= 0 &&
        rich.GetNextSpellingErrorPosition(rich.Document.ContentStart, System.Windows.Documents.LogicalDirection.Forward) is not null;

    private static bool ContainsSuggestion(System.Windows.Controls.SpellingError? error, string suggestion) => error?.Suggestions.Contains(suggestion) == true;

    private static string? FirstPlainSuggestion(System.Windows.Controls.TextBox plain)
    {
        int index = plain.GetNextSpellingErrorCharacterIndex(0, System.Windows.Documents.LogicalDirection.Forward);
        return index < 0 ? null : plain.GetSpellingError(index)?.Suggestions.FirstOrDefault();
    }

    private static string? FirstRichSuggestion(System.Windows.Controls.RichTextBox rich)
    {
        var position = rich.GetNextSpellingErrorPosition(rich.Document.ContentStart, System.Windows.Documents.LogicalDirection.Forward);
        return position is null ? null : rich.GetSpellingError(position)?.Suggestions.FirstOrDefault();
    }

    private static bool NoSpellingErrors(System.Windows.Controls.TextBox plain, System.Windows.Controls.RichTextBox rich) =>
        plain.GetNextSpellingErrorCharacterIndex(0, System.Windows.Documents.LogicalDirection.Forward) < 0 &&
        rich.GetNextSpellingErrorPosition(rich.Document.ContentStart, System.Windows.Documents.LogicalDirection.Forward) is null;

    private static void CheckListExample(RichTextWindow window, List<string> values)
    {
        Click(window, "List example");
        var listWindow = window.ListExampleWindow;
        listWindow?.UpdateLayout();
        var listEditor = listWindow is null ? null : Descendants(listWindow).OfType<System.Windows.Controls.RichTextBox>().SingleOrDefault();
        var listText = listEditor is null ? string.Empty : new System.Windows.Documents.TextRange(listEditor.Document.ContentStart, listEditor.Document.ContentEnd).Text;
        values.Add($"rich-list-content={listText.Contains("Inspect cooling loop", StringComparison.Ordinal) && listText.Contains("Record pressure reading", StringComparison.Ordinal) && listText.Contains("Confirm access is clear", StringComparison.Ordinal)}");
        var firstItem = listEditor is null ? null : FindList(listEditor.Document.Blocks)?.ListItems.FirstListItem;
        var paragraph = firstItem?.Blocks.OfType<System.Windows.Documents.Paragraph>().FirstOrDefault();
        var beforeAlignment = paragraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        if (listWindow is not null)
        {
            Click(listWindow, "Toggle first item alignment");
            listWindow.UpdateLayout();
        }

        var afterAlignment = paragraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        values.Add($"rich-list-inherited-alignment={paragraph?.TextAlignment == System.Windows.TextAlignment.Center && !beforeAlignment.IsEmpty && !afterAlignment.IsEmpty && afterAlignment.X > beforeAlignment.X}");
        if (listWindow is not null)
        {
            Click(listWindow, "Save and reload XAML");
        }

        var reloaded = listEditor is null ? string.Empty : new System.Windows.Documents.TextRange(listEditor.Document.ContentStart, listEditor.Document.ContentEnd).Text;
        values.Add($"rich-list-roundtrip={listText.Length > 0 && reloaded == listText}");
        var restoredItem = listEditor is null ? null : FindList(listEditor.Document.Blocks)?.ListItems.FirstListItem;
        var restoredParagraph = restoredItem?.Blocks.OfType<System.Windows.Documents.Paragraph>().FirstOrDefault();
        var restoredCentered = restoredItem?.TextAlignment == System.Windows.TextAlignment.Center && restoredParagraph?.TextAlignment == System.Windows.TextAlignment.Center;
        if (listWindow is not null)
        {
            Click(listWindow, "Toggle first item alignment");
        }

        values.Add($"rich-list-alignment-roundtrip={restoredCentered && restoredItem?.TextAlignment == System.Windows.TextAlignment.Left && restoredParagraph?.TextAlignment == System.Windows.TextAlignment.Left}");
        System.Windows.FrameworkElement[] controls = listWindow is null ? [] : Descendants(listWindow).OfType<System.Windows.FrameworkElement>().ToArray();
        var number = controls.OfType<System.Windows.Controls.TextBox>().SingleOrDefault(item => item.Name == "ListStartNumber");
        var feedback = controls.OfType<System.Windows.Controls.TextBlock>().SingleOrDefault(item => item.Name == "ListStartFeedback");
        var validation = false;
        if (number is not null && feedback is not null && listWindow is not null)
        {
            number.Text = "3";
            Click(listWindow, "Set start number");
            var accepted = feedback.Text == "Start number: 3";
            number.Text = "0";
            Click(listWindow, "Set start number");
            validation = accepted && feedback.Text == "Enter a positive start number.";
        }

        values.Add($"rich-list-validation={validation}");
        listWindow?.UpdateLayout();
        var beforeInset = restoredParagraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        if (listWindow is not null)
        {
            Click(listWindow, "Toggle list inset");
            listWindow.UpdateLayout();
        }

        var afterInset = restoredParagraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        if (listWindow is not null)
        {
            Click(listWindow, "Save and reload XAML");
            listWindow.UpdateLayout();
        }

        var savedItem = listEditor is null ? null : FindList(listEditor.Document.Blocks)?.ListItems.FirstListItem;
        var savedParagraph = savedItem?.Blocks.OfType<System.Windows.Documents.Paragraph>().FirstOrDefault();
        var savedInset = savedParagraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        values.Add($"rich-list-inset={!beforeInset.IsEmpty && !afterInset.IsEmpty && !savedInset.IsEmpty && afterInset.X > beforeInset.X && Math.Abs(savedInset.X - afterInset.X) < 1}");
        if (listWindow is not null)
        {
            Click(listWindow, "Toggle first item alignment");
            listWindow.UpdateLayout();
        }

        var beforeRightInset = savedParagraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        if (listWindow is not null)
        {
            Click(listWindow, "Toggle right inset");
            listWindow.UpdateLayout();
        }

        var afterRightInset = savedParagraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        if (listWindow is not null)
        {
            Click(listWindow, "Save and reload XAML");
            listWindow.UpdateLayout();
        }

        var finalItem = listEditor is null ? null : FindList(listEditor.Document.Blocks)?.ListItems.FirstListItem;
        var finalParagraph = finalItem?.Blocks.OfType<System.Windows.Documents.Paragraph>().FirstOrDefault();
        var finalInset = finalParagraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        values.Add($"rich-list-right-inset={!beforeRightInset.IsEmpty && !afterRightInset.IsEmpty && !finalInset.IsEmpty && afterRightInset.X < beforeRightInset.X && Math.Abs(finalInset.X - afterRightInset.X) < 1}");
        var beforeVertical = finalParagraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        var beforeEnd = listEditor?.Document.ContentEnd.GetCharacterRect(System.Windows.Documents.LogicalDirection.Backward) ?? System.Windows.Rect.Empty;
        if (listWindow is not null)
        {
            Click(listWindow, "Toggle vertical inset");
            listWindow.UpdateLayout();
        }

        var afterVertical = finalParagraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        var afterEnd = listEditor?.Document.ContentEnd.GetCharacterRect(System.Windows.Documents.LogicalDirection.Backward) ?? System.Windows.Rect.Empty;
        if (listWindow is not null)
        {
            Click(listWindow, "Save and reload XAML");
            listWindow.UpdateLayout();
        }

        var verticalItem = listEditor is null ? null : FindList(listEditor.Document.Blocks)?.ListItems.FirstListItem;
        var verticalParagraph = verticalItem?.Blocks.OfType<System.Windows.Documents.Paragraph>().FirstOrDefault();
        var savedVertical = verticalParagraph?.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward) ?? System.Windows.Rect.Empty;
        var verticalMoved = !beforeVertical.IsEmpty && !afterVertical.IsEmpty && !beforeEnd.IsEmpty && !afterEnd.IsEmpty && !savedVertical.IsEmpty &&
            afterVertical.Y > beforeVertical.Y && afterEnd.Y - beforeEnd.Y > afterVertical.Y - beforeVertical.Y && Math.Abs(savedVertical.Y - afterVertical.Y) < 1;
        values.Add($"rich-list-vertical-inset={verticalMoved}");
        listWindow?.Close();
    }

    private static System.Windows.Documents.List? FindList(System.Windows.Documents.BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            if (block is System.Windows.Documents.List list) return list;
            if (block is System.Windows.Documents.Section section && FindList(section.Blocks) is { } nested) return nested;
        }

        return null;
    }

    private static bool HasBlackForeground(System.Windows.FrameworkElement? element)
    {
        if (element is System.Windows.Controls.Control control)
        {
            var labels = VisualDescendants(control).OfType<System.Windows.Controls.TextBlock>().ToArray();
            return IsBlack(control.Foreground) && labels.Length > 0 && labels.All(label => IsBlack(label.Foreground));
        }

        return element is System.Windows.Controls.TextBlock text && IsBlack(text.Foreground);
    }

    private static bool IsBlack(System.Windows.Media.Brush? foreground) =>
        foreground is System.Windows.Media.SolidColorBrush brush && brush.Color == System.Windows.Media.Colors.Black;

    private static IEnumerable<System.Windows.DependencyObject> VisualDescendants(System.Windows.DependencyObject element)
    {
        for (var index = 0; index < System.Windows.Media.VisualTreeHelper.GetChildrenCount(element); index++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(element, index);
            yield return child;
            foreach (var descendant in VisualDescendants(child)) yield return descendant;
        }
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
