namespace OperationsDashboard.App;

/// <summary>Demonstrates editing and stream transfer of a formatted operations report.</summary>
public sealed class RichTextWindow : Window
{
    private readonly RichTextBox _editor = new() { FontSize = 16, Background = Brushes.White, Foreground = Brushes.Black, Margin = new Thickness(18), IsDocumentEnabled = true, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly TextBlock _status = new() { Name = "RichTextStatus", Foreground = Brushes.Black, Margin = new Thickness(18, 6, 18, 10), TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _format = new() { Name = "RichTextFormat", Foreground = Brushes.Black, Width = 150, Margin = new Thickness(4), ItemsSource = new[] { DataFormats.Text, DataFormats.UnicodeText, DataFormats.Rtf, DataFormats.Html, DataFormats.Xaml, DataFormats.XamlPackage }, SelectedIndex = 5 };
    private byte[]? _saved;
    private string? _savedFormat;
    private Window? _listExample;
    private SpellCheckWindow? _spellingExample;

    /// <summary>Gets the editor used by the report window.</summary>
    public RichTextBox ReportEditor => _editor;

    /// <summary>Gets the report formatting ribbon.</summary>
    public RichTextRibbon Ribbon { get; } = new();

    internal Window? ListExampleWindow => _listExample;

    internal SpellCheckWindow? SpellingExampleWindow => _spellingExample;

    /// <summary>Initializes the large editor and reusable ribbon.</summary>
    public RichTextWindow()
    {
        Title = "Nexus Operations · rich report editor";
        Width = 1180;
        Height = 850;
        Background = Brushes.WhiteSmoke;
        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition());
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var ribbon = Ribbon;
        _format.ItemTemplate = ribbon.TextTemplate;
        ribbon.EditRequested += EditRequested;
        layout.Children.Add(ribbon);
        var transfer = new WrapPanel { Margin = new Thickness(18, 0, 18, 0) };
        transfer.Resources[typeof(TextBlock)] = new Style(typeof(TextBlock))
        {
            Setters = { new Setter(TextBlock.ForegroundProperty, Brushes.Black) },
        };
        transfer.Children.Add(new TextBlock { Name = "RichTextStreamLabel", Text = "Stream format:", Foreground = Brushes.Black, VerticalAlignment = VerticalAlignment.Center });
        transfer.Children.Add(_format);
        TransferButton(transfer, "Save snapshot", SaveSnapshot, ribbon.TextTemplate);
        TransferButton(transfer, "Load snapshot", LoadSnapshot, ribbon.TextTemplate);
        TransferButton(transfer, "Inspect all formats", InspectFormats, ribbon.TextTemplate);
        TransferButton(transfer, "List example", ShowListExample, ribbon.TextTemplate);
        TransferButton(transfer, "Spelling example", ShowSpellingExample, ribbon.TextTemplate);
        Grid.SetRow(transfer, 1);
        layout.Children.Add(transfer);
        Grid.SetRow(_editor, 2);
        layout.Children.Add(_editor);
        Grid.SetRow(_status, 3);
        layout.Children.Add(_status);
        Content = layout;
        RestoreDemo();
        Closed += WindowClosed;
    }

    private static void TransferButton(Panel group, string text, RoutedEventHandler handler, DataTemplate template)
    {
        var name = text switch
        {
            "Save snapshot" => "RichTextSave",
            "Load snapshot" => "RichTextLoad",
            "Inspect all formats" => "RichTextInspect",
            "List example" => "RichTextListExample",
            "Spelling example" => "RichTextSpellingExample",
            _ => throw new ArgumentOutOfRangeException(nameof(text)),
        };
        var button = new Button { Name = name, Content = text, ContentTemplate = template, Foreground = Brushes.Black, Margin = new Thickness(4), Padding = new Thickness(8, 4, 8, 4), Focusable = false };
        button.Click += handler;
        group.Children.Add(button);
    }

    private void ShowSpellingExample(object? sender, RoutedEventArgs e)
    {
        if (_spellingExample is not null)
        {
            _spellingExample.Activate();
            return;
        }

        _spellingExample = new SpellCheckWindow { Owner = this };
        _spellingExample.Closed += (_, _) => _spellingExample = null;
        _spellingExample.Show();
    }

    private void ShowListExample(object? sender, RoutedEventArgs e)
    {
        if (_listExample is not null)
        {
            _listExample.Activate();
            return;
        }

        const string markup = """
            <Section xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Paragraph>Shift inspection checklist</Paragraph>
              <List MarkerStyle="None" Padding="0">
                <ListItem><Paragraph>Inspect cooling loop</Paragraph>
                  <List MarkerStyle="None"><ListItem><Paragraph>Record pressure reading</Paragraph></ListItem></List>
                </ListItem>
                <ListItem><Paragraph>Confirm access is clear</Paragraph></ListItem>
              </List>
              <Paragraph>Complete the handover after inspection.</Paragraph>
            </Section>
            """;
        var document = new FlowDocument(new Paragraph()) { FontSize = 16 };
        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(markup));
        new TextRange(document.ContentStart, document.ContentEnd).Load(input, DataFormats.Xaml);
        var editor = new RichTextBox(document) { IsReadOnly = true, Background = Brushes.White, Foreground = Brushes.Black };
        var roundTrip = new Button { Content = "Save and reload XAML", Foreground = Brushes.Black, Padding = new Thickness(8, 4, 8, 4), HorizontalAlignment = HorizontalAlignment.Left };
        roundTrip.Click += (_, _) =>
        {
            using var snapshot = new MemoryStream();
            var range = new TextRange(editor.Document.ContentStart, editor.Document.ContentEnd);
            range.Save(snapshot, DataFormats.Xaml);
            snapshot.Position = 0;
            range.Load(snapshot, DataFormats.Xaml);
        };
        var number = new TextBox { Name = "ListStartNumber", Text = "1", Width = 55, Margin = new Thickness(4), Foreground = Brushes.Black, Background = Brushes.White };
        var feedback = new TextBlock { Name = "ListStartFeedback", Text = "Start number: 1", Foreground = Brushes.Black, Margin = new Thickness(4), VerticalAlignment = VerticalAlignment.Center };
        var apply = new Button { Content = "Set start number", Foreground = Brushes.Black, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(4) };
        apply.Click += (_, _) =>
        {
            var list = FindList(editor.Document.Blocks);
            if (list is null || !int.TryParse(number.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
            {
                feedback.Text = "Enter a positive start number.";
                return;
            }

            try
            {
                list.StartIndex = index;
                feedback.Text = $"Start number: {list.StartIndex}";
            }
            catch (ArgumentException)
            {
                feedback.Text = "Enter a positive start number.";
            }
        };
        var align = new Button { Content = "Toggle first item alignment", Foreground = Brushes.Black, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(4) };
        align.Click += (_, _) =>
        {
            if (FindList(editor.Document.Blocks)?.ListItems.FirstListItem is { } first)
            {
                Block.SetTextAlignment(first, first.TextAlignment == TextAlignment.Left ? TextAlignment.Center : TextAlignment.Left);
            }
        };
        var inset = new Button { Content = "Toggle list inset", Foreground = Brushes.Black, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(4) };
        inset.Click += (_, _) =>
        {
            if (FindList(editor.Document.Blocks) is { } list)
            {
                var padding = list.Padding;
                list.Padding = new Thickness(padding.Left == 24 ? 0 : 24, padding.Top, padding.Right, padding.Bottom);
            }
        };
        var rightInset = new Button { Content = "Toggle right inset", Foreground = Brushes.Black, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(4) };
        rightInset.Click += (_, _) =>
        {
            if (FindList(editor.Document.Blocks) is { } list)
            {
                var padding = list.Padding;
                list.Padding = new Thickness(padding.Left, padding.Top, padding.Right == 24 ? 0 : 24, padding.Bottom);
            }
        };
        var verticalInset = new Button { Content = "Toggle vertical inset", Foreground = Brushes.Black, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(4) };
        verticalInset.Click += (_, _) =>
        {
            if (FindList(editor.Document.Blocks) is { } list)
            {
                var padding = list.Padding;
                var value = padding.Top == 16 ? 0 : 16;
                list.Padding = new Thickness(padding.Left, value, padding.Right, value);
            }
        };
        var controls = new WrapPanel();
        controls.Children.Add(roundTrip);
        controls.Children.Add(number);
        controls.Children.Add(apply);
        controls.Children.Add(feedback);
        controls.Children.Add(align);
        controls.Children.Add(inset);
        controls.Children.Add(rightInset);
        controls.Children.Add(verticalInset);
        var content = new DockPanel { Margin = new Thickness(18) };
        DockPanel.SetDock(controls, Dock.Top);
        content.Children.Add(controls);
        content.Children.Add(editor);
        _listExample = new Window
        {
            Title = "Nexus Operations · inspection checklist",
            Owner = this,
            Width = 640,
            Height = 400,
            Content = content,
        };
        _listExample.Closed += (_, _) => _listExample = null;
        _listExample.Show();
    }

    private static System.Windows.Documents.List? FindList(BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            if (block is System.Windows.Documents.List list)
            {
                return list;
            }

            if (block is Section section && FindList(section.Blocks) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }

    private void EditRequested(object? sender, RichTextRibbonEventArgs e)
    {
        var selection = _editor.Selection;
        switch (e.Operation)
        {
            case "Cut": _editor.Cut(); break;
            case "Copy": _editor.Copy(); break;
            case "Paste": _editor.Paste(); break;
            case "Undo": _editor.Undo(); break;
            case "Redo": _editor.Redo(); break;
            case "SelectAll": _editor.SelectAll(); break;
            case "Restore": RestoreDemo(); break;
            case "Bold": selection.ApplyPropertyValue(TextElement.FontWeightProperty, Equals(selection.GetPropertyValue(TextElement.FontWeightProperty), FontWeights.Bold) ? FontWeights.Normal : FontWeights.Bold); break;
            case "Italic": selection.ApplyPropertyValue(TextElement.FontStyleProperty, Equals(selection.GetPropertyValue(TextElement.FontStyleProperty), FontStyles.Italic) ? FontStyles.Normal : FontStyles.Italic); break;
            case "Underline": selection.ApplyPropertyValue(Inline.TextDecorationsProperty, selection.GetPropertyValue(Inline.TextDecorationsProperty) is TextDecorationCollection { Count: > 0 } ? new TextDecorationCollection() : TextDecorations.Underline); break;
            case "FontFamily": selection.ApplyPropertyValue(TextElement.FontFamilyProperty, new FontFamily(e.Value!)); break;
            case "FontSize": selection.ApplyPropertyValue(TextElement.FontSizeProperty, double.Parse(e.Value!, CultureInfo.InvariantCulture)); break;
            case "Foreground": selection.ApplyPropertyValue(TextElement.ForegroundProperty, ColorBrush(e.Value)); break;
            case "Background": selection.ApplyPropertyValue(TextElement.BackgroundProperty, ColorBrush(e.Value)); break;
            case "Alignment": selection.ApplyPropertyValue(Block.TextAlignmentProperty, Enum.Parse<TextAlignment>(e.Value!)); break;
            case "Image": _ = new InlineUIContainer(CreateImage(), _editor.CaretPosition); break;
            case "Hyperlink": _ = new Hyperlink(new Run("Operations handbook"), _editor.CaretPosition) { NavigateUri = new Uri("https://example.com/operations") }; break;
        }

        _status.Text = e.Operation + " · " + (selection.IsEmpty ? "Formatting applies to future input at the caret." : "Formatting applies to the selected text.");
        _editor.Focus();
    }

    private static SolidColorBrush ColorBrush(string? name) => name switch
    {
        "Blue" => Brushes.Blue,
        "Green" => Brushes.Green,
        "Red" => Brushes.Red,
        "Purple" => Brushes.Purple,
        "Yellow" => Brushes.Yellow,
        "LightBlue" => Brushes.LightBlue,
        "LightGreen" => Brushes.LightGreen,
        "Transparent" => Brushes.Transparent,
        _ => Brushes.Black,
    };

    private void RestoreDemo()
    {
        var document = new FlowDocument { FontFamily = new FontFamily("Segoe UI"), FontSize = 16 };
        document.Blocks.Add(new Paragraph(new Run("OPERATIONS FIELD REPORT") { FontSize = 32, FontWeight = FontWeights.Bold, Foreground = Brushes.DarkBlue }));
        document.Blocks.Add(new Paragraph(new Run("Select any text to format it, or place the caret and set the formatting for your next sentence. Use keyboard selection, copy/paste, undo and redo.")));
        var emphasis = new Paragraph();
        emphasis.Inlines.Add(new Bold(new Run("Bold: incident summary. ")));
        emphasis.Inlines.Add(new Italic(new Run("Italic: operator observation. ")));
        emphasis.Inlines.Add(new Underline(new Run("Underline: follow-up required.")));
        document.Blocks.Add(emphasis);
        var colors = new Paragraph();
        colors.Inlines.Add(new Run("Blue foreground. ") { Foreground = Brushes.Blue });
        colors.Inlines.Add(new Run("Highlighted handover. ") { Background = Brushes.Yellow });
        colors.Inlines.Add(new Run("Large Georgia heading.") { FontFamily = new FontFamily("Georgia"), FontSize = 24 });
        document.Blocks.Add(colors);
        document.Blocks.Add(new Paragraph(new Run("Centered shift summary")) { TextAlignment = TextAlignment.Center });
        document.Blocks.Add(new Paragraph(new Run("Right-aligned approval")) { TextAlignment = TextAlignment.Right });
        document.Blocks.Add(new Paragraph(new Run("Justified report text wraps across the document width. Every paragraph can be aligned independently, including selections that span multiple paragraphs. Resize this window to inspect wrapping and the document's scroll behavior.")) { TextAlignment = TextAlignment.Justify });
        var media = new Paragraph();
        media.Inlines.Add(new Run("Embedded status image: "));
        media.Inlines.Add(new InlineUIContainer(CreateImage()));
        media.Inlines.Add(new LineBreak());
        media.Inlines.Add(new Hyperlink(new Run("Operations handbook")) { NavigateUri = new Uri("https://example.com/operations") });
        document.Blocks.Add(media);
        document.Blocks.Add(new Paragraph(new Run("Unicode handover: café · Δ pressure · 日本語 · 👩🏽‍🚀 · e\u0301. Clipboard and stream snapshots preserve the supported document content.")));
        for (var index = 1; index <= 40; index++)
        {
            document.Blocks.Add(new Paragraph(new Run($"{index:00} · Inspection record: cooling loop stable, service access clear, operator notes ready for the next shift. Edit this report and try each stream format.")));
        }

        _editor.Document = document;
        _status.Text = "Ready · Images are embedded locally. The handbook link is sample content. Save a snapshot, edit, then load it to compare each supported format.";
    }

    private static Image CreateImage()
    {
        const int width = 144;
        const int height = 48;
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
        {
            writer.Write((ushort)0x4D42);
            writer.Write(54 + (width * height * 3));
            writer.Write(0);
            writer.Write(54);
            writer.Write(40);
            writer.Write(width);
            writer.Write(height);
            writer.Write((ushort)1);
            writer.Write((ushort)24);
            writer.Write(0);
            writer.Write(width * height * 3);
            writer.Write(2835);
            writer.Write(2835);
            writer.Write(0);
            writer.Write(0);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var amber = x > 100 || (x > 16 && x < 40 && y > 12 && y < 36);
                    writer.Write(amber ? (byte)32 : (byte)160);
                    writer.Write(amber ? (byte)190 : (byte)85);
                    writer.Write(amber ? (byte)245 : (byte)30);
                }
            }
        }

        stream.Position = 0;
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        return new Image { Source = bitmap, Width = width, Height = height };
    }

    private void SaveSnapshot(object sender, RoutedEventArgs e)
    {
        if (_format.SelectedItem is not string format) return;
        var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
        if (!range.CanSave(format))
        {
            _status.Text = format + " stream serialization is unavailable on this backend.";
            return;
        }

        using var stream = new MemoryStream();
        range.Save(stream, format);
        _saved = stream.ToArray();
        _savedFormat = format;
        _status.Text = $"Saved {format}: {_saved.Length:N0} bytes. Text formats preserve plain text; rich formats preserve the features supported by their codecs.";
    }

    private void LoadSnapshot(object sender, RoutedEventArgs e)
    {
        if (_saved is null || _savedFormat is null)
        {
            _status.Text = "Save a snapshot before loading it.";
            return;
        }

        using var stream = new MemoryStream(_saved, false);
        new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd).Load(stream, _savedFormat);
        _status.Text = $"Loaded {_savedFormat} snapshot · Undo restores the preceding content.";
        _editor.Focus();
    }

    private void InspectFormats(object sender, RoutedEventArgs e)
    {
        var results = new List<string>();
        var range = new TextRange(_editor.Document.ContentStart, _editor.Document.ContentEnd);
        var transfer = new DataObject();
        transfer.SetData(DataFormats.UnicodeText, range.Text, false);
        foreach (var format in new[] { DataFormats.Text, DataFormats.UnicodeText, DataFormats.Rtf, DataFormats.Html, DataFormats.Xaml, DataFormats.XamlPackage })
        {
            if (!range.CanSave(format))
            {
                results.Add(format + ": unavailable");
                continue;
            }

            using var stream = new MemoryStream();
            range.Save(stream, format);
            stream.Position = 0;
            if (format == DataFormats.Rtf)
            {
                using var reader = new StreamReader(stream, System.Text.Encoding.ASCII, true, 1024, leaveOpen: true);
                transfer.SetData(format, reader.ReadToEnd(), false);
                stream.Position = 0;
            }

            var copy = new FlowDocument();
            new TextRange(copy.ContentStart, copy.ContentEnd).Load(stream, format);
            results.Add($"{format}: {stream.Length:N0} bytes, loaded {new TextRange(copy.ContentStart, copy.ContentEnd).Text.Length:N0} characters");
        }

        if (transfer.TryGetData<string>(DataFormats.UnicodeText, false, out var plainText))
        {
            results.Add($"Transfer formats {string.Join(", ", transfer.GetFormats(false))} · plain text {plainText.Length:N0} characters");
        }

        _status.Text = string.Join(" · ", results);
    }

    private void WindowClosed(object? sender, EventArgs e)
    {
        _saved = null;
        _savedFormat = null;
    }
}
