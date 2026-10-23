// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides text block behavior.</summary>
[Markup.ContentProperty(nameof(Inlines))]
public partial class TextBlock : FrameworkElement
{
    /// <summary>Stores the text property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(TextBlock),
        new FrameworkPropertyMetadata(
            string.Empty,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
            static (owner, args) => ((TextBlock)owner).ReplaceInlineText((string)args.NewValue!),
            static (owner, value) => ((TextBlock)owner).CoerceText(value)));

    /// <summary>Identifies the font family.</summary>
    public static readonly DependencyProperty FontFamilyProperty = Documents.TextElement.FontFamilyProperty.AddOwner(typeof(TextBlock));

    /// <summary>Identifies the font weight.</summary>
    public static readonly DependencyProperty FontWeightProperty = Documents.TextElement.FontWeightProperty.AddOwner(typeof(TextBlock));

    /// <summary>Identifies the font style.</summary>
    public static readonly DependencyProperty FontStyleProperty = Documents.TextElement.FontStyleProperty.AddOwner(typeof(TextBlock));

    /// <summary>Identifies the font stretch.</summary>
    public static readonly DependencyProperty FontStretchProperty = Documents.TextElement.FontStretchProperty.AddOwner(typeof(TextBlock));

    /// <summary>Identifies the font size.</summary>
    public static readonly DependencyProperty FontSizeProperty = Control.FontSizeProperty.AddOwner(typeof(TextBlock));

    /// <summary>Identifies the foreground brush.</summary>
    public static readonly DependencyProperty ForegroundProperty = Control.ForegroundProperty.AddOwner(typeof(TextBlock));

    /// <summary>Identifies effects applied to the text.</summary>
    public static readonly DependencyProperty TextEffectsProperty = Documents.TextElement.TextEffectsProperty.AddOwner(
        typeof(TextBlock),
        new FrameworkPropertyMetadata { AffectsRender = true });

    /// <summary>Identifies line wrapping.</summary>
    public static readonly DependencyProperty TextWrappingProperty = DependencyProperty.Register(
        nameof(TextWrapping),
        typeof(TextWrapping),
        typeof(TextBlock),
        new FrameworkPropertyMetadata(TextWrapping.NoWrap, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        static value => value is TextWrapping.WrapWithOverflow or TextWrapping.NoWrap or TextWrapping.Wrap);

    /// <summary>Stores the laid out lines.</summary>
    private readonly List<string> _lines = [];

    /// <summary>Gets or sets line wrapping.</summary>
    public TextWrapping TextWrapping { get => (TextWrapping)GetValue(TextWrappingProperty)!; set => SetValue(TextWrappingProperty, value); }

    /// <summary>Gets or sets the text.</summary>
    public string Text
    {
        get => (string?)GetValue(TextProperty) ?? string.Empty;
        set
        {
            SetValue(TextProperty, value);
            InvalidateVisual();
        }
    }

    /// <summary>Gets or sets effects applied to the text.</summary>
#nullable disable annotations
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "WPF requires a replaceable TextEffects collection.")]
    public TextEffectCollection TextEffects { get => (TextEffectCollection)GetValue(TextEffectsProperty); set => SetValue(TextEffectsProperty, value); }
#nullable restore annotations

    /// <summary>Gets or sets the font family.</summary>
    public FontFamily FontFamily { get => (FontFamily)GetValue(FontFamilyProperty)!; set => SetValue(FontFamilyProperty, value); }

    /// <summary>Gets or sets the font weight.</summary>
    public FontWeight FontWeight { get => (FontWeight)GetValue(FontWeightProperty)!; set => SetValue(FontWeightProperty, value); }

    /// <summary>Gets or sets the font style.</summary>
    public FontStyle FontStyle { get => (FontStyle)GetValue(FontStyleProperty)!; set => SetValue(FontStyleProperty, value); }

    /// <summary>Gets or sets the font stretch.</summary>
    public FontStretch FontStretch { get => (FontStretch)GetValue(FontStretchProperty)!; set => SetValue(FontStretchProperty, value); }

    /// <summary>Gets or sets the font size.</summary>
    public double FontSize { get => (double?)GetValue(FontSizeProperty) ?? (double?)FontSizeProperty.DefaultMetadata.DefaultValue ?? double.NaN; set => SetValue(FontSizeProperty, value); }

    /// <summary>Gets or sets the foreground.</summary>
    public Brush Foreground { get => (Brush?)GetValue(ForegroundProperty) ?? Brushes.Black; set => SetValue(ForegroundProperty, value); }

    /// <summary>Creates the automation peer for this text block.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.TextBlockAutomationPeer(this);

    /// <summary>Measures the styled lines within the available width.</summary>
    /// <param name="availableSize">The available width and height.</param>
    /// <returns>The text extent.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        LayoutLines(availableSize.Width);
        var typeface = new Typeface(FontFamily, FontStyle, FontWeight, FontStretch);
        var width = 0.0;
        var height = 0.0;
        foreach (var line in _lines)
        {
            var size = TextServices.MeasureFormatted(line.Length == 0 ? " " : line, FontSize, typeface);
            width = Math.Max(width, line.Length == 0 ? 0 : size.Width);
            height += size.Height;
        }

        return new(width, height);
    }

    /// <summary>Draws each line with its requested font face.</summary>
    /// <param name="drawingContext">The drawing target.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        LayoutLines(RenderSize.Width);
        var typeface = new Typeface(FontFamily, FontStyle, FontWeight, FontStretch);
        var y = 0.0;
        foreach (var line in _lines)
        {
            var text = new FormattedText(line, Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, Foreground);
            drawingContext.DrawText(text, new(0, y));
            y += TextServices.MeasureFormatted(line.Length == 0 ? " " : line, FontSize, typeface).Height;
        }
    }

    /// <summary>Invalidates drawing when text appearance changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        InvalidateVisual();
    }

    /// <summary>Splits explicit lines and wraps at word or grapheme boundaries.</summary>
    /// <param name="width">The available line width.</param>
    private void LayoutLines(double width)
    {
        _lines.Clear();
        var typeface = new Typeface(FontFamily, FontStyle, FontWeight, FontStretch);
        foreach (var paragraph in Text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n'))
        {
            if (TextWrapping == TextWrapping.NoWrap || !double.IsFinite(width) || paragraph.Length == 0)
            {
                _lines.Add(paragraph);
                continue;
            }

            WrapParagraph(paragraph, width, typeface);
        }
    }

    /// <summary>Wraps one paragraph at word or grapheme boundaries.</summary>
    /// <param name="paragraph">The explicit line.</param>
    /// <param name="width">The available line width.</param>
    /// <param name="typeface">The requested font face.</param>
    private void WrapParagraph(string paragraph, double width, Typeface typeface)
    {
        var start = 0;
        var end = 0;
        var lastBreak = 0;
        var elements = Globalization.StringInfo.GetTextElementEnumerator(paragraph);
        while (elements.MoveNext())
        {
            var next = elements.ElementIndex + elements.GetTextElement().Length;
            var whitespace = char.IsWhiteSpace(paragraph[next - 1]);
            if (!whitespace && end > start && IsOverflowing(paragraph[start..next], width, typeface))
            {
                var split = GetWrapSplit(start, end, lastBreak);
                if (split > start)
                {
                    _lines.Add(paragraph[start..split].TrimEnd());
                    start = split;
                    lastBreak = 0;
                }
            }

            end = next;
            if (!whitespace)
            {
                continue;
            }

            lastBreak = next;
            if (TextWrapping == TextWrapping.WrapWithOverflow && IsOverflowing(paragraph[start..next], width, typeface))
            {
                _lines.Add(paragraph[start..next]);
                start = next;
            }
        }

        if (start >= paragraph.Length)
        {
            return;
        }

        _lines.Add(paragraph[start..]);
    }

    /// <summary>Finds a permitted boundary before the overflowing text element.</summary>
    /// <param name="start">The current line start.</param>
    /// <param name="end">The preceding text element end.</param>
    /// <param name="lastBreak">The last word boundary.</param>
    /// <returns>The split offset, or zero when overflow is allowed.</returns>
    private int GetWrapSplit(int start, int end, int lastBreak)
    {
        if (lastBreak > start)
        {
            return lastBreak;
        }

        return TextWrapping == TextWrapping.Wrap ? end : 0;
    }

    /// <summary>Determines whether styled text exceeds the line width.</summary>
    /// <param name="text">The line candidate.</param>
    /// <param name="width">The available line width.</param>
    /// <param name="typeface">The requested font face.</param>
    /// <returns>True when the measured text is wider than the line.</returns>
    private bool IsOverflowing(string text, double width, Typeface typeface) =>
        TextServices.MeasureFormatted(text, FontSize, typeface).Width > width;
}
