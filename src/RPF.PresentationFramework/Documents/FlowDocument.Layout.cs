// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>Defines the page layout properties, pagination and automation of a flow document.</summary>
public partial class FlowDocument : IDocumentPaginatorSource, IServiceProvider, IAddChild
{
    /// <summary>Identifies the background of the document.</summary>
#nullable disable annotations
    public static new readonly DependencyProperty BackgroundProperty = TextElement.BackgroundProperty.AddOwner(typeof(FlowDocument));

    /// <summary>Identifies the space between columns.</summary>
    public static readonly DependencyProperty ColumnGapProperty = DependencyProperty.Register(
        nameof(ColumnGap),
        typeof(double),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => IsValidColumnSize((double)value));

    /// <summary>Identifies the brush of the rule between columns.</summary>
    public static readonly DependencyProperty ColumnRuleBrushProperty = DependencyProperty.Register(
        nameof(ColumnRuleBrush),
        typeof(Brush),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the width of the rule between columns.</summary>
    public static readonly DependencyProperty ColumnRuleWidthProperty = DependencyProperty.Register(
        nameof(ColumnRuleWidth),
        typeof(double),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => IsValidColumnRuleWidth((double)value));

    /// <summary>Identifies the preferred column width.</summary>
    public static readonly DependencyProperty ColumnWidthProperty = DependencyProperty.Register(
        nameof(ColumnWidth),
        typeof(double),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => IsValidColumnSize((double)value));

    /// <summary>Identifies the flow direction of the document.</summary>
    public static readonly DependencyProperty FlowDirectionProperty = FrameworkElement.FlowDirectionProperty.AddOwner(typeof(FlowDocument));

    /// <summary>Identifies the font family of the document.</summary>
    public static new readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(typeof(FlowDocument));

    /// <summary>Identifies the font size of the document.</summary>
    public static new readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(FlowDocument));

    /// <summary>Identifies the font stretch of the document.</summary>
    public static new readonly DependencyProperty FontStretchProperty = TextElement.FontStretchProperty.AddOwner(typeof(FlowDocument));

    /// <summary>Identifies the font style of the document.</summary>
    public static new readonly DependencyProperty FontStyleProperty = TextElement.FontStyleProperty.AddOwner(typeof(FlowDocument));

    /// <summary>Identifies the font weight of the document.</summary>
    public static new readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(typeof(FlowDocument));

    /// <summary>Identifies the foreground of the document.</summary>
    public static new readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(FlowDocument));

    /// <summary>Identifies whether the column width may grow to fill the page.</summary>
    public static readonly DependencyProperty IsColumnWidthFlexibleProperty = DependencyProperty.Register(
        nameof(IsColumnWidthFlexible),
        typeof(bool),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies whether hyphenation is applied.</summary>
    public static readonly DependencyProperty IsHyphenationEnabledProperty = DependencyProperty.Register(
        nameof(IsHyphenationEnabled),
        typeof(bool),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies whether optimal paragraph layout is applied.</summary>
    public static readonly DependencyProperty IsOptimalParagraphEnabledProperty = DependencyProperty.Register(
        nameof(IsOptimalParagraphEnabled),
        typeof(bool),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the maximum page height.</summary>
    public static readonly DependencyProperty MaxPageHeightProperty = DependencyProperty.Register(
        nameof(MaxPageHeight),
        typeof(double),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(double.PositiveInfinity, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => IsValidMaxPageSize((double)value));

    /// <summary>Identifies the maximum page width.</summary>
    public static readonly DependencyProperty MaxPageWidthProperty = DependencyProperty.Register(
        nameof(MaxPageWidth),
        typeof(double),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(double.PositiveInfinity, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => IsValidMaxPageSize((double)value));

    /// <summary>Identifies the minimum page height.</summary>
    public static readonly DependencyProperty MinPageHeightProperty = DependencyProperty.Register(
        nameof(MinPageHeight),
        typeof(double),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => IsValidMinPageSize((double)value));

    /// <summary>Identifies the minimum page width.</summary>
    public static readonly DependencyProperty MinPageWidthProperty = DependencyProperty.Register(
        nameof(MinPageWidth),
        typeof(double),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => IsValidMinPageSize((double)value));

    /// <summary>Identifies the page height.</summary>
    public static readonly DependencyProperty PageHeightProperty = DependencyProperty.Register(
        nameof(PageHeight),
        typeof(double),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => IsValidPageSize((double)value));

    /// <summary>Identifies the page width.</summary>
    public static readonly DependencyProperty PageWidthProperty = DependencyProperty.Register(
        nameof(PageWidth),
        typeof(double),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => IsValidPageSize((double)value));

    /// <summary>Identifies the padding of a page.</summary>
    public static readonly DependencyProperty PagePaddingProperty = DependencyProperty.Register(
        nameof(PagePadding),
        typeof(Thickness),
        typeof(FlowDocument),
        new FrameworkPropertyMetadata(new Thickness(double.NaN), FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => IsValidPagePadding((Thickness)value));

    /// <summary>Identifies the text alignment of the document.</summary>
    public static readonly DependencyProperty TextAlignmentProperty = Block.TextAlignmentProperty.AddOwner(typeof(FlowDocument));
#nullable restore annotations

    /// <summary>Stores the paginator of the document.</summary>
    private FlowDocumentPaginator? _paginator;

    /// <summary>Gets or sets the background of the document.</summary>
    public new Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets or sets the space between columns.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double ColumnGap { get => (double)GetValue(ColumnGapProperty)!; set => SetValue(ColumnGapProperty, value); }

    /// <summary>Gets or sets the brush of the rule between columns.</summary>
    public Brush? ColumnRuleBrush { get => (Brush?)GetValue(ColumnRuleBrushProperty); set => SetValue(ColumnRuleBrushProperty, value); }

    /// <summary>Gets or sets the width of the rule between columns.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double ColumnRuleWidth { get => (double)GetValue(ColumnRuleWidthProperty)!; set => SetValue(ColumnRuleWidthProperty, value); }

    /// <summary>Gets or sets the preferred column width.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double ColumnWidth { get => (double)GetValue(ColumnWidthProperty)!; set => SetValue(ColumnWidthProperty, value); }

    /// <summary>Gets or sets the flow direction of the document.</summary>
    public FlowDirection FlowDirection { get => (FlowDirection)GetValue(FlowDirectionProperty)!; set => SetValue(FlowDirectionProperty, value); }

    /// <summary>Gets or sets the font family of the document.</summary>
    public new FontFamily FontFamily { get => (FontFamily)GetValue(FontFamilyProperty)!; set => SetValue(FontFamilyProperty, value); }

    /// <summary>Gets or sets the font size of the document.</summary>
    [TypeConverter(typeof(FontSizeConverter))]
    public new double FontSize { get => (double)GetValue(FontSizeProperty)!; set => SetValue(FontSizeProperty, value); }

    /// <summary>Gets or sets the font stretch of the document.</summary>
    public new FontStretch FontStretch { get => (FontStretch)GetValue(FontStretchProperty)!; set => SetValue(FontStretchProperty, value); }

    /// <summary>Gets or sets the font style of the document.</summary>
    public new FontStyle FontStyle { get => (FontStyle)GetValue(FontStyleProperty)!; set => SetValue(FontStyleProperty, value); }

    /// <summary>Gets or sets the font weight of the document.</summary>
    public new FontWeight FontWeight { get => (FontWeight)GetValue(FontWeightProperty)!; set => SetValue(FontWeightProperty, value); }

    /// <summary>Gets or sets the foreground of the document.</summary>
    public new Brush Foreground { get => (Brush)GetValue(ForegroundProperty)!; set => SetValue(ForegroundProperty, value); }

    /// <summary>Gets or sets a value indicating whether the column width may grow to fill the page.</summary>
    public bool IsColumnWidthFlexible { get => (bool)GetValue(IsColumnWidthFlexibleProperty)!; set => SetValue(IsColumnWidthFlexibleProperty, value); }

    /// <summary>Gets or sets a value indicating whether hyphenation is applied.</summary>
    public bool IsHyphenationEnabled { get => (bool)GetValue(IsHyphenationEnabledProperty)!; set => SetValue(IsHyphenationEnabledProperty, value); }

    /// <summary>Gets or sets a value indicating whether optimal paragraph layout is applied.</summary>
    public bool IsOptimalParagraphEnabled { get => (bool)GetValue(IsOptimalParagraphEnabledProperty)!; set => SetValue(IsOptimalParagraphEnabledProperty, value); }

    /// <summary>Gets or sets the maximum page height.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double MaxPageHeight { get => (double)GetValue(MaxPageHeightProperty)!; set => SetValue(MaxPageHeightProperty, value); }

    /// <summary>Gets or sets the maximum page width.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double MaxPageWidth { get => (double)GetValue(MaxPageWidthProperty)!; set => SetValue(MaxPageWidthProperty, value); }

    /// <summary>Gets or sets the minimum page height.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double MinPageHeight { get => (double)GetValue(MinPageHeightProperty)!; set => SetValue(MinPageHeightProperty, value); }

    /// <summary>Gets or sets the minimum page width.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double MinPageWidth { get => (double)GetValue(MinPageWidthProperty)!; set => SetValue(MinPageWidthProperty, value); }

    /// <summary>Gets or sets the page height.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double PageHeight { get => (double)GetValue(PageHeightProperty)!; set => SetValue(PageHeightProperty, value); }

    /// <summary>Gets or sets the page width.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double PageWidth { get => (double)GetValue(PageWidthProperty)!; set => SetValue(PageWidthProperty, value); }

    /// <summary>Gets or sets the padding of a page.</summary>
    public Thickness PagePadding { get => (Thickness)GetValue(PagePaddingProperty)!; set => SetValue(PagePaddingProperty, value); }

    /// <summary>Gets or sets the text alignment of the document.</summary>
    public TextAlignment TextAlignment { get => (TextAlignment)GetValue(TextAlignmentProperty)!; set => SetValue(TextAlignmentProperty, value); }

    /// <inheritdoc/>
    DocumentPaginator IDocumentPaginatorSource.DocumentPaginator => _paginator ??= new(this);

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren => Blocks.GetEnumerator();

    /// <inheritdoc/>
    object? IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        return null;
    }

    /// <inheritdoc/>
    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not Block block)
        {
            throw new ArgumentException($"Cannot add {value.GetType()} to a FlowDocument; only blocks are allowed.", nameof(value));
        }

        Blocks.Add(block);
    }

    /// <inheritdoc/>
    void IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException("A FlowDocument cannot contain text directly.", nameof(text));
    }

    /// <summary>Updates the layout for a new display resolution.</summary>
    /// <param name="newDpiScale">The new scale.</param>
    public void SetDpi(DpiScale newDpiScale)
    {
        _ = newDpiScale;
        NotifyDocumentChanged();
    }

    /// <summary>Gets the height of a line of the document: its line height, or 1.4 times its font size when that is automatic.</summary>
    /// <returns>The line height.</returns>
    internal double GetLineHeightValue() => double.IsNaN(LineHeight) || LineHeight <= 0 ? FontSize * FlowBlockMetrics.LineHeightRatio : LineHeight;

    /// <summary>Computes the margin of a page: automatic sides are one line high.</summary>
    /// <returns>The margin.</returns>
    internal Thickness ComputePageMargin()
    {
        var lineHeight = GetLineHeightValue();
        var padding = PagePadding;
        return new(
            double.IsNaN(padding.Left) ? lineHeight : padding.Left,
            double.IsNaN(padding.Top) ? lineHeight : padding.Top,
            double.IsNaN(padding.Right) ? lineHeight : padding.Right,
            double.IsNaN(padding.Bottom) ? lineHeight : padding.Bottom);
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new DocumentAutomationPeer(this);

    /// <summary>Checks that a column gap or width is not negative.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when the value is valid.</returns>
    private static bool IsValidColumnSize(double value) => double.IsNaN(value) || (value >= 0 && !double.IsInfinity(value));

    /// <summary>Checks that a column rule width is finite and not negative.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when the value is valid.</returns>
    private static bool IsValidColumnRuleWidth(double value) => value >= 0 && !double.IsInfinity(value);

    /// <summary>Checks that a maximum page size is not negative.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when the value is valid.</returns>
    private static bool IsValidMaxPageSize(double value) => !double.IsNaN(value) && value >= 0;

    /// <summary>Checks that a minimum page size is finite and not negative.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when the value is valid.</returns>
    private static bool IsValidMinPageSize(double value) => !double.IsNaN(value) && value >= 0 && !double.IsInfinity(value);

    /// <summary>Checks that a page size is automatic or finite and not negative.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when the value is valid.</returns>
    private static bool IsValidPageSize(double value) => IsValidColumnSize(value);

    /// <summary>Checks that every side of a page padding is automatic or finite and not negative.</summary>
    /// <param name="value">The padding.</param>
    /// <returns>True when the padding is valid.</returns>
    private static bool IsValidPagePadding(Thickness value) =>
        IsValidPageSize(value.Left) && IsValidPageSize(value.Top) && IsValidPageSize(value.Right) && IsValidPageSize(value.Bottom);
}
