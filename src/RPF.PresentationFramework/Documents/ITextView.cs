// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ITextView.cs.
using System.Collections.ObjectModel;

namespace System.Windows.Documents;

/// <summary>
/// The view of text that a container shows, as <c>ITextView</c> of WPF. This is the part of that interface that a fixed text view implements:
/// the asynchronous bring into view members, the glyph runs and the throttling of background work are not ported.
/// </summary>
internal interface ITextView
{
    /// <summary>Raised when the layout of the view changed; the text views of fixed pages never raise it.</summary>
    event EventHandler? Updated;

    /// <summary>Gets the element that the coordinates of the view are relative to.</summary>
    UIElement? RenderScope { get; }

    /// <summary>Gets the container that the view shows.</summary>
    ITextContainer TextContainer { get; }

    /// <summary>Gets a value indicating whether the layout of the view is valid.</summary>
    bool IsValid { get; }

    /// <summary>Gets a value indicating whether the view draws the selection itself.</summary>
    bool RendersOwnSelection { get; }

    /// <summary>Gets the ranges of the container that the view shows.</summary>
    ReadOnlyCollection<TextSegment> TextSegments { get; }

    /// <summary>Gets the position at a point.</summary>
    /// <param name="point">The point in the coordinates of the render scope.</param>
    /// <param name="snapToText">Whether to give the nearest position when the point is not on text.</param>
    /// <returns>The position; null when the point is not on text and <paramref name="snapToText"/> is false.</returns>
    ITextPointer? GetTextPositionFromPoint(Point point, bool snapToText);

    /// <summary>Gets the rectangle of a position, transformed to the render scope.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The rectangle.</returns>
    Rect GetRectangleFromTextPosition(ITextPointer position);

    /// <summary>Gets the rectangle of a position, before the transform to the render scope.</summary>
    /// <param name="position">The position.</param>
    /// <param name="transform">The transform to the render scope.</param>
    /// <returns>The rectangle.</returns>
    Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform);

    /// <summary>Gets the area that the characters between two positions cover.</summary>
    /// <param name="startPosition">The start.</param>
    /// <param name="endPosition">The end.</param>
    /// <returns>The geometry.</returns>
    Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition);

    /// <summary>Gets the position some lines from a position.</summary>
    /// <param name="position">The position.</param>
    /// <param name="suggestedX">The horizontal offset to keep.</param>
    /// <param name="count">The number of lines to move; negative to move up.</param>
    /// <param name="newSuggestedX">Receives the horizontal offset to keep.</param>
    /// <param name="linesMoved">Receives the number of lines moved.</param>
    /// <returns>The position at the new line; the position itself when it cannot move.</returns>
    ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count, out double newSuggestedX, out int linesMoved);

    /// <summary>Gets the position some pages from a position.</summary>
    /// <param name="position">The position.</param>
    /// <param name="suggestedOffset">The offset to keep.</param>
    /// <param name="count">The number of pages to move.</param>
    /// <param name="newSuggestedOffset">Receives the offset to keep.</param>
    /// <param name="pagesMoved">Receives the number of pages moved.</param>
    /// <returns>The position on the new page.</returns>
    ITextPointer GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count, out Point newSuggestedOffset, out int pagesMoved);

    /// <summary>Tells whether a position is at the edge of a caret unit.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when it is.</returns>
    bool IsAtCaretUnitBoundary(ITextPointer position);

    /// <summary>Gets the position of the next caret unit edge.</summary>
    /// <param name="position">The position.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The position at the next caret unit edge.</returns>
    ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction);

    /// <summary>Gets the position that a backspace moves to: the previous caret unit. WPF throws for the fixed text views; here it is the previous caret unit position, which is an addition.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The position that the backspace moves to.</returns>
    ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position);

    /// <summary>Gets the range of the line of a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The range.</returns>
    TextSegment GetLineRange(ITextPointer position);

    /// <summary>Tells whether the view shows a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when it does.</returns>
    bool Contains(ITextPointer position);

    /// <summary>Makes the layout of the view valid.</summary>
    /// <returns>True when the layout is valid afterwards.</returns>
    bool Validate();

    /// <summary>Makes the layout valid at a point.</summary>
    /// <param name="point">The point.</param>
    /// <returns>True when the layout is valid afterwards.</returns>
    bool Validate(Point point);

    /// <summary>Makes the layout valid at a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when the layout is valid afterwards.</returns>
    bool Validate(ITextPointer position);
}
