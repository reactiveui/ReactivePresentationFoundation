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

    /// <summary>Identifies the brush filling the text block's content area.</summary>
    public static readonly DependencyProperty BackgroundProperty = Documents.TextElement.BackgroundProperty.AddOwner(
        typeof(TextBlock),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies decorations added to the text of this element.</summary>
    public static readonly DependencyProperty TextDecorationsProperty = Documents.Inline.TextDecorationsProperty.AddOwner(
        typeof(TextBlock),
        CreateTextDecorationsMetadata());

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

    /// <summary>Gets or sets the brush filling the text block's content area.</summary>
#nullable disable annotations
    public Brush Background { get => (Brush)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }
#nullable restore annotations

    /// <summary>Gets or sets decorations added to the text of this element.</summary>
#nullable disable annotations
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "WPF requires a replaceable TextDecorations collection.")]
    public TextDecorationCollection TextDecorations { get => (TextDecorationCollection)GetValue(TextDecorationsProperty); set => SetValue(TextDecorationsProperty, value); }
#nullable restore annotations

    /// <summary>Creates the automation peer for this text block.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.TextBlockAutomationPeer(this);

    /// <summary>Measures the effective inline formatting and embedded visuals.</summary>
    /// <param name="availableSize">The available width and height.</param>
    /// <returns>The inline content extent.</returns>
    protected override Size MeasureCore(Size availableSize) => MeasureInlineContent(availableSize.Width);

    /// <summary>Positions embedded visuals at their formatted line positions.</summary>
    /// <param name="finalSize">The allocated content size.</param>
    /// <returns>The content allocation retained by the text block.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _ = LayoutInlineContent(finalSize.Width);
        var lines = _inlineLines;
        var revision = _inlineLayoutRevision;
        var generation = _inlineLayoutGeneration;
        foreach (var line in lines)
        {
            foreach (var fragment in line.Fragments)
            {
                if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration)
                {
                    return finalSize;
                }

                if (fragment.Container is { } container && fragment.Child is { } child && ReferenceEquals(container.Child, child) && GetInlineUIContainerVisual(container) is { } island)
                {
                    island.Offset = new(fragment.X, line.Y + line.Baseline + fragment.BaselineDisplacement - fragment.Baseline);
                    child.Arrange(new(0, 0, fragment.Size.Width, fragment.Size.Height));
                }
            }
        }

        return finalSize;
    }

    /// <summary>Draws each text range with its effective font and brush.</summary>
    /// <param name="drawingContext">The drawing target.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        _ = LayoutInlineContent(RenderSize.Width);
        var lines = _inlineLines;
        var revision = _inlineLayoutRevision;
        var generation = _inlineLayoutGeneration;
        if (Background is { } background)
        {
            drawingContext.DrawRectangle(background, null, new(0, 0, RenderSize.Width, RenderSize.Height));
        }

        foreach (var line in lines)
        {
            if (!DrawInlineLine(drawingContext, line, revision, generation))
            {
                return;
            }
        }
    }

    /// <summary>Invalidates drawing when text appearance changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.IsValueChange && !ReferenceEquals(e.Property, BaselineOffsetProperty))
        {
            _inlineLayoutRevision++;
        }

        base.OnPropertyChanged(e);
        if (!e.IsValueChange)
        {
            return;
        }

        InvalidateVisual();
    }
}
