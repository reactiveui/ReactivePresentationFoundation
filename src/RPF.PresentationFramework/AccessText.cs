// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Displays text and registers the first unescaped underscore mnemonic.</summary>
[Markup.ContentProperty(nameof(Text))]
public class AccessText : FrameworkElement, Markup.IAddChild
{
    /// <summary>Identifies the source text.</summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(AccessText),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                static (owner, args) => ((AccessText)owner).UpdateText((string?)args.NewValue)));

    /// <summary>Identifies the font family.</summary>
    public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(typeof(AccessText));

    /// <summary>Identifies the font style.</summary>
    public static readonly DependencyProperty FontStyleProperty = TextElement.FontStyleProperty.AddOwner(typeof(AccessText));

    /// <summary>Identifies the font weight.</summary>
    public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(typeof(AccessText));

    /// <summary>Identifies the font stretch.</summary>
    public static readonly DependencyProperty FontStretchProperty = TextElement.FontStretchProperty.AddOwner(typeof(AccessText));

    /// <summary>Identifies the font size.</summary>
    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(AccessText));

    /// <summary>Identifies the foreground brush.</summary>
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(AccessText));

    /// <summary>Identifies the background brush.</summary>
    public static readonly DependencyProperty BackgroundProperty =
        TextElement.BackgroundProperty.AddOwner(
            typeof(AccessText),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, ForwardProperty));

    /// <summary>Identifies text decorations.</summary>
    public static readonly DependencyProperty TextDecorationsProperty = Inline.TextDecorationsProperty.AddOwner(typeof(AccessText), CreateDecorationsMetadata());

    /// <summary>Identifies text effects.</summary>
    public static readonly DependencyProperty TextEffectsProperty = TextElement.TextEffectsProperty.AddOwner(typeof(AccessText), CreateEffectsMetadata());

    /// <summary>Identifies line height.</summary>
    public static readonly DependencyProperty LineHeightProperty = Block.LineHeightProperty.AddOwner(typeof(AccessText));

    /// <summary>Identifies line stacking.</summary>
    public static readonly DependencyProperty LineStackingStrategyProperty = Block.LineStackingStrategyProperty.AddOwner(typeof(AccessText));

    /// <summary>Identifies text alignment.</summary>
    public static readonly DependencyProperty TextAlignmentProperty = Block.TextAlignmentProperty.AddOwner(typeof(AccessText));

    /// <summary>Identifies text trimming.</summary>
    public static readonly DependencyProperty TextTrimmingProperty =
        TextBlock.TextTrimmingProperty.AddOwner(
            typeof(AccessText),
            new FrameworkPropertyMetadata(TextTrimming.None, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, ForwardProperty));

    /// <summary>Identifies text wrapping.</summary>
    public static readonly DependencyProperty TextWrappingProperty =
        TextBlock.TextWrappingProperty.AddOwner(
            typeof(AccessText),
            new FrameworkPropertyMetadata(TextWrapping.NoWrap, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, ForwardProperty));

    /// <summary>Identifies the baseline offset.</summary>
    public static readonly DependencyProperty BaselineOffsetProperty = TextBlock.BaselineOffsetProperty.AddOwner(typeof(AccessText), new FrameworkPropertyMetadata(ForwardProperty));

    /// <summary>The mnemonic run, when present.</summary>
    private Run? _accessKey;

    /// <summary>The exposed run containing the private mnemonic text.</summary>
    private Run? _accessKeyRun;

    /// <summary>The retained marker's position after literal underscore unescaping.</summary>
    private int _accessKeyPosition;

    /// <summary>The previously registered text element.</summary>
    private string? _registeredKey;

    /// <summary>Prevents recursive processing while transforming the inline graph.</summary>
    private bool _updatingText;

    /// <summary>Whether the retained key still has a physical mnemonic scope.</summary>
    private bool _hasPhysicalAccessKey;

/// <summary>Gets the first UTF-16 character of the mnemonic.</summary>
    public char AccessKey => _accessKey is { Text.Length: > 0 } ? _accessKey.Text[0] : '\0';

#nullable disable annotations

    /// <summary>Gets or sets the source text.</summary>
    [DefaultValue("")]
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    /// <summary>Gets or sets the font family.</summary>
    [Localizability(LocalizationCategory.Font, Modifiability = Modifiability.Unmodifiable)]
    public FontFamily FontFamily { get => (FontFamily)GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }

    /// <summary>Gets or sets the font style.</summary>
    public FontStyle FontStyle { get => (FontStyle)GetValue(FontStyleProperty); set => SetValue(FontStyleProperty, value); }

    /// <summary>Gets or sets the font weight.</summary>
    public FontWeight FontWeight { get => (FontWeight)GetValue(FontWeightProperty); set => SetValue(FontWeightProperty, value); }

    /// <summary>Gets or sets the font stretch.</summary>
    public FontStretch FontStretch { get => (FontStretch)GetValue(FontStretchProperty); set => SetValue(FontStretchProperty, value); }

    /// <summary>Gets or sets the font size.</summary>
    [TypeConverter(typeof(FontSizeConverter))]
    [Localizability(LocalizationCategory.None)]
    public double FontSize { get => (double)GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); }

    /// <summary>Gets or sets the foreground brush.</summary>
    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    /// <summary>Gets or sets the background brush.</summary>
    public Brush Background { get => (Brush)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets or sets text decorations.</summary>
    public TextDecorationCollection TextDecorations { get => (TextDecorationCollection)GetValue(TextDecorationsProperty); set => SetValue(TextDecorationsProperty, value); }

    /// <summary>Gets or sets text effects.</summary>
    public TextEffectCollection TextEffects { get => (TextEffectCollection)GetValue(TextEffectsProperty); set => SetValue(TextEffectsProperty, value); }

    /// <summary>Gets or sets line height.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight { get => (double)GetValue(LineHeightProperty); set => SetValue(LineHeightProperty, value); }

    /// <summary>Gets or sets line stacking.</summary>
    public LineStackingStrategy LineStackingStrategy { get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty); set => SetValue(LineStackingStrategyProperty, value); }

    /// <summary>Gets or sets text alignment.</summary>
    public TextAlignment TextAlignment { get => (TextAlignment)GetValue(TextAlignmentProperty); set => SetValue(TextAlignmentProperty, value); }

    /// <summary>Gets or sets text trimming.</summary>
    public TextTrimming TextTrimming { get => (TextTrimming)GetValue(TextTrimmingProperty); set => SetValue(TextTrimmingProperty, value); }

    /// <summary>Gets or sets text wrapping.</summary>
    public TextWrapping TextWrapping { get => (TextWrapping)GetValue(TextWrappingProperty); set => SetValue(TextWrappingProperty, value); }

    /// <summary>Gets or sets the baseline offset.</summary>
    public double BaselineOffset { get => (double)GetValue(BaselineOffsetProperty); set => SetValue(BaselineOffsetProperty, value); }
#nullable restore annotations

    /// <summary>Gets the text renderer.</summary>
    internal TextBlock TextBlock
    {
        get
        {
            if (field is null)
            {
                field = new() { AccessTextOwner = this };
                AddVisualChild(field);
            }

            return field;
        }
    }

    /// <summary>Gets the logical inline content.</summary>
    protected internal override IEnumerator LogicalChildren => TextBlock.Inlines.GetEnumerator();

    /// <summary>Gets the composed visual count.</summary>
    protected override int VisualChildrenCount => 1;

    /// <summary>Finds the private mnemonic interval in an exposed run's text.</summary>
    /// <param name="run">The source run.</param>
    /// <param name="position">The marker's current position.</param>
    /// <param name="length">The mnemonic text element length.</param>
    /// <returns>Whether this run contains the retained mnemonic marker.</returns>
    internal bool TryGetRenderingMnemonic(Run run, out int position, out int length)
    {
        position = _accessKeyPosition;
        length = _accessKey?.Text.Length ?? 0;
        return _hasPhysicalAccessKey && ReferenceEquals(run, _accessKeyRun) && position < run.PhysicalText.Length &&
            run.PhysicalText[position] == '_' && length <= run.PhysicalText.Length - position - 1;
    }

    /// <summary>Updates the key text and marker after editing its private physical scope.</summary>
    /// <param name="run">The exposed outer scope whose content changed.</param>
    /// <param name="position">The new marker offset.</param>
    /// <param name="text">The surviving mnemonic text.</param>
    internal void UpdatePhysicalAccessKey(Run run, int position, string text)
    {
        if (!_hasPhysicalAccessKey || !ReferenceEquals(run, _accessKeyRun))
        {
            return;
        }

        _accessKeyPosition = position;
        _accessKey!.Text = text;
        if (string.Equals(_registeredKey, text, StringComparison.Ordinal))
        {
            return;
        }

        if (_registeredKey is not null)
        {
            AccessKeyManager.Unregister(_registeredKey, this);
        }

        _registeredKey = text.Length == 0 ? null : text;
        if (_registeredKey is null)
        {
            return;
        }

        AccessKeyManager.Register(_registeredKey, this);
    }

    /// <summary>Retains the cached AccessKey after replacing its exposed outer Run text.</summary>
    /// <param name="run">The scope whose private content is being removed.</param>
    /// <returns>Whether a user edit removed the private physical mnemonic scope.</returns>
    internal bool InvalidatePhysicalAccessKey(Run run)
    {
        if (!ReferenceEquals(run, _accessKeyRun))
        {
            return true;
        }

        if (_updatingText)
        {
            return false;
        }

        _hasPhysicalAccessKey = false;
        return true;
    }

    /// <summary>Processes committed text content mutations.</summary>
    internal void OnTextContentChanged()
    {
        if (_updatingText)
        {
            return;
        }

        _updatingText = true;
        try
        {
            ProcessInlines(TextBlock.Inlines);
        }
        finally
        {
            _updatingText = false;
        }
    }

    /// <summary>Returns the composed renderer.</summary>
    /// <param name="index">The visual index.</param>
    /// <returns>The renderer.</returns>
    protected override Visual GetVisualChild(int index) => index == 0 ? TextBlock : throw new ArgumentOutOfRangeException(
        nameof(index),
        index,
        "Specified index is out of range or child at index is null. Do not call this method if VisualChildrenCount returns zero, indicating that the Visual has no children.");

    /// <summary>Measures the text renderer.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size.</returns>
    protected sealed override Size MeasureOverride(Size availableSize)
    {
        TextBlock.Measure(availableSize);
        return TextBlock.DesiredSize;
    }

    /// <summary>Arranges the text renderer.</summary>
    /// <param name="finalSize">The allocated size.</param>
    /// <returns>The size occupied by the arranged renderer.</returns>
    protected sealed override Size ArrangeOverride(Size finalSize)
    {
        TextBlock.Arrange(new(finalSize));
        return finalSize;
    }

    /// <inheritdoc/>
    void Markup.IAddChild.AddChild(object value)
    {
        if (value is Run run)
        {
            run.DetachAccessTextMnemonicForMove();
        }

        if (value is not Inline { PhysicalParent: TextBlock previousHost } inline)
        {
            ((Markup.IAddChild)TextBlock).AddChild(value);
            return;
        }

        _updatingText = true;
        try
        {
            _ = previousHost.Inlines.Remove(inline);
            ((Markup.IAddChild)TextBlock).AddChild(value);
        }
        finally
        {
            _updatingText = false;
        }
    }

    /// <inheritdoc/>
    void Markup.IAddChild.AddText(string text) => ((Markup.IAddChild)TextBlock).AddText(text);

    /// <summary>Finds an underscore that introduces a mnemonic text element.</summary>
    /// <param name="text">The physical run text.</param>
    /// <returns>The marker position, or minus one.</returns>
    private static int FindMarker(string text)
    {
        for (var index = 0; index < text.Length - 1; index++)
        {
            if (text[index] != '_')
            {
                continue;
            }

            if (text[index + 1] != '_')
            {
                return index;
            }

            index++;
        }

        return -1;
    }

    /// <summary>Forwards noninherited renderer properties.</summary>
    /// <param name="owner">The access-text owner.</param>
    /// <param name="args">The committed property change.</param>
    private static void ForwardProperty(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((AccessText)owner).TextBlock.SetValue(args.Property, args.NewValue);

    /// <summary>Creates mutable per-instance decorations.</summary>
    /// <returns>The property metadata.</returns>
    private static FrameworkPropertyMetadata CreateDecorationsMetadata()
    {
        var metadata = new FrameworkPropertyMetadata(ForwardProperty) { AffectsRender = true };
        metadata.SetDefaultFrom(PropertyMetadata.CreateFreezableDefault(TextDecorationCollection.Empty));
        return metadata;
    }

    /// <summary>Creates mutable per-instance effects.</summary>
    /// <returns>The property metadata.</returns>
    private static FrameworkPropertyMetadata CreateEffectsMetadata()
    {
        var metadata = new FrameworkPropertyMetadata(ForwardProperty) { AffectsRender = true };
        metadata.SetDefaultFrom(PropertyMetadata.CreateFreezableDefault(TextEffectCollection.Empty));
        return metadata;
    }

    /// <summary>Replaces the physical content without changing the source property.</summary>
    /// <param name="text">The new source.</param>
    private void UpdateText(string? text)
    {
        _updatingText = true;
        try
        {
            _accessKey = null;
            _accessKeyRun = null;
            TextBlock.Inlines.Clear();
            TextBlock.Inlines.Add(new Run(text ?? string.Empty));
        }
        finally
        {
            _updatingText = false;
        }

        OnTextContentChanged();
    }

    /// <summary>Locates the first unescaped marker and unescapes literal underscores.</summary>
    /// <param name="inlines">The current inline scope.</param>
    private void ProcessInlines(InlineCollection inlines)
    {
        foreach (var inline in inlines.SnapshotItems())
        {
            if (inline is Span span)
            {
                ProcessInlines(span.Inlines);
                continue;
            }

            if (inline is not Run run)
            {
                continue;
            }

            var text = run.Text;
            var marker = _accessKey is null ? FindMarker(text) : -1;

            if (marker >= 0)
            {
                var key = StringInfo.GetNextTextElement(text, marker + 1);
                _accessKey = new(key);
                _hasPhysicalAccessKey = true;
                _accessKeyRun = run;
                _accessKeyPosition = text[..marker].Replace("__", "_", StringComparison.Ordinal).Length;
                if (_registeredKey is not null)
                {
                    AccessKeyManager.Unregister(_registeredKey, this);
                }

                AccessKeyManager.Register(key, this);
                _registeredKey = key;
            }

            run.Text = text.Replace("__", "_", StringComparison.Ordinal);
            _ = run.GetAccessTextMnemonic(out _, out _);
        }
    }
}
