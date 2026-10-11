// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Positions child elements consecutively, wrapping them to additional lines.</summary>
public class WrapPanel : Panel
{
    /// <summary>Identifies the layout direction.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(WrapPanel),
        new(Orientation.Horizontal),
        static value => value is Orientation.Horizontal or Orientation.Vertical);

    /// <summary>Identifies the uniform child width.</summary>
    public static readonly DependencyProperty ItemWidthProperty = DependencyProperty.Register(
        nameof(ItemWidth),
        typeof(double),
        typeof(WrapPanel),
        new(double.NaN),
        IsValidItemDimension);

    /// <summary>Identifies the uniform child height.</summary>
    public static readonly DependencyProperty ItemHeightProperty = DependencyProperty.Register(
        nameof(ItemHeight),
        typeof(double),
        typeof(WrapPanel),
        new(double.NaN),
        IsValidItemDimension);

    /// <summary>Gets or sets the layout direction.</summary>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty)!; set => SetValue(OrientationProperty, value); }

    /// <summary>Gets or sets the uniform width assigned to each child, or <see cref="double.NaN"/> to use its desired width.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double ItemWidth { get => (double)GetValue(ItemWidthProperty)!; set => SetValue(ItemWidthProperty, value); }

    /// <summary>Gets or sets the uniform height assigned to each child, or <see cref="double.NaN"/> to use its desired height.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double ItemHeight { get => (double)GetValue(ItemHeightProperty)!; set => SetValue(ItemHeightProperty, value); }

    /// <summary>Invalidates layout when a wrap property changes.</summary>
    /// <param name="e">The changed property.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != OrientationProperty && e.Property != ItemWidthProperty && e.Property != ItemHeightProperty)
        {
            return;
        }

        InvalidateMeasure();
    }

    /// <summary>Measures children and computes the desired wrapped extent.</summary>
    /// <param name="availableSize">The available layout space.</param>
    /// <returns>The desired wrapped extent.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var availablePrimary = horizontal ? availableSize.Width : availableSize.Height;
        var fixedWidth = ItemWidth;
        var fixedHeight = ItemHeight;
        var state = default(MeasureState);
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                MeasureChild(enumerator.Current, availableSize, horizontal, availablePrimary, new(fixedWidth, fixedHeight), ref state);
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        CompleteMeasureLine(ref state);
        return horizontal ? new(state.DesiredPrimary, state.DesiredCross) : new(state.DesiredCross, state.DesiredPrimary);
    }

    /// <summary>Arranges children into lines that fit the final extent.</summary>
    /// <param name="finalSize">The final layout extent.</param>
    /// <returns>The size the panel used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var availablePrimary = horizontal ? finalSize.Width : finalSize.Height;
        var fixedWidth = ItemWidth;
        var fixedHeight = ItemHeight;
        var lineCrossOffset = 0D;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var first = enumerator.Current;
                var probe = enumerator;
                var itemSize = new ItemSize(fixedWidth, fixedHeight);
                var line = FindLine(ref probe, horizontal, availablePrimary, itemSize);
                ArrangeLine(ref enumerator, first, line, horizontal, lineCrossOffset, itemSize);
                lineCrossOffset += line.Cross;
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return finalSize;
    }

    /// <summary>Accepts NaN or finite nonnegative dimensions.</summary>
    /// <param name="value">The candidate dependency property value.</param>
    /// <returns>Whether the value is a supported item dimension.</returns>
    private static bool IsValidItemDimension(object? value) => value is double dimension && (double.IsNaN(dimension) || (double.IsFinite(dimension) && dimension >= 0));

    /// <summary>Measures one child and adds it to the current desired line.</summary>
    /// <param name="child">The child to measure.</param>
    /// <param name="availableSize">The constraint passed to the child.</param>
    /// <param name="horizontal">Whether lines advance horizontally.</param>
    /// <param name="availablePrimary">The maximum line extent.</param>
    /// <param name="itemSize">The uniform dimensions, or NaN for desired dimensions.</param>
    /// <param name="state">The accumulated measure state.</param>
    private static void MeasureChild(UIElement child, Size availableSize, bool horizontal, double availablePrimary, ItemSize itemSize, ref MeasureState state)
    {
        child.Measure(new(double.IsNaN(itemSize.Width) ? availableSize.Width : itemSize.Width, double.IsNaN(itemSize.Height) ? availableSize.Height : itemSize.Height));
        var width = double.IsNaN(itemSize.Width) ? child.DesiredSize.Width : itemSize.Width;
        var height = double.IsNaN(itemSize.Height) ? child.DesiredSize.Height : itemSize.Height;
        var primary = horizontal ? width : height;
        var cross = horizontal ? height : width;
        if (state.ChildCount > 0 && state.LinePrimary + primary > availablePrimary)
        {
            CompleteMeasureLine(ref state);
        }

        state.LinePrimary += primary;
        state.LineCross = Math.Max(state.LineCross, cross);
        state.ChildCount++;
    }

    /// <summary>Adds the current line to the desired extent and clears its accumulators.</summary>
    /// <param name="state">The accumulated measure state.</param>
    private static void CompleteMeasureLine(ref MeasureState state)
    {
        state.DesiredPrimary = Math.Max(state.DesiredPrimary, state.LinePrimary);
        state.DesiredCross += state.LineCross;
        state.LinePrimary = 0;
        state.LineCross = 0;
        state.ChildCount = 0;
    }

    /// <summary>Finds the children and cross extent that fit on the current line.</summary>
    /// <param name="probe">A copy of the child enumerator used to inspect the line.</param>
    /// <param name="horizontal">Whether lines advance horizontally.</param>
    /// <param name="availablePrimary">The maximum line extent.</param>
    /// <param name="itemSize">The uniform dimensions, or NaN for desired dimensions.</param>
    /// <returns>The extent and child count for the line.</returns>
    private static ArrangeLineState FindLine(ref UIElementCollection.LayoutEnumerator probe, bool horizontal, double availablePrimary, ItemSize itemSize)
    {
        var line = default(ArrangeLineState);
        do
        {
            var child = probe.Current;
            var width = double.IsNaN(itemSize.Width) ? child.DesiredSize.Width : itemSize.Width;
            var height = double.IsNaN(itemSize.Height) ? child.DesiredSize.Height : itemSize.Height;
            var primary = horizontal ? width : height;
            var cross = horizontal ? height : width;
            if (line.ChildCount > 0 && line.Primary + primary > availablePrimary)
            {
                break;
            }

            line.Primary += primary;
            line.Cross = Math.Max(line.Cross, cross);
            line.ChildCount++;
        }
        while (probe.MoveNext());

        return line;
    }

    /// <summary>Arranges one line and advances the owning enumerator through its children.</summary>
    /// <param name="enumerator">The child enumerator used by the outer layout pass.</param>
    /// <param name="first">The first child on the line.</param>
    /// <param name="line">The line extent and child count.</param>
    /// <param name="horizontal">Whether lines advance horizontally.</param>
    /// <param name="crossOffset">The line's offset on the cross axis.</param>
    /// <param name="itemSize">The uniform dimensions, or NaN for desired dimensions.</param>
    private static void ArrangeLine(ref UIElementCollection.LayoutEnumerator enumerator, UIElement first, ArrangeLineState line, bool horizontal, double crossOffset, ItemSize itemSize)
    {
        var primaryOffset = 0D;
        var current = first;
        for (var index = 0; index < line.ChildCount; index++)
        {
            var primarySize = ArrangeChild(current, horizontal, crossOffset, line.Cross, primaryOffset, itemSize);
            primaryOffset += primarySize;
            if (index + 1 < line.ChildCount)
            {
                _ = enumerator.MoveNext();
                current = enumerator.Current;
            }
        }
    }

    /// <summary>Arranges a child within its line cell.</summary>
    /// <param name="child">The child to arrange.</param>
    /// <param name="horizontal">Whether lines advance horizontally.</param>
    /// <param name="crossOffset">The line's offset on the cross axis.</param>
    /// <param name="lineCross">The line's cross-axis extent.</param>
    /// <param name="primaryOffset">The child's offset within the line.</param>
    /// <param name="itemSize">The uniform child dimensions, or NaN to use desired dimensions.</param>
    /// <returns>The child's extent along the line.</returns>
    private static double ArrangeChild(UIElement child, bool horizontal, double crossOffset, double lineCross, double primaryOffset, ItemSize itemSize)
    {
        var width = double.IsNaN(itemSize.Width) ? child.DesiredSize.Width : itemSize.Width;
        var height = double.IsNaN(itemSize.Height) ? child.DesiredSize.Height : itemSize.Height;
        if (horizontal)
        {
            child.Arrange(new(primaryOffset, crossOffset, width, lineCross));
            return width;
        }

        child.Arrange(new(crossOffset, primaryOffset, lineCross, height));
        return height;
    }

    /// <summary>Stores uniform child dimensions, using NaN for desired dimensions.</summary>
    private readonly struct ItemSize
    {
        /// <summary>Initializes a new instance of the <see cref="ItemSize"/> struct.</summary>
        /// <param name="width">The uniform width or NaN for the desired width.</param>
        /// <param name="height">The uniform height or NaN for the desired height.</param>
        public ItemSize(double width, double height)
        {
            Width = width;
            Height = height;
        }

        /// <summary>Gets the uniform width or NaN for the desired width.</summary>
        public double Width { get; }

        /// <summary>Gets the uniform height or NaN for the desired height.</summary>
        public double Height { get; }
    }

    /// <summary>Accumulates the current and desired measured line extents.</summary>
    private struct MeasureState
    {
        /// <summary>Gets or sets the current line's primary-axis extent.</summary>
        public double LinePrimary { get; set; }

        /// <summary>Gets or sets the current line's cross-axis extent.</summary>
        public double LineCross { get; set; }

        /// <summary>Gets or sets the largest measured line extent.</summary>
        public double DesiredPrimary { get; set; }

        /// <summary>Gets or sets the total measured cross-axis extent.</summary>
        public double DesiredCross { get; set; }

        /// <summary>Gets or sets the number of children on the current line.</summary>
        public int ChildCount { get; set; }
    }

    /// <summary>Stores the extent and child count of one arranged line.</summary>
    private struct ArrangeLineState
    {
        /// <summary>Gets or sets the line's primary-axis extent.</summary>
        public double Primary { get; set; }

        /// <summary>Gets or sets the line's cross-axis extent.</summary>
        public double Cross { get; set; }

        /// <summary>Gets or sets the number of children in the line.</summary>
        public int ChildCount { get; set; }
    }
}
