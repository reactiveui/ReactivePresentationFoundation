// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextView.cs.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace System.Windows.Documents;

/// <content>The <see cref="ITextView"/> of one page, over the flow positions of the container; it answers as <c>FixedTextView</c> of WPF does.</content>
internal sealed partial class FixedTextView
{
    /// <summary>The height of the caret rectangle of a position that no element holds.</summary>
    private const double DefaultCaretHeight = 10;

    /// <summary>The length of the vertical probe that finds the nearest glyph run of a line, and the steepest slope that it counts as vertical.</summary>
    private const double ProbeLength = 1000;

    /// <summary>One half, the share of the width of a rectangle at which a caret is drawn.</summary>
    private const double Half = 0.5;

    /// <summary>The position at the start of the page.</summary>
    private FixedTextPointer? _start;

    /// <summary>The position at the end of the page.</summary>
    private FixedTextPointer? _end;

    /// <summary>The first flow node of the page when <see cref="_start"/> was made, which tells whether the page was read again since.</summary>
    private FlowNode? _startNode;

    /// <summary>The ranges that the view shows: the whole page.</summary>
    private ReadOnlyCollection<TextSegment>? _textSegments;

    /// <inheritdoc/>
    event EventHandler? ITextView.Updated
    {
        add
        {
        }

        remove
        {
        }
    }

    /// <inheritdoc/>
    UIElement? ITextView.RenderScope => RenderScope;

    /// <inheritdoc/>
    ITextContainer ITextView.TextContainer => container;

    /// <inheritdoc/>
    bool ITextView.IsValid => true;

    /// <inheritdoc/>
    bool ITextView.RendersOwnSelection => true;

    /// <inheritdoc/>
    ReadOnlyCollection<TextSegment> ITextView.TextSegments
    {
        get
        {
            if (_textSegments is null || !ReferenceEquals(_startNode, GetPageStart()))
            {
                _ = Start;
                _textSegments = new([new TextSegment(Start, End, true)]);
            }

            return _textSegments;
        }
    }

    /// <summary>Gets the position at the start of the page, which clings forward.</summary>
    internal FixedTextPointer Start
    {
        get
        {
            var node = GetPageStart();
            if (_start is null || !ReferenceEquals(_startNode, node))
            {
                _startNode = node;
                _start = new(false, LogicalDirection.Forward, container.FixedTextBuilder.GetPageStartFlowPosition(page));
                _end = new(false, LogicalDirection.Backward, container.FixedTextBuilder.GetPageEndFlowPosition(page));
            }

            return _start;
        }
    }

    /// <summary>Gets the position at the end of the page, which clings backward.</summary>
    internal FixedTextPointer End
    {
        get
        {
            _ = Start;
            return _end!;
        }
    }

    /// <summary>Gets a value indicating whether the start of the page is the start of the container.</summary>
    private bool IsContainerStart => Start.CompareTo(((ITextContainer)container).Start) == 0;

    /// <summary>Gets a value indicating whether the end of the page is the end of the container.</summary>
    private bool IsContainerEnd => End.CompareTo(((ITextContainer)container).End) == 0;

    /// <summary>Gets the offset of a character from the start of its caret position, in the units of the glyph run.</summary>
    /// <param name="run">The glyph run.</param>
    /// <param name="charOffset">The index of the character.</param>
    /// <returns>The distance along the run.</returns>
    private static double GetDistanceToCharacter(GlyphRun run, int charOffset)
    {
        var firstChar = charOffset;
        var trailingLength = 0;
        var characterCount = run.Characters?.Count ?? 0;
        if (firstChar == characterCount)
        {
            firstChar--;
            trailingLength = 1;
        }

        return run.GetDistanceFromCaretCharacterHit(new(firstChar, trailingLength));
    }

    /// <summary>Gets the area that the characters of a glyph run element between two indices cover, in the coordinates of the element.</summary>
    /// <param name="glyphs">The element.</param>
    /// <param name="charStart">The index of the first character.</param>
    /// <param name="charEnd">The index behind the last character.</param>
    /// <returns>The area; empty when the element has no glyph run.</returns>
    private static Rect GetGlyphRunDesignRect(Glyphs glyphs, int charStart, int charEnd)
    {
        if (glyphs.ToGlyphRun() is not { } run)
        {
            return Rect.Empty;
        }

        var designRect = run.ComputeAlignmentBox();
        designRect.Offset(run.BaselineOrigin.X, run.BaselineOrigin.Y);
        var charCount = run.Characters?.Count ?? glyphs.UnicodeString?.Length ?? 0;
        charStart = Math.Clamp(charStart, 0, charCount);
        charEnd = Math.Clamp(charEnd, 0, charCount);
        var x1 = GetDistanceToCharacter(run, charStart);
        var x2 = GetDistanceToCharacter(run, charEnd);
        designRect.X = (run.BidiLevel & 1) != 0 ? run.BaselineOrigin.X - x2 : run.BaselineOrigin.X + x1;
        designRect.Width = x2 - x1;
        return designRect;
    }

    /// <summary>Gets the zero-width rectangle of a caret, in the coordinates of the page.</summary>
    /// <param name="transform">The transform from the element to the page.</param>
    /// <param name="origin">The top of the caret in the coordinates of the element.</param>
    /// <param name="height">The height of the caret.</param>
    /// <returns>The rectangle.</returns>
    private static Rect GetTransformedCaretRect(GeneralTransform transform, Point origin, double height)
    {
        var bottom = origin;
        bottom.Y += height;
        _ = transform.TryTransform(origin, out origin);
        _ = transform.TryTransform(bottom, out bottom);
        var caretRect = new Rect(origin, bottom);
        if (caretRect.Width > 0)
        {
            caretRect.X += caretRect.Width * Half;
            caretRect.Width = 0;
        }

        if (caretRect.Height < 1)
        {
            caretRect.Height = 1;
        }

        return caretRect;
    }

    /// <summary>Finds the character of a glyph run that lies at a horizontal offset.</summary>
    /// <param name="glyphs">The element.</param>
    /// <param name="xoffset">The offset in the coordinates of the element.</param>
    /// <param name="charIndex">Receives the index of the character edge.</param>
    /// <param name="edge">Receives the direction in which a position there clings.</param>
    private static void GlyphRunHitTest(Glyphs glyphs, double xoffset, out int charIndex, out LogicalDirection edge)
    {
        charIndex = 0;
        edge = LogicalDirection.Forward;
        if (glyphs.ToGlyphRun() is not { } run)
        {
            return;
        }

        var distance = (run.BidiLevel & 1) != 0 ? run.BaselineOrigin.X - xoffset : xoffset - run.BaselineOrigin.X;
        var hit = run.GetCaretCharacterHitFromDistance(distance, out _);
        charIndex = hit.FirstCharacterIndex + hit.TrailingLength;
        edge = hit.TrailingLength > 0 ? LogicalDirection.Backward : LogicalDirection.Forward;
    }

    /// <inheritdoc/>
    ITextPointer? ITextView.GetTextPositionFromPoint(Point point, bool snapToText)
    {
        if (point.Y >= double.MaxValue && point.X >= double.MaxValue)
        {
            return GetLastTextPosition();
        }

        ITextPointer? pos = null;
        if (RenderScope is { } scope && HitTest(scope, point) is { } element)
        {
            pos = GetTextPositionOfElement(scope, element, point);
        }

        return snapToText && pos is null ? SnapToText(point) : pos;
    }

    /// <inheritdoc/>
    Rect ITextView.GetRectangleFromTextPosition(ITextPointer position)
    {
        var rect = ((ITextView)this).GetRawRectangleFromTextPosition(position, out var transform);
        return transform.Value.IsIdentity ? rect : transform.TransformBounds(rect);
    }

    /// <inheritdoc/>
    Rect ITextView.GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform)
    {
        var pointer = container.VerifyPosition(position);
        var designRect = new Rect(0, 0, 0, DefaultCaretHeight);
        transform = Transform.Identity;
        if (!TryGetCaretPosition(pointer, out var fixedp) || fixedp.Page != page || RenderScope is not { } scope)
        {
            return designRect;
        }

        return scope.GetElement(fixedp.Node) switch
        {
            Glyphs glyphs => GetGlyphsCaretRect(scope, glyphs, fixedp.Offset),
            Image image => GetTransformedCaretRect(image.TransformToAncestor(scope), new(fixedp.Offset > 0 ? image.ActualWidth : 0, 0), image.ActualHeight),
            Path { Data: { } data } path => GetTransformedCaretRect(
                path.TransformToAncestor(scope),
                new(data.Bounds.Left + (fixedp.Offset > 0 ? data.Bounds.Width : 0), data.Bounds.Top),
                data.Bounds.Height),
            _ => designRect,
        };
    }

    /// <inheritdoc/>
    Geometry ITextView.GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition)
    {
        var start = container.VerifyPosition(startPosition);
        var end = container.VerifyPosition(endPosition);
        if (start.CompareTo(end) > 0)
        {
            (start, end) = (end, start);
        }

        return GetTextPosition(start, LogicalDirection.Forward) is { } from && GetTextPosition(end, LogicalDirection.Backward) is { } to && from <= to
            ? GetTightBoundingGeometryFromTextPositions(from, to)
            : new PathGeometry();
    }

    /// <inheritdoc/>
    ITextPointer ITextView.GetPositionAtNextLine(ITextPointer position, double suggestedX, int count, out double newSuggestedX, out int linesMoved)
    {
        newSuggestedX = suggestedX;
        linesMoved = 0;
        var edge = position.LogicalDirection;
        var pointer = container.VerifyPosition(position);
        var nav = new FixedTextPointer(true, edge, pointer.FlowPosition.Clone());
        SkipFormattingTags(nav);
        var gotFixedPosition = false;
        FixedPosition fixedp = default;
        if (count == 0 || ((gotFixedPosition = GetFixedPosition(nav, out fixedp, out _)) && fixedp.Page != page))
        {
            return position;
        }

        var scanDir = count < 0 ? LogicalDirection.Backward : LogicalDirection.Forward;
        return gotFixedPosition
            ? MoveByLines(position, fixedp, edge, scanDir, Math.Abs(count), double.IsNaN(suggestedX) ? 0 : suggestedX, out linesMoved)
            : MoveFromNonTextPosition(position, pointer, scanDir, out linesMoved);
    }

    /// <inheritdoc/>
    ITextPointer ITextView.GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count, out Point newSuggestedOffset, out int pagesMoved)
    {
        newSuggestedOffset = suggestedOffset;
        pagesMoved = 0;
        return position;
    }

    /// <inheritdoc/>
    bool ITextView.IsAtCaretUnitBoundary(ITextPointer position)
    {
        var pointer = container.VerifyPosition(position);
        if (!GetFixedPosition(pointer, out var fixedp, out _) || RenderScope?.GetElement(fixedp.Node) is not { } element)
        {
            return false;
        }

        return element is Glyphs glyphs ? IsGlyphCaretStop(glyphs, fixedp.Offset) : element is Image or Path;
    }

    /// <inheritdoc/>
    ITextPointer ITextView.GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction)
    {
        var pointer = container.VerifyPosition(position);
        if (GetFixedPosition(pointer, out var fixedp, out _) && FindNextCaretUnit(fixedp, direction) is { } found)
        {
            return found;
        }

        var moved = new FixedTextPointer(true, pointer.LogicalDirection, pointer.FlowPosition.Clone());
        _ = ((ITextPointer)moved).MoveToNextInsertionPosition(direction);
        return moved;
    }

    /// <inheritdoc/>
    ITextPointer ITextView.GetBackspaceCaretUnitPosition(ITextPointer position) => throw new NotSupportedException("The fixed text view has no backspace caret unit.");

    /// <inheritdoc/>
    TextSegment ITextView.GetLineRange(ITextPointer position)
    {
        var pointer = container.VerifyPosition(position);
        if (!GetFixedPosition(pointer, out var fixedp, out _))
        {
            return new(position, position, true);
        }

        var count = 0;
        var fixedNodes = container.FixedTextBuilder.GetNextLine(fixedp.Node, true, ref count) ?? [fixedp.Node];
        var lastNode = fixedNodes[^1];
        var lastIndex = RenderScope?.GetElement(lastNode) is Glyphs glyphs ? glyphs.UnicodeString.Length : 1;
        var begin = CreateTextPointer(new(fixedNodes[0], 0), LogicalDirection.Forward);
        var end = CreateTextPointer(new(lastNode, lastIndex), LogicalDirection.Backward);
        if (begin is null || end is null)
        {
            return new(position, position, true);
        }

        return begin.CompareTo(end) > 0 ? new(end, begin, true) : new(begin, end, true);
    }

    /// <inheritdoc/>
    bool ITextView.Contains(ITextPointer position)
    {
        var pointer = container.VerifyPosition(position);
        var start = Start;
        var end = End;
        var comparisonToStart = pointer.CompareTo(start);
        var comparisonToEnd = pointer.CompareTo(end);
        return (comparisonToStart > 0 && comparisonToEnd < 0)
            || (comparisonToStart == 0 && (pointer.LogicalDirection == LogicalDirection.Forward || IsContainerStart))
            || (comparisonToEnd == 0 && (pointer.LogicalDirection == LogicalDirection.Backward || IsContainerEnd));
    }

    /// <inheritdoc/>
    bool ITextView.Validate() => true;

    /// <inheritdoc/>
    bool ITextView.Validate(Point point) => true;

    /// <inheritdoc/>
    bool ITextView.Validate(ITextPointer position) => true;

    /// <summary>Finds the element that a point hits.</summary>
    /// <param name="scope">The page.</param>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>The nearest UI element at or above the visual that was hit; null when nothing was hit.</returns>
    private static UIElement? HitTest(FixedPage scope, Point point)
    {
        DependencyObject? visual = VisualTreeHelper.HitTest(scope, point)?.VisualHit;
        while (visual is not null)
        {
            if (visual is UIElement element)
            {
                return element;
            }

            visual = VisualTreeHelper.GetParent(visual);
        }

        return null;
    }

    /// <summary>Gets the rectangle of a caret in a glyph run.</summary>
    /// <param name="scope">The page.</param>
    /// <param name="glyphs">The element.</param>
    /// <param name="offset">The index of the character that the caret is before.</param>
    /// <returns>The rectangle in the coordinates of the page.</returns>
    private static Rect GetGlyphsCaretRect(FixedPage scope, Glyphs glyphs, int offset)
    {
        var designRect = GetGlyphRunDesignRect(glyphs, offset, offset);
        return GetTransformedCaretRect(glyphs.TransformToAncestor(scope), designRect.TopLeft, designRect.Height);
    }

    /// <summary>Moves a position out of the format scopes (runs, spans and hyperlinks) that it is at the edge of, in the direction that it clings.</summary>
    /// <param name="pointer">The position, which must not be frozen.</param>
    private static void SkipFormattingTags(FixedTextPointer pointer)
    {
        var itp = (ITextPointer)pointer;
        var dir = pointer.LogicalDirection;
        var increment = dir == LogicalDirection.Forward ? 1 : -1;
        while (itp.GetElementType(dir) is { } type && (typeof(Run).IsAssignableFrom(type) || typeof(Span).IsAssignableFrom(type)))
        {
            _ = itp.MoveByOffset(increment);
        }
    }

    /// <summary>Finds the glyph run element of a node.</summary>
    /// <param name="scope">The page.</param>
    /// <param name="node">The node.</param>
    /// <param name="glyphs">Receives the element.</param>
    /// <param name="run">Receives the glyph run of the element.</param>
    /// <returns>True when the node is a glyph run element that has a glyph run.</returns>
    private static bool TryGetGlyphRun(FixedPage scope, FixedNode node, [NotNullWhen(true)] out Glyphs? glyphs, [NotNullWhen(true)] out GlyphRun? run)
    {
        glyphs = scope.GetGlyphsElement(node);
        run = glyphs?.ToGlyphRun();
        return run is not null;
    }

    /// <summary>Transforms a point of the page to the coordinates of an element of the page.</summary>
    /// <param name="scope">The page.</param>
    /// <param name="glyphs">The element.</param>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>The point in the coordinates of the element.</returns>
    private static Point ToGlyphsSpace(FixedPage scope, Glyphs glyphs, Point point)
    {
        if (scope.TransformToDescendant(glyphs) is { } transform)
        {
            _ = transform.TryTransform(point, out point);
        }

        return point;
    }

    /// <summary>Moves a box by the origin of an element; an origin that is not set counts as zero, where WPF would produce an empty box.</summary>
    /// <param name="box">The box to move.</param>
    /// <param name="glyphs">The element.</param>
    private static void OffsetByOrigin(ref Rect box, Glyphs glyphs) =>
        box.Offset(double.IsNaN(glyphs.OriginX) ? 0 : glyphs.OriginX, double.IsNaN(glyphs.OriginY) ? 0 : glyphs.OriginY);

    /// <summary>Gets the distance from a point to the alignment box of a glyph run, as the sum of the horizontal and the vertical distance.</summary>
    /// <param name="glyphs">The element.</param>
    /// <param name="run">The glyph run of the element.</param>
    /// <param name="point">The point in the coordinates of the element.</param>
    /// <returns>The distance; zero when the point is in the box.</returns>
    private static double GetDistanceToRun(Glyphs glyphs, GlyphRun run, Point point)
    {
        var alignment = run.ComputeAlignmentBox();
        OffsetByOrigin(ref alignment, glyphs);
        var horizontal = Math.Max(0, point.X > alignment.X ? point.X - alignment.Right : alignment.X - point.X);
        var vertical = Math.Max(0, point.Y > alignment.Y ? point.Y - alignment.Bottom : alignment.Y - point.Y);
        return horizontal + vertical;
    }

    /// <summary>Tells whether a caret can be put before a character of a glyph run.</summary>
    /// <param name="glyphs">The element.</param>
    /// <param name="offset">The index of the character.</param>
    /// <returns>True when the character starts a caret unit or the offset is behind the last character.</returns>
    private static bool IsGlyphCaretStop(Glyphs glyphs, int offset)
    {
        if (offset == (glyphs.UnicodeString?.Length ?? 0))
        {
            return true;
        }

        var stops = glyphs.ToGlyphRun()?.CaretStops;
        return stops is null || offset >= stops.Count || stops[offset];
    }

    /// <summary>Gets the distance from a probe line to a glyph run, along the probe.</summary>
    /// <param name="glyphs">The element.</param>
    /// <param name="run">The glyph run of the element.</param>
    /// <param name="pt1">The start of the probe in the coordinates of the element.</param>
    /// <param name="pt2">The end of the probe in the coordinates of the element.</param>
    /// <param name="xoff">Receives the horizontal offset at which the probe crosses the middle of the run; zero for a probe that is nearly horizontal.</param>
    /// <returns>The distance; zero or less when the probe crosses the run.</returns>
    private static double GetDistanceToProbe(Glyphs glyphs, GlyphRun run, Point pt1, Point pt2, out double xoff)
    {
        var invSlope = (pt2.X - pt1.X) / (pt2.Y - pt1.Y);
        var box = run.ComputeAlignmentBox();
        OffsetByOrigin(ref box, glyphs);
        xoff = 0;
        if (invSlope is > ProbeLength or < -ProbeLength)
        {
            return pt1.Y > box.Y ? pt1.Y - box.Bottom : box.Y - pt1.Y;
        }

        xoff = pt1.X + (invSlope * (((box.Top + box.Bottom) * Half) - pt1.Y));
        return xoff > box.X ? xoff - box.Right : box.X - xoff;
    }

    /// <summary>Finds the glyph run of a line that a vertical line at a horizontal offset is nearest to.</summary>
    /// <param name="scope">The page.</param>
    /// <param name="fixedNodes">The nodes of the line.</param>
    /// <param name="suggestedX">The horizontal offset in the coordinates of the page.</param>
    /// <param name="xoffset">Receives the horizontal offset in the coordinates of the glyph run that was found.</param>
    /// <returns>The index of the node in the line; negative when no node of the line is a glyph run.</returns>
    private static int FindNearestOnLine(FixedPage scope, FixedNode[] fixedNodes, double suggestedX, out double xoffset)
    {
        var topOfPage = new Point(suggestedX, 0);
        var secondPoint = new Point(suggestedX, ProbeLength);
        var hitIndex = -1;
        var closestDistance = double.MaxValue;
        xoffset = 0;
        for (var index = fixedNodes.Length - 1; index >= 0; index--)
        {
            if (!TryGetGlyphRun(scope, fixedNodes[index], out var glyphs, out var run))
            {
                continue;
            }

            var distance = GetDistanceToProbe(glyphs, run, ToGlyphsSpace(scope, glyphs, topOfPage), ToGlyphsSpace(scope, glyphs, secondPoint), out var xoff);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                xoffset = xoff;
                hitIndex = index;
                if (distance <= 0)
                {
                    break;
                }
            }
        }

        return hitIndex;
    }

    /// <summary>Gets the first flow node of the page, which changes when the page is read again.</summary>
    /// <returns>The node.</returns>
    private FlowNode GetPageStart() => (container.GetStructure(page) ?? container.FixedTextBuilder.GetPageStructure(page)).FlowStart;

    /// <summary>Creates a position for a position in the fixed layout.</summary>
    /// <param name="fixedPosition">The position.</param>
    /// <param name="edge">The direction in which the new position clings.</param>
    /// <returns>The position; null when no text run covers the position.</returns>
    private FixedTextPointer? CreateTextPointer(FixedPosition fixedPosition, LogicalDirection edge) =>
        container.FixedTextBuilder.CreateFlowPosition(fixedPosition) is { } flow ? new(true, edge, flow) : null;

    /// <summary>Gets the position of a hit on a glyph run.</summary>
    /// <param name="scope">The page.</param>
    /// <param name="glyphs">The element.</param>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>The position; null when no text run covers the character.</returns>
    private FixedTextPointer? CreateTextPointerFromGlyphs(FixedPage scope, Glyphs glyphs, Point point)
    {
        if (scope.TransformToDescendant(glyphs) is { } transform)
        {
            _ = transform.TryTransform(point, out point);
        }

        GlyphRunHitTest(glyphs, point.X, out var charIndex, out var edge);
        return CreateTextPointer(new(scope.CreateFixedNode(page, glyphs), charIndex), edge);
    }

    /// <summary>Gets the position nearest to a point that is not on text.</summary>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>The position.</returns>
    private FixedTextPointer? SnapToText(Point point)
    {
        if (RenderScope is not { } scope)
        {
            return null;
        }

        if (container.FixedTextBuilder.GetLine(page, point) is { Length: > 0 } fixedNodes && SnapToLine(scope, fixedNodes, point) is { } snapped)
        {
            return snapped;
        }

        var pointer = point.Y < scope.Height * Half
            ? new FixedTextPointer(true, LogicalDirection.Forward, Start.FlowPosition.Clone())
            : new FixedTextPointer(true, LogicalDirection.Backward, End.FlowPosition.Clone());
        _ = ((ITextPointer)pointer).MoveToInsertionPosition(pointer.LogicalDirection);
        return pointer;
    }

    /// <summary>Gets the position in the text of a line that is nearest to a point.</summary>
    /// <param name="scope">The page.</param>
    /// <param name="fixedNodes">The nodes of the line.</param>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>The position; null when no node of the line is a glyph run.</returns>
    private FixedTextPointer? SnapToLine(FixedPage scope, FixedNode[] fixedNodes, Point point)
    {
        var closestDistance = double.MaxValue;
        var closestIndex = -1;
        var xoffset = 0.0;
        for (var index = 0; index < fixedNodes.Length; index++)
        {
            if (!TryGetGlyphRun(scope, fixedNodes[index], out var glyphs, out var run))
            {
                continue;
            }

            var transformed = ToGlyphsSpace(scope, glyphs, point);
            var distance = GetDistanceToRun(glyphs, run, transformed);
            if (closestIndex < 0 || distance < closestDistance)
            {
                closestDistance = distance;
                closestIndex = index;
                xoffset = transformed.X;
            }
        }

        if (closestIndex < 0 || scope.GetGlyphsElement(fixedNodes[closestIndex]) is not { } closest)
        {
            return null;
        }

        GlyphRunHitTest(closest, xoffset, out var charIndex, out var edge);
        return CreateTextPointer(new(fixedNodes[closestIndex], charIndex), edge);
    }

    /// <summary>Moves over the next line in a direction, to the text that lies nearest to a horizontal offset.</summary>
    /// <param name="fixedp">The position to move; receives the new position.</param>
    /// <param name="edge">Receives the direction in which the new position clings.</param>
    /// <param name="suggestedX">The horizontal offset to keep.</param>
    /// <param name="scanDir">The direction of the move.</param>
    /// <returns>True when the page has such a line.</returns>
    private bool GetNextLineGlyphs(ref FixedPosition fixedp, ref LogicalDirection edge, double suggestedX, LogicalDirection scanDir)
    {
        var count = 1;
        var fixedNodes = container.FixedTextBuilder.GetNextLine(fixedp.Node, scanDir == LogicalDirection.Forward, ref count);
        if (fixedNodes is not { Length: > 0 } || RenderScope is not { } scope)
        {
            return false;
        }

        var hitIndex = FindNearestOnLine(scope, fixedNodes, double.IsInfinity(suggestedX) ? 0 : suggestedX, out var xoffset);
        if (hitIndex < 0 || scope.GetGlyphsElement(fixedNodes[hitIndex]) is not { } hitGlyphs)
        {
            return false;
        }

        GlyphRunHitTest(hitGlyphs, xoffset, out var charIndex, out edge);
        fixedp = new(fixedNodes[hitIndex], charIndex);
        return true;
    }

    /// <summary>Gets the position of the next caret unit of the glyph run that holds a position.</summary>
    /// <param name="fixedp">The position in the fixed layout.</param>
    /// <param name="direction">The direction of the move.</param>
    /// <returns>The position of the next caret unit of the glyph run; null when the position is not in a glyph run or at its last caret unit.</returns>
    private FixedTextPointer? FindNextCaretUnit(FixedPosition fixedp, LogicalDirection direction)
    {
        if (RenderScope?.GetElement(fixedp.Node) is not Glyphs glyphs || glyphs.ToGlyphRun() is not { } run)
        {
            return null;
        }

        var characterCount = run.Characters?.Count ?? 0;
        var start = fixedp.Offset == characterCount ? new CharacterHit(fixedp.Offset - 1, 1) : new CharacterHit(fixedp.Offset, 0);
        var next = direction == LogicalDirection.Forward ? run.GetNextCaretCharacterHit(start) : run.GetPreviousCaretCharacterHit(start);
        return start.Equals(next)
            ? null
            : CreateTextPointer(new(fixedp.Node, next.FirstCharacterIndex + next.TrailingLength), next.TrailingLength > 0 ? LogicalDirection.Backward : LogicalDirection.Forward);
    }

    /// <summary>Gets the position in the fixed layout of a position on this page.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="fixedp">Receives the position.</param>
    /// <param name="place">Receives the place in the fixed order that holds it.</param>
    /// <returns>True when the position is in text or next to an image of this page.</returns>
    private bool GetFixedPosition(FixedTextPointer pointer, out FixedPosition fixedp, out FixedSomElement? place)
    {
        var textdir = pointer.LogicalDirection;
        var symbolType = ((ITextPointer)pointer).GetPointerContext(textdir);
        if (pointer.FlowPosition.IsBoundary || symbolType == TextPointerContext.None)
        {
            place = null;
            return GetFirstFixedPosition(pointer, out fixedp);
        }

        if (symbolType is TextPointerContext.ElementStart or TextPointerContext.ElementEnd)
        {
            textdir = symbolType == TextPointerContext.ElementStart ? LogicalDirection.Forward : LogicalDirection.Backward;
            var nav = new FixedTextPointer(true, textdir, pointer.FlowPosition.Clone());
            SkipFormattingTags(nav);
            symbolType = ((ITextPointer)nav).GetPointerContext(textdir);
            if (symbolType is not (TextPointerContext.Text or TextPointerContext.EmbeddedElement))
            {
                place = null;
                if (((ITextPointer)nav).MoveToNextInsertionPosition(textdir) && container.GetPageNumber(nav) == page)
                {
                    return FixedTextBuilder.GetFixedPosition(nav.FlowPosition, textdir, out fixedp, out place);
                }

                fixedp = new(FixedFlowMap.FixedStartEdge, 0);
                return false;
            }

            pointer = nav;
        }

        return FixedTextBuilder.GetFixedPosition(pointer.FlowPosition, textdir, out fixedp, out place);
    }

    /// <summary>Gets the first position of the page in the fixed layout, for a position that lies at the edge of the container or of the text.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="fixedp">Receives the position.</param>
    /// <returns>True when the page has text there.</returns>
    private bool GetFirstFixedPosition(FixedTextPointer pointer, out FixedPosition fixedp)
    {
        var dir = pointer.FlowPosition.FlowNode.Fp != 0 ? LogicalDirection.Backward : LogicalDirection.Forward;
        var flow = pointer.FlowPosition.Clone();
        _ = flow.Move(dir);
        var nav = new FixedTextPointer(true, dir, flow);
        if (flow.IsStart || flow.IsEnd)
        {
            _ = ((ITextPointer)nav).MoveToNextInsertionPosition(dir);
        }

        if (container.GetPageNumber(nav) == page)
        {
            return FixedTextBuilder.GetFixedPosition(nav.FlowPosition, dir, out fixedp);
        }

        fixedp = new(FixedFlowMap.FixedStartEdge, 0);
        return false;
    }

    /// <summary>Gets the page, run and offset of a position on this page.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="direction">The direction of the symbol to look at.</param>
    /// <returns>The text position; null when the position is not in text or next to an image of this page.</returns>
    private FixedTextPosition? GetTextPosition(FixedTextPointer pointer, LogicalDirection direction)
    {
        var copy = new FixedTextPointer(true, direction, pointer.FlowPosition.Clone());
        return GetFixedPosition(copy, out var fixedp, out var place) && place is not null && fixedp.Page == page
            ? new(page, place.RunIndex, fixedp.Offset - place.StartIndex)
            : null;
    }

    /// <summary>Gets the position that <see cref="ITextView.GetTextPositionFromPoint"/> answers for the point behind all content.</summary>
    /// <returns>The last position of the page that is in text; the end of the page when it has none.</returns>
    private ITextPointer GetLastTextPosition()
    {
        ITextPointer textPos = End;
        if (GetFixedPosition(End, out var fixedEnd, out _) && CreateTextPointer(fixedEnd, LogicalDirection.Backward) is { } found)
        {
            textPos = found;
        }

        return textPos;
    }

    /// <summary>Gets the position of a point that hit an element.</summary>
    /// <param name="scope">The page.</param>
    /// <param name="element">The element that was hit.</param>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>The position; null when the element is neither text nor an image.</returns>
    private FixedTextPointer? GetTextPositionOfElement(FixedPage scope, UIElement element, Point point) => element switch
    {
        Glyphs glyphs => CreateTextPointerFromGlyphs(scope, glyphs, point),
        Image or Path { Fill: ImageBrush } => CreateTextPointer(new(scope.CreateFixedNode(page, element), 0), LogicalDirection.Forward),
        _ => null,
    };

    /// <summary>Gets the position in the fixed layout at which the caret of a position is drawn.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="fixedp">Receives the position.</param>
    /// <returns>True when the position has a place in the fixed layout; a position before an element that has none uses the place after it.</returns>
    private bool TryGetCaretPosition(FixedTextPointer pointer, out FixedPosition fixedp)
    {
        if (pointer.FlowPosition.IsBoundary)
        {
            return GetFirstFixedPosition(pointer, out fixedp);
        }

        if (GetFixedPosition(pointer, out fixedp, out _))
        {
            return true;
        }

        if (((ITextPointer)pointer).GetPointerContext(LogicalDirection.Forward) == TextPointerContext.None)
        {
            return false;
        }

        var next = container.VerifyPosition(((ITextPointer)pointer).CreatePointer(1));
        return GetFixedPosition(next, out fixedp, out _);
    }

    /// <summary>Moves a position by lines inside the glyph runs of the page.</summary>
    /// <param name="position">The position that was asked for.</param>
    /// <param name="fixedp">The position in the fixed layout to start from.</param>
    /// <param name="edge">The direction in which the new position clings.</param>
    /// <param name="scanDir">The direction to go in.</param>
    /// <param name="count">The number of lines to go; not negative.</param>
    /// <param name="suggestedX">The horizontal offset to keep.</param>
    /// <param name="linesMoved">Receives the number of lines moved, negative when going backward.</param>
    /// <returns>The new position; a copy of the position when it did not move.</returns>
    private ITextPointer MoveByLines(ITextPointer position, FixedPosition fixedp, LogicalDirection edge, LogicalDirection scanDir, int count, double suggestedX, out int linesMoved)
    {
        linesMoved = 0;
        while (count > linesMoved && GetNextLineGlyphs(ref fixedp, ref edge, suggestedX, scanDir))
        {
            linesMoved++;
        }

        if (linesMoved == 0)
        {
            return position.CreatePointer();
        }

        if (scanDir == LogicalDirection.Backward)
        {
            linesMoved = -linesMoved;
        }

        var result = CreateTextPointer(fixedp, edge);
        if (result is null || result.CompareTo(position) == 0)
        {
            linesMoved = 0;
        }

        return result ?? position.CreatePointer();
    }

    /// <summary>Moves a position that is not in text to the next position that is, when that is on this page.</summary>
    /// <param name="position">The position that was asked for.</param>
    /// <param name="pointer">The position as a fixed text pointer.</param>
    /// <param name="scanDir">The direction to go in.</param>
    /// <param name="linesMoved">Receives one line, negative when going backward; zero when the position did not move.</param>
    /// <returns>The new position, or the position itself when it did not move.</returns>
    private ITextPointer MoveFromNonTextPosition(ITextPointer position, FixedTextPointer pointer, LogicalDirection scanDir, out int linesMoved)
    {
        linesMoved = 0;
        if (!((ITextView)this).Contains(position))
        {
            return position;
        }

        var nav = new FixedTextPointer(true, scanDir, pointer.FlowPosition.Clone());
        _ = ((ITextPointer)nav).MoveToInsertionPosition(scanDir);
        _ = ((ITextPointer)nav).MoveToNextInsertionPosition(scanDir);
        if (!((ITextView)this).Contains(nav))
        {
            return position;
        }

        linesMoved = scanDir == LogicalDirection.Forward ? 1 : -1;
        return nav;
    }
}
