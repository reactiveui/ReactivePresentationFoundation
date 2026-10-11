// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>The text of a control as the UI Automation text pattern sees it: one string, with the positions of the pattern as offsets into it.</summary>
internal interface IFlowTextSurface
{
    /// <summary>Gets the element whose coordinates the rectangles of this surface use.</summary>
    UIElement? RenderScope { get; }

    /// <summary>Gets the element that stands for the surface in the automation tree; the owner of the peer.</summary>
    DependencyObject Owner { get; }

    /// <summary>Gets the text of the control.</summary>
    string Text { get; }

    /// <summary>Gets a value indicating whether the user cannot change the text.</summary>
    bool IsReadOnly { get; }

    /// <summary>Gets a value indicating whether the control has a selection that a client can set.</summary>
    bool CanSelect { get; }

    /// <summary>Gets the selection.</summary>
    /// <param name="start">Receives the start offset.</param>
    /// <param name="end">Receives the end offset.</param>
    void GetSelection(out int start, out int end);

    /// <summary>Selects a range of the text.</summary>
    /// <param name="start">The start offset.</param>
    /// <param name="end">The end offset.</param>
    void Select(int start, int end);

    /// <summary>Gets the rectangle that a stretch of text on one line takes.</summary>
    /// <param name="start">The start offset.</param>
    /// <param name="end">The end offset; not before the start.</param>
    /// <returns>The rectangle in the coordinates of <see cref="RenderScope"/>; empty when the control has no layout.</returns>
    Rect GetSpanRect(int start, int end);

    /// <summary>Gets the visual line that holds an offset.</summary>
    /// <param name="offset">The offset.</param>
    /// <param name="start">Receives the offset of the first character of the line.</param>
    /// <param name="end">Receives the offset after the last character of the line, which is the start of the next line.</param>
    /// <returns>False when the control has no layout.</returns>
    bool TryGetLine(int offset, out int start, out int end);

    /// <summary>Gets the offset that a position of a text container stands for.</summary>
    /// <param name="pointer">The position.</param>
    /// <returns>The offset, or -1 when the position is not one of the text of this surface.</returns>
    int GetOffset(TextPointer pointer);

    /// <summary>Starts to report changes of the text that no text box reports by itself.</summary>
    /// <param name="changed">Called when the text changed.</param>
    /// <returns>The subscription that stops the reports, or null when the surface has nothing to report.</returns>
    IDisposable? ObserveTextChanges(Action changed);

    /// <summary>Gets the offset of the character nearest to a point.</summary>
    /// <param name="point">The point in the coordinates of <see cref="RenderScope"/>.</param>
    /// <returns>The offset, or -1 when the control has no layout.</returns>
    int GetOffsetFromPoint(Point point);

    /// <summary>Gets the part of the text that is in view.</summary>
    /// <param name="start">Receives the start offset.</param>
    /// <param name="end">Receives the end offset.</param>
    /// <returns>False when the control has no layout.</returns>
    bool TryGetVisibleRange(out int start, out int end);

    /// <summary>Gets the area of <see cref="RenderScope"/> in which text can be seen.</summary>
    /// <returns>The area in the coordinates of the scope; empty when the control has no layout.</returns>
    Rect GetVisibleArea();

    /// <summary>Scrolls a range into view.</summary>
    /// <param name="start">The start offset.</param>
    /// <param name="end">The end offset.</param>
    /// <param name="alignToTop">True to bring the start to the top of the view, false to bring the end to the bottom.</param>
    void ScrollIntoView(int start, int end, bool alignToTop);

    /// <summary>Lists the stretches of text that have one formatting source each.</summary>
    /// <param name="start">The start offset.</param>
    /// <param name="end">The end offset.</param>
    /// <param name="runs">Receives the stretches that overlap the range, in order; for an empty range the stretch that holds the offset.</param>
    void GetRuns(int start, int end, List<FlowTextRun> runs);

    /// <summary>Gets the range of text that an element of the document covers.</summary>
    /// <param name="element">The element.</param>
    /// <param name="start">Receives the start offset.</param>
    /// <param name="end">Receives the end offset.</param>
    /// <returns>False when the element is not part of the text.</returns>
    bool TryGetElementRange(DependencyObject element, out int start, out int end);

    /// <summary>Gets the innermost element of the text that has a peer and covers a range.</summary>
    /// <param name="start">The start offset.</param>
    /// <param name="end">The end offset.</param>
    /// <returns>The element, or null when the control itself encloses the range.</returns>
    DependencyObject? GetEnclosingElement(int start, int end);

    /// <summary>Lists the elements of the text that are children in the automation tree.</summary>
    /// <param name="start">The start offset.</param>
    /// <param name="end">The end offset.</param>
    /// <param name="elements">Receives the elements that are inside the range.</param>
    void GetChildElements(int start, int end, List<DependencyObject> elements);
}
