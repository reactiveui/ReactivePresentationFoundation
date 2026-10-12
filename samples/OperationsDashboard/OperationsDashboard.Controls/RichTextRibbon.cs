namespace OperationsDashboard.Controls;

/// <summary>Raises editing requests for a host-owned rich text editor.</summary>
public sealed partial class RichTextRibbon : UserControl
{
    /// <summary>Initializes a ribbon with font, paragraph, clipboard, and insertion groups.</summary>
    public RichTextRibbon()
    {
        InitializeComponent();
        Resources[typeof(TextBlock)] = new Style(typeof(TextBlock))
        {
            Setters = { new Setter(TextBlock.ForegroundProperty, Brushes.Black) },
        };

        var groups = new WrapPanel { Margin = new Thickness(8) };
        var clipboard = Group(groups, "Clipboard / history");
        Add(clipboard, "Cut", "Cut");
        Add(clipboard, "Copy", "Copy");
        Add(clipboard, "Paste", "Paste");
        Add(clipboard, "Undo", "Undo");
        Add(clipboard, "Redo", "Redo");
        var font = Group(groups, "Font / future input");
        Choice(font, "FontFamily", ["Segoe UI", "Arial", "Georgia", "Consolas"]);
        Choice(font, "FontSize", ["12", "16", "20", "28", "36"]);
        Add(font, "Bold", "Bold");
        Add(font, "Italic", "Italic");
        Add(font, "Underline", "Underline");
        var color = Group(groups, "Color");
        Choice(color, "Foreground", ["Black", "Blue", "Green", "Red", "Purple"]);
        Choice(color, "Background", ["Transparent", "Yellow", "LightBlue", "LightGreen"]);
        var paragraph = Group(groups, "Paragraph");
        Add(paragraph, "Left", "Alignment", "Left");
        Add(paragraph, "Center", "Alignment", "Center");
        Add(paragraph, "Right", "Alignment", "Right");
        Add(paragraph, "Justify", "Alignment", "Justify");
        var insert = Group(groups, "Insert / document");
        Add(insert, "Image", "Image");
        Add(insert, "Hyperlink", "Hyperlink");
        Add(insert, "Select all", "SelectAll");
        Add(insert, "Restore demo", "Restore");
        Content = new Border { Background = Brushes.WhiteSmoke, Child = groups };
    }

    /// <summary>Occurs when the host should apply an editing operation.</summary>
    public event EventHandler<RichTextRibbonEventArgs>? EditRequested;

    /// <summary>Gets the label template used by report controls.</summary>
    public DataTemplate TextTemplate => (DataTemplate)Resources["RichTextLabel"];

    private static WrapPanel Group(Panel parent, string title)
    {
        var body = new StackPanel { Margin = new Thickness(6) };
        body.Children.Add(new TextBlock { Text = title, Foreground = Brushes.Black, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5) });
        var controls = new WrapPanel();
        body.Children.Add(controls);
        parent.Children.Add(new Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), Child = body, Margin = new Thickness(0, 0, 8, 8) });
        return controls;
    }

    private void Add(Panel group, string label, string operation, string? value = null)
    {
        var button = new Button { Content = label, ContentTemplate = TextTemplate, Foreground = Brushes.Black, Focusable = false, Margin = new Thickness(2), Padding = new Thickness(7, 4, 7, 4) };
        button.Click += (_, _) => EditRequested?.Invoke(this, new(operation, value));
        group.Children.Add(button);
    }

    private void Choice(Panel group, string operation, string[] values)
    {
        var choice = new ComboBox { Width = 105, Foreground = Brushes.Black, Margin = new Thickness(2), ItemsSource = values, ItemTemplate = TextTemplate, SelectedIndex = 0 };
        choice.SelectionChanged += (_, _) =>
        {
            if (choice.SelectedItem is string value)
            {
                EditRequested?.Invoke(this, new(operation, value));
            }
        };
        group.Children.Add(choice);
    }
}

/// <summary>Describes an editing request from the ribbon.</summary>
public sealed class RichTextRibbonEventArgs : EventArgs
{
    /// <summary>Initializes the requested operation and optional value.</summary>
    /// <param name="operation">The editing operation.</param>
    /// <param name="value">The selected formatting value.</param>
    public RichTextRibbonEventArgs(string operation, string? value)
    {
        Operation = operation;
        Value = value;
    }

    /// <summary>Gets the requested editing operation.</summary>
    public string Operation { get; }

    /// <summary>Gets the optional formatting value.</summary>
    public string? Value { get; }
}
