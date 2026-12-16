// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>One laid out block of a flow document: its border box, its box model and its child blocks.</summary>
internal sealed class FlowBlockBox
{
    /// <summary>Initializes a new instance of the <see cref="FlowBlockBox"/> class.</summary>
    /// <param name="kind">What the box shows.</param>
    /// <param name="source">The element the box was made for, or null for the document.</param>
    internal FlowBlockBox(FlowBlockKind kind, DependencyObject? source)
    {
        Kind = kind;
        Source = source;
    }

    /// <summary>Gets what the box shows.</summary>
    internal FlowBlockKind Kind { get; }

    /// <summary>Gets the element the box was made for, or null for the document.</summary>
    internal DependencyObject? Source { get; }

    /// <summary>Gets or sets the border box in document coordinates: the margin box without its margin.</summary>
    internal Rect Bounds { get; set; }

    /// <summary>Gets or sets the resolved margin.</summary>
    internal Thickness Margin { get; set; }

    /// <summary>Gets or sets the resolved border thickness.</summary>
    internal Thickness Border { get; set; }

    /// <summary>Gets or sets the resolved padding.</summary>
    internal Thickness Padding { get; set; }

    /// <summary>Gets or sets the brush that fills the border box, or null.</summary>
    internal Brush? Background { get; set; }

    /// <summary>Gets or sets the brush of the border, or null.</summary>
    internal Brush? BorderBrush { get; set; }

    /// <summary>Gets or sets the first UTF-16 offset of the text of the box.</summary>
    internal int TextStart { get; set; }

    /// <summary>Gets or sets the UTF-16 offset after the text of the box.</summary>
    internal int TextEnd { get; set; }

    /// <summary>Gets or sets the identity of the first line of a paragraph.</summary>
    internal int FirstLine { get; set; }

    /// <summary>Gets or sets the number of lines of a paragraph.</summary>
    internal int LineCount { get; set; }

    /// <summary>Gets or sets the user interface element a block container holds.</summary>
    internal UIElement? Child { get; set; }

    /// <summary>Gets or sets the width that the element of a block container was measured with.</summary>
    internal double ChildAvailableWidth { get; set; }

    /// <summary>Gets or sets the size that the element of a block container reported when it was measured.</summary>
    internal Size ChildSize { get; set; }

    /// <summary>Gets or sets the marker of a list item, or null.</summary>
    internal FlowListMarker? Marker { get; set; }

    /// <summary>Gets or sets the place of a table cell in its table, or null for other boxes.</summary>
    internal FlowTableSpan? Span { get; set; }

    /// <summary>Gets or sets the calculated columns of a table, or null for other boxes.</summary>
    internal FlowTableColumnInfo? Columns { get; set; }

    /// <summary>Gets or sets the UTF-16 offset of the anchor of a floater or figure, which identifies it between layouts of the same document.</summary>
    internal int AnchorOffset { get; set; }

    /// <summary>Gets or sets the top of the line that holds the anchor of a floater or figure.</summary>
    internal double AnchorTop { get; set; }

    /// <summary>Gets or sets the margin box of a figure and the sides that text flows around, in the coordinates of the column the figure was laid out in.</summary>
    internal FlowExclusion AnchorArea { get; set; }

    /// <summary>Gets or sets the zero based index of the column of its page that a figure was laid out in.</summary>
    internal int AnchorColumn { get; set; }

    /// <summary>Gets or sets the ordinal of a floater among the floaters of the document when the paginator may cut it between two lines, or a negative number.</summary>
    internal int FloaterOrdinal { get; set; } = -1;

    /// <summary>Gets or sets the first UTF-16 offset of the content of the whole floater that a piece of it belongs to.</summary>
    internal int FloaterContent { get; set; }

    /// <summary>Gets or sets a value indicating whether the box is a piece of a floater that continues the piece before it in another column.</summary>
    internal bool IsContinuation { get; set; }

    /// <summary>Gets or sets how far the lines of a piece of a floater lie below the same lines of the floater laid out in one piece.</summary>
    internal double PieceDy { get; set; }

    /// <summary>Gets or sets the height of the lines of a paragraph whose layout does not depend on its place, or NaN when it does.</summary>
    internal double LocalHeight { get; set; } = double.NaN;

    /// <summary>Gets or sets the top of the last line of a paragraph with a <see cref="LocalHeight"/>, relative to its content.</summary>
    internal double LocalEndY { get; set; }

    /// <summary>Gets the child boxes in document order.</summary>
    internal List<FlowBlockBox> Children { get; } = [];

    /// <summary>Gets the content box: the border box without its border and padding.</summary>
    internal Rect ContentBounds
    {
        get
        {
            var left = Border.Left + Padding.Left;
            var top = Border.Top + Padding.Top;
            return new(
                Bounds.X + left,
                Bounds.Y + top,
                Math.Max(0, Bounds.Width - left - Border.Right - Padding.Right),
                Math.Max(0, Bounds.Height - top - Border.Bottom - Padding.Bottom));
        }
    }

    /// <summary>Gets the margin box: the border box with its margin.</summary>
    internal Rect MarginBounds => new(
        Bounds.X - Margin.Left,
        Bounds.Y - Margin.Top,
        Bounds.Width + Margin.Left + Margin.Right,
        Bounds.Height + Margin.Top + Margin.Bottom);

    /// <summary>Copies the box and the boxes inside it for the elements of another copy of the same content.</summary>
    /// <param name="elements">The element of the other copy for each element that boxes were made for.</param>
    /// <returns>The copy, or null when an element has no counterpart or the element of a block container does not report the size that the box was laid out with.</returns>
    internal FlowBlockBox? CloneFor(Dictionary<DependencyObject, DependencyObject> elements)
    {
        DependencyObject? source = null;
        if (Source is not null && !elements.TryGetValue(Source, out source))
        {
            return null;
        }

        if (!TryMapChild(elements, out var child))
        {
            return null;
        }

        var copy = new FlowBlockBox(Kind, source)
        {
            Bounds = Bounds,
            Margin = Margin,
            Border = Border,
            Padding = Padding,
            Background = Background,
            BorderBrush = BorderBrush,
            TextStart = TextStart,
            TextEnd = TextEnd,
            FirstLine = FirstLine,
            LineCount = LineCount,
            Child = child,
            ChildAvailableWidth = ChildAvailableWidth,
            ChildSize = ChildSize,
            Marker = Marker,
            Span = Span,
            Columns = Columns,
            AnchorOffset = AnchorOffset,
            AnchorTop = AnchorTop,
            AnchorArea = AnchorArea,
            AnchorColumn = AnchorColumn,
            FloaterOrdinal = FloaterOrdinal,
            FloaterContent = FloaterContent,
            IsContinuation = IsContinuation,
            PieceDy = PieceDy,
            LocalHeight = LocalHeight,
            LocalEndY = LocalEndY,
        };
        copy.Children.Capacity = Children.Count;
        for (var index = 0; index < Children.Count; index++)
        {
            if (Children[index].CloneFor(elements) is not { } inner)
            {
                return null;
            }

            copy.Children.Add(inner);
        }

        return copy;
    }

    /// <summary>Checks whether the user interface elements that the box and the boxes inside it hold still report the sizes that the boxes were laid out with.</summary>
    /// <returns>Whether every element has the size it had; an element that changed since the layout makes the layout of the box out of date.</returns>
    internal bool AreChildrenCurrent()
    {
        if (Child is { } child && !IsMeasuredAsRecorded(child))
        {
            return false;
        }

        for (var index = 0; index < Children.Count; index++)
        {
            if (!Children[index].AreChildrenCurrent())
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the box that was made for an element.</summary>
    /// <param name="source">The element.</param>
    /// <returns>The box, or null when the element has none.</returns>
    internal FlowBlockBox? Find(DependencyObject source)
    {
        if (ReferenceEquals(Source, source))
        {
            return this;
        }

        foreach (var child in Children)
        {
            if (child.Find(source) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Finds the element of another copy that stands in for the user interface element of the box, and measures it as the layout did.</summary>
    /// <param name="elements">The element of the other copy for each element that boxes were made for.</param>
    /// <param name="child">Receives the element, or null when the box holds none.</param>
    /// <returns>Whether the box holds no element, or the other copy has a counterpart that reports the size the box was laid out with.</returns>
    private bool TryMapChild(Dictionary<DependencyObject, DependencyObject> elements, out UIElement? child)
    {
        child = null;
        if (Child is null)
        {
            return true;
        }

        if (!elements.TryGetValue(Child, out var mapped) || mapped is not UIElement counterpart || !IsMeasuredAsRecorded(counterpart))
        {
            return false;
        }

        child = counterpart;
        return true;
    }

    /// <summary>Measures a user interface element of a block container the way the layout did and compares its size with the one the layout recorded.</summary>
    /// <param name="child">The element, or the stand-in that a copy of the document holds for it.</param>
    /// <returns>Whether the element reports the recorded size.</returns>
    private bool IsMeasuredAsRecorded(UIElement child)
    {
        var available = new Size(ChildAvailableWidth, double.PositiveInfinity);
        if (child is FlowMeasureProxy standIn)
        {
            return standIn.MeasureTarget(available) == ChildSize;
        }

        child.Measure(available);
        return child.DesiredSize == ChildSize;
    }
}
