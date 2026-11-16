// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Maps physical content scopes to complete shaped fragments.</summary>
public partial class TextBlock
{
    /// <summary>Tests logical containment while retaining the innermost physical leaf identity.</summary>
    /// <param name="leaf">The captured physical leaf.</param>
    /// <param name="element">The requested logical scope.</param>
    /// <returns>Whether the leaf belongs to the scope.</returns>
    private static bool IsInlineContentWithin(Inline leaf, ContentElement element)
    {
        for (DependencyObject? current = leaf; current is TextElement inline; current = inline.Parent)
        {
            if (ReferenceEquals(current, element))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the fragment represented at a line-relative advance.</summary>
    /// <param name="line">The accepted line.</param>
    /// <param name="x">The line-relative horizontal point.</param>
    /// <returns>The represented physical leaf, when present.</returns>
    private static Inline? HitInlineLine(InlineLayoutLine line, double x)
    {
        foreach (var fragment in line.Fragments)
        {
            var relative = x - fragment.X;
            if (relative >= 0 && relative <= fragment.Size.Width)
            {
                return HitInlineFragment(fragment, ToInlineFragmentBox(line, fragment, relative));
            }
        }

        return null;
    }

    /// <summary>Finds the physical leaf at a positioned text cluster.</summary>
    /// <param name="fragment">The accepted shaped fragment.</param>
    /// <param name="x">The horizontal point in the coordinates of the fragment's glyph box.</param>
    /// <returns>The leaf or embedded object, if represented.</returns>
    private static Inline? HitInlineFragment(InlineLayoutFragment fragment, double x)
    {
        if (fragment.Child is not null)
        {
            return null;
        }

        if (fragment.Text is not { } text)
        {
            return null;
        }

        foreach (var cluster in RPF.Media.TextRunServices.Shape(text.Text, text.FontSize, text.Typeface, text.ShapingOptions))
        {
            if (x < cluster.X || x > cluster.X + cluster.Width)
            {
                continue;
            }

            var position = fragment.Start + cluster.Start;
            foreach (var content in fragment.Content)
            {
                if (position >= content.Start && position < content.End)
                {
                    return content.Element;
                }
            }
        }

        return null;
    }

    /// <summary>Combines continuous visual intervals on one formatted line.</summary>
    /// <param name="line">The line's represented bounds.</param>
    /// <param name="rectangles">The accumulated host bounds.</param>
    private static void AppendMergedContentRectangles(List<Rect> line, List<Rect> rectangles)
    {
        line.Sort(static (first, second) => first.X.CompareTo(second.X));
        Rect? pending = null;
        foreach (var bounds in line)
        {
            if (pending is { } previous && bounds.Left <= previous.Right)
            {
                previous.Union(bounds);
                pending = previous;
                continue;
            }

            if (pending is { } completed)
            {
                rectangles.Add(completed);
            }

            pending = bounds;
        }

        if (pending is not { } last)
        {
            return;
        }

        rectangles.Add(last);
    }

    /// <summary>Adds the bounds of the clusters of a fragment that overlap a source range, mirrored in a right-to-left line.</summary>
    /// <param name="line">The accepted line.</param>
    /// <param name="fragment">The accepted fragment.</param>
    /// <param name="clusters">The clusters of the fragment.</param>
    /// <param name="start">The range start.</param>
    /// <param name="end">The range end.</param>
    /// <param name="origin">The top-left corner of the fragment in the host.</param>
    /// <param name="rectangles">The resulting bounds.</param>
    private static void AppendClusterRectangles(InlineLayoutLine line, InlineLayoutFragment fragment, IReadOnlyList<TextCluster> clusters, int start, int end, Point origin, List<Rect> rectangles)
    {
        foreach (var cluster in clusters)
        {
            var clusterStart = fragment.Start + cluster.Start;
            if (clusterStart < end && clusterStart + cluster.Length > start && cluster.Width > 0)
            {
                var left = line.RightToLeft ? fragment.Size.Width - cluster.X - cluster.Width : cluster.X;
                rectangles.Add(new(origin.X + left, origin.Y, cluster.Width, line.Height));
            }
        }
    }

    /// <summary>Adds only bounds supported by the fragment's measured geometry.</summary>
    /// <param name="child">The requested content scope.</param>
    /// <param name="line">The accepted line.</param>
    /// <param name="fragment">The accepted fragment.</param>
    /// <param name="rectangles">The resulting bounds.</param>
    private void AppendContentRectangles(ContentElement child, InlineLayoutLine line, InlineLayoutFragment fragment, List<Rect> rectangles)
    {
        var x = _inlineContentPadding.Left + fragment.X;
        var y = _inlineContentPadding.Top + line.Y;
        IReadOnlyList<TextCluster>? clusters = null;
        foreach (var content in fragment.Content)
        {
            if (!IsInlineContentWithin(content.Element, child))
            {
                continue;
            }

            var start = Math.Max(fragment.Start, content.Start);
            var end = Math.Min(fragment.End, content.End);
            if (end <= start)
            {
                continue;
            }

            if (fragment.Text is not { } text)
            {
                rectangles.Add(new(x, y, fragment.Size.Width, line.Height));
                continue;
            }

            clusters ??= RPF.Media.TextRunServices.Shape(text.Text, text.FontSize, text.Typeface, text.ShapingOptions);
            AppendClusterRectangles(line, fragment, clusters, start, end, new(x, y), rectangles);
        }
    }
}
