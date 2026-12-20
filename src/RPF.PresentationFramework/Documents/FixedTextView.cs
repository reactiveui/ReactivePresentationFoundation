// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextView.cs.
using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>
/// The text services of one page of a fixed document, as <c>FixedTextView</c> gives them through <c>ITextView</c>: the position at a point, the rectangle of a
/// position, the line around a position, and whether a position is on the page. Selection and annotation code asks the view of the page and not the container.
/// </summary>
/// <param name="container">The text container of the document.</param>
/// <param name="page">The index of the page.</param>
internal sealed partial class FixedTextView(FixedTextContainer container, int page) : ITextView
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

    /// <summary>Gets the geometry that the characters between two positions cover on the page, as the union of the rectangles of the highlight of each run.</summary>
    /// <param name="start">One end of the text, a position of the container.</param>
    /// <param name="end">The other end of the text.</param>
    /// <returns>The geometry in the coordinates of the page; empty when the text covers nothing on the page.</returns>
    private PathGeometry GetTightBoundingGeometry(ITextPointer start, ITextPointer end)
    {
        var geometry = new PathGeometry();
        if (RenderScope is not { } scope)
        {
            return geometry;
        }

        var highlights = container.GetHighlights(start, end, page);
        for (var index = 0; index < highlights.Count; index++)
        {
            var highlight = highlights[index];
            var bounds = highlight.Bounds;
            if (bounds.IsEmpty)
            {
                continue;
            }

            if (highlight.Element.Clip is { } clip)
            {
                bounds.Intersect(clip.Bounds);
            }

            geometry.AddGeometry(new RectangleGeometry(bounds) { Transform = highlight.Element.TransformToAncestor(scope) as Transform ?? Transform.Identity });
        }

        return geometry;
    }
}
