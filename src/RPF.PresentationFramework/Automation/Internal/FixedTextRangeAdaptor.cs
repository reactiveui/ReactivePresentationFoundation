// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextRangeAdaptor.cs.
using System.Globalization;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Controls;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>A range of the text of a fixed document for the UI Automation text pattern.</summary>
internal sealed partial class FixedTextRangeAdaptor : ITextRangeProvider
{
    /// <summary>The adaptor of the text pattern that created the range.</summary>
    private readonly FixedTextAdaptor _adaptor;

    /// <summary>The start of the range.</summary>
    private ITextPointer _start;

    /// <summary>The end of the range.</summary>
    private ITextPointer _end;

    /// <summary>Initializes a new instance of the <see cref="FixedTextRangeAdaptor"/> class.</summary>
    /// <param name="adaptor">The adaptor of the text pattern.</param>
    /// <param name="range">The range.</param>
    internal FixedTextRangeAdaptor(FixedTextAdaptor adaptor, FixedTextRange range)
    {
        _adaptor = adaptor;
        _start = range.Start;
        _end = range.End;
    }

    /// <inheritdoc/>
    public ITextRangeProvider Clone() => new FixedTextRangeAdaptor(_adaptor, new(_start, _end));

    /// <inheritdoc/>
    public bool Compare(ITextRangeProvider range)
    {
        var other = ValidateAndThrow(range);
        var (start, end) = GetNormalizedEnds();
        var (otherStart, otherEnd) = other.GetNormalizedEnds();
        return otherStart.CompareTo(start) == 0 && otherEnd.CompareTo(end) == 0;
    }

    /// <inheritdoc/>
    public int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        var target = ValidateAndThrow(targetRange);
        var (start, end) = GetNormalizedEnds();
        var (targetStart, targetEnd) = target.GetNormalizedEnds();
        var position = endpoint == TextPatternRangeEndpoint.Start ? start : end;
        return position.CompareTo(targetEndpoint == TextPatternRangeEndpoint.Start ? targetStart : targetEnd);
    }

    /// <inheritdoc/>
    public ITextRangeProvider FindText(string text, bool backward, bool ignoreCase)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        var flags = (ignoreCase ? FindFlags.None : FindFlags.MatchCase) | (backward ? FindFlags.FindInReverse : FindFlags.None);
        var found = _adaptor.Container.Find(text, flags, CultureInfo.CurrentCulture, _start, _end);
        return found is { } range ? new FixedTextRangeAdaptor(_adaptor, range) : null!;
    }

    /// <inheritdoc/>
    public double[] GetBoundingRectangles()
    {
        List<double> numbers = [];
        if (_adaptor.GetViewer() is { } viewer && _start.CompareTo(_end) != 0)
        {
            foreach (var page in viewer.GetVisiblePages())
            {
                AddRectangles(viewer, page, numbers);
            }
        }

        return [.. numbers];
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple GetEnclosingElement() => _adaptor.Peer.GetEnclosingProvider()!;

    /// <inheritdoc/>
    public string GetText(int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, -1);

        var text = _adaptor.Container.GetText(new FixedTextRange(_start, _end));
        return maxLength >= 0 && text.Length > maxLength ? text[..maxLength] : text;
    }

    /// <inheritdoc/>
    public void Select() => _adaptor.Container.Select(_start, _end);

    /// <inheritdoc/>
    public void AddToSelection() => throw new InvalidOperationException("The text provider does not support more than one selection.");

    /// <inheritdoc/>
    public void RemoveFromSelection() => throw new InvalidOperationException("The text provider does not support more than one selection.");

    /// <inheritdoc/>
    public void ScrollIntoView(bool alignToTop)
    {
        if (_adaptor.GetViewer() is not { } viewer)
        {
            return;
        }

        // As WPF's TextRangeAdaptor does, the start looks forward into the range and the end backward, and the page is the one the paginator gives the position.
        var pointer = alignToTop ? _start.CreatePointer(LogicalDirection.Forward) : _end.CreatePointer(LogicalDirection.Backward);
        var page = _adaptor.Container.GetPageNumber(pointer);
        if (page == int.MaxValue || viewer.GetVisiblePages().Contains(page))
        {
            return;
        }

        viewer.GoToPage(page + 1);
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetChildren() => [];

    /// <summary>Gets the part of a page that is visible in a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="page">The page index.</param>
    /// <returns>The bounds of the page in screen coordinates, cut to the bounds of the viewer.</returns>
    private static Rect GetVisibleArea(DocumentViewer viewer, int page)
    {
        var element = viewer.GetFixedPage(page)!;
        var pageArea = new Rect(element.PointToScreen(default), element.PointToScreen(new(element.RenderSize.Width, element.RenderSize.Height)));
        var viewerArea = new Rect(viewer.PointToScreen(default), viewer.PointToScreen(new(viewer.RenderSize.Width, viewer.RenderSize.Height)));
        pageArea.Intersect(viewerArea);
        return pageArea;
    }

    /// <summary>Adds a rectangle of one line, cut to the visible area.</summary>
    /// <param name="numbers">Receives the left, top, width and height.</param>
    /// <param name="rectangle">The rectangle in screen coordinates; empty for none.</param>
    /// <param name="visible">The visible area in screen coordinates.</param>
    private static void AddRectangle(List<double> numbers, Rect rectangle, Rect visible)
    {
        if (rectangle.IsEmpty)
        {
            return;
        }

        rectangle.Intersect(visible);
        if (rectangle.IsEmpty)
        {
            return;
        }

        numbers.Add(rectangle.X);
        numbers.Add(rectangle.Y);
        numbers.Add(rectangle.Width);
        numbers.Add(rectangle.Height);
    }

    /// <summary>Gets a range of this provider.</summary>
    /// <param name="range">The range given by a client.</param>
    /// <returns>The range.</returns>
    /// <exception cref="ArgumentNullException">The range is null.</exception>
    /// <exception cref="ArgumentException">The range belongs to another provider or another text.</exception>
    private FixedTextRangeAdaptor ValidateAndThrow(ITextRangeProvider range)
    {
        ArgumentNullException.ThrowIfNull(range);
        return range is FixedTextRangeAdaptor other && ReferenceEquals(other._adaptor.Container, _adaptor.Container)
            ? other
            : throw new ArgumentException("The range belongs to another text provider.", nameof(range));
    }

    /// <summary>Adds the rectangles of the part of the range on a page, in screen coordinates.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="page">The page index.</param>
    /// <param name="numbers">Receives the left, top, width and height of each rectangle.</param>
    private void AddRectangles(DocumentViewer viewer, int page, List<double> numbers)
    {
        if (viewer.GetFixedPage(page) is null)
        {
            return;
        }

        var visible = GetVisibleArea(viewer, page);
        var line = -1;
        var current = Rect.Empty;
        foreach (var highlight in _adaptor.Container.GetHighlights(_start, _end, page))
        {
            var topLeft = highlight.Element.PointToScreen(highlight.Bounds.TopLeft);
            var bottomRight = highlight.Element.PointToScreen(highlight.Bounds.BottomRight);
            var rectangle = new Rect(topLeft, bottomRight);
            if (highlight.Line != line)
            {
                AddRectangle(numbers, current, visible);
                current = rectangle;
                line = highlight.Line;
            }
            else
            {
                current.Union(rectangle);
            }
        }

        AddRectangle(numbers, current, visible);
    }
}
