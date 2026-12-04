// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextView.cs.
namespace System.Windows.Documents;

/// <summary>
/// The text services of one page of a fixed document, as <c>FixedTextView</c> gives them through <c>ITextView</c>: the position at a point, the rectangle of a
/// position, the line around a position, and whether a position is on the page. Selection and annotation code asks the view of the page and not the container.
/// </summary>
/// <param name="container">The text container of the document.</param>
/// <param name="page">The index of the page.</param>
internal sealed class FixedTextView(FixedTextContainer container, int page)
{
    /// <summary>Gets the index of the page, in the pages of the document or of all documents of the sequence.</summary>
    internal int Page => page;

    /// <summary>Gets the page element that the view renders, or null when the page cannot be read.</summary>
    internal FixedPage? RenderScope => container.GetPage(page);

    /// <summary>Gets a value indicating whether the page can be read and has been laid out, so the answers of the view hold.</summary>
    internal bool IsValid => RenderScope is { IsArrangeValid: true };

    /// <summary>Lays out the page, when it was not laid out, and reads its text.</summary>
    internal void Validate() => _ = container.GetRuns(page);

    /// <summary>Lays out the page and reads its text when a point of it is asked for; the page is the same whatever the point.</summary>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>True when the page can be read and the point lies on it.</returns>
    internal bool Validate(Point point)
    {
        Validate();
        return RenderScope is { } scope && new Rect(scope.RenderSize).Contains(point);
    }

    /// <summary>Checks that a position belongs to the page and lies on one of its text runs.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when the position is on the page.</returns>
    internal bool Contains(FixedTextPosition position)
    {
        if (position.Page != page)
        {
            return false;
        }

        var runs = container.GetRuns(page);
        return position.Run >= 0 && position.Run < runs.Count && position.Offset >= 0 && position.Offset <= runs[position.Run].Text.Length;
    }

    /// <summary>Gets the position at a point of the page.</summary>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <param name="snapToText">Whether a point that lies on no text gives the position of the text nearest to it; otherwise there is no position.</param>
    /// <returns>The position, or null when the page has no text, or the point lies on none and <paramref name="snapToText"/> is false.</returns>
    internal FixedTextPosition? GetTextPositionFromPoint(Point point, bool snapToText)
    {
        if (container.GetPosition(page, point) is not { } position)
        {
            return null;
        }

        return snapToText || IsOnRun(position, point) ? position : null;
    }

    /// <summary>Gets the rectangle of the caret at a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The rectangle in the coordinates of the page; empty when the position is not on the page.</returns>
    internal Rect GetRectangleFromTextPosition(FixedTextPosition position) => Contains(position) ? container.GetCaretRectangle(position) : Rect.Empty;

    /// <summary>Gets the line that a position is on.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range of the line; null when the position is not on the page.</returns>
    internal FixedTextRange? GetLineRange(FixedTextPosition position) => Contains(position) ? container.GetLineRange(position) : null;

    /// <summary>Checks whether a point lies on the run of a position.</summary>
    /// <param name="position">The position nearest to the point.</param>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>True when the point is in the bounds of the run.</returns>
    private bool IsOnRun(FixedTextPosition position, Point point) =>
        RenderScope is { } scope && FixedTextContainer.GetBounds(container.GetRuns(page)[position.Run], scope).Contains(point);
}
