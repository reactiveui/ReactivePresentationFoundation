// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMPageConstructor.cs.
namespace System.Windows.Documents;

/// <summary>
/// Rebuilds the structure of a fixed page from the layout of its text runs: runs that lie together form a block (a paragraph),
/// blocks that lie together form a group (a column), and the groups are put in reading order.
/// Ruling lines separate blocks, and the tables that they form hold the blocks that lie in their cells.
/// </summary>
internal sealed partial class FixedSomPageBuilder
{
    /// <summary>The share of the height of a run that may overlap the block above or below it.</summary>
    private const double VerticalOverlapRatio = 0.2;

    /// <summary>The ratio of the line heights above which a run is not combined with a block unless it is on the same line.</summary>
    private const double HeightDifferenceRatio = 1.1;

    /// <summary>The ratio of the line heights below which consecutive runs are taken to be on one line.</summary>
    private const double ConsecutiveHeightRatio = 1.5;

    /// <summary>The horizontal distance that is almost ignored for consecutive runs on one line.</summary>
    private const double ConsecutiveInflate = 200;

    /// <summary>The factor of the character width that a run may be away from a block horizontally.</summary>
    private const double HorizontalInflateFactor = 1.5;

    /// <summary>The factor of the character width that white space may be away from a block horizontally.</summary>
    private const double WhiteSpaceInflateFactor = 3;

    /// <summary>The factor of the height of a run that it may be away from a block vertically.</summary>
    private const double VerticalInflateFactor = 0.7;

    /// <summary>The smallest character width that is used.</summary>
    private const double MinimumCharWidth = 1.0;

    /// <summary>The vertical distance up to which blocks of a group are linked.</summary>
    private const double GroupInflate = 30;

    /// <summary>The ruling lines of the page.</summary>
    private readonly FixedSomLineCollection _lines = new();

    /// <summary>The blocks and tables of the page in the order they were made; groups replace them in the end.</summary>
    private List<IFixedSomBox> _boxes = [];

    /// <summary>The block that received the last run.</summary>
    private FixedSomBlock? _current;

    /// <summary>Puts the text runs of a page in reading order.</summary>
    /// <param name="runs">The text runs of the elements in markup order.</param>
    /// <param name="page">The page; its paths give the ruling lines.</param>
    /// <returns>The groups of blocks and tables in reading order.</returns>
    internal static List<FixedSomGroup> Build(List<FixedTextRun> runs, FixedPage page)
    {
        FixedSomPageBuilder builder = new();
        FixedSomLineBuilder.Collect(page, builder._lines);
        List<FixedSomTextRun> parts = [];
        for (var index = 0; index < runs.Count; index++)
        {
            if (runs[index].Glyphs is null)
            {
                builder.AddImage(runs[index], index, page);
                continue;
            }

            parts.Clear();
            FixedSomTextRun.CreateAll(runs[index], index, page, builder._lines, parts);
            for (var part = 0; part < parts.Count; part++)
            {
                builder.AddRun(parts[part]);
            }
        }

        return builder.Finish();
    }

    /// <summary>Gets whether two rectangles intersect, also after the first one is made larger.</summary>
    /// <param name="first">The first rectangle.</param>
    /// <param name="second">The second rectangle.</param>
    /// <param name="inflateH">The amount that the first rectangle grows to the left and to the right.</param>
    /// <param name="inflateV">The amount that the first rectangle grows above and below.</param>
    /// <returns>True when the rectangles intersect.</returns>
    private static bool IsSpatiallyCombinable(Rect first, Rect second, double inflateH, double inflateV)
    {
        if (first.IntersectsWith(second))
        {
            return true;
        }

        first.Inflate(inflateH, inflateV);
        return first.IntersectsWith(second);
    }

    /// <summary>Gets whether two blocks have the same rotation and scale.</summary>
    /// <param name="first">The first matrix.</param>
    /// <param name="second">The second matrix.</param>
    /// <returns>True when the linear parts are equal.</returns>
    private static bool HaveSameLinearPart(Matrix first, Matrix second) =>
        LayoutTransformMath.AreClose(first.M11, second.M11) && LayoutTransformMath.AreClose(first.M12, second.M12)
        && LayoutTransformMath.AreClose(first.M21, second.M21) && LayoutTransformMath.AreClose(first.M22, second.M22);

    /// <summary>Gets the ratio of two heights, at least one.</summary>
    /// <param name="first">The first height.</param>
    /// <param name="second">The second height.</param>
    /// <returns>The larger height divided by the smaller one.</returns>
    private static double GetRatio(double first, double second)
    {
        var ratio = first / second;
        return ratio < 1.0 ? 1.0 / ratio : ratio;
    }

    /// <summary>Gets the run of a block that a run on another line is compared with.</summary>
    /// <param name="block">The block.</param>
    /// <param name="runRect">The bounds of the run.</param>
    /// <returns>The first run of the block when the run lies above it, the last run when it lies below, else null.</returns>
    private static FixedSomTextRun? GetCompareLine(FixedSomBlock block, Rect runRect)
    {
        var overlap = runRect.Height * VerticalOverlapRatio;
        var blockRect = block.BoundingRect;
        if ((runRect.Bottom - overlap) < blockRect.Top)
        {
            return block.Runs[0];
        }

        return (runRect.Top + overlap) > blockRect.Bottom ? block.Runs[^1] : null;
    }

    /// <summary>Gets whether the height of a run fits the lines of a block.</summary>
    /// <param name="block">The block.</param>
    /// <param name="runRect">The bounds of the run.</param>
    /// <param name="compareLine">The run that the run is on another line than, or null.</param>
    /// <returns>True when the heights differ by at most ten per cent or the lines overlap.</returns>
    private static bool IsHeightCompatible(FixedSomBlock block, Rect runRect, FixedSomTextRun? compareLine)
    {
        if (compareLine is null)
        {
            return true;
        }

        var ratio = GetRatio(block.LineHeight, runRect.Height);
        var line = compareLine.BoundingRect;
        return ratio <= HeightDifferenceRatio || FixedSomCompare.IsSameLine(line.Top - runRect.Top, runRect.Height, line.Height);
    }

    /// <summary>Adds an image as a block of its own.</summary>
    /// <param name="source">The text run of the image element.</param>
    /// <param name="markupIndex">The index of the element in markup order.</param>
    /// <param name="page">The page.</param>
    private void AddImage(FixedTextRun source, int markupIndex, FixedPage page)
    {
        if (FixedSomImage.Create(source, markupIndex, page) is not { } image)
        {
            return;
        }

        var block = new FixedSomBlock();
        block.AddImage(image);
        _boxes.Add(block);
        _current = block;
    }

    /// <summary>Adds a run to a block that holds it, or to a new block.</summary>
    /// <param name="run">The run.</param>
    private void AddRun(FixedSomTextRun run)
    {
        var block = GetContainingBlock(run);
        if (block is null)
        {
            block = new();
            _boxes.Add(block);
        }

        block.AddRun(run);
        _current = block;
    }

    /// <summary>Sorts the runs of each block, joins blocks that lie together, and forms and sorts the groups.</summary>
    /// <returns>The groups in reading order.</returns>
    private List<FixedSomGroup> Finish()
    {
        for (var index = 0; index < _boxes.Count; index++)
        {
            (_boxes[index] as FixedSomBlock)?.SortRuns();
        }

        DetectTables();
        CombinePass();
        var groups = CreateGroups(_boxes);
        groups.Sort(FixedSomGroup.Compare);
        return groups;
    }

    /// <summary>Finds the block that would hold a run.</summary>
    /// <param name="run">The run.</param>
    /// <returns>The block, or null when the run starts a block.</returns>
    private FixedSomBlock? GetContainingBlock(FixedSomTextRun run)
    {
        if (_current is null)
        {
            return null;
        }

        if (IsCombinable(_current, run))
        {
            return _current;
        }

        var runRect = run.BoundingRect;
        var currentRect = _current.BoundingRect;
        if (Math.Abs(runRect.Left - currentRect.Left) <= run.DefaultCharWidth || Math.Abs(runRect.Right - currentRect.Right) <= run.DefaultCharWidth)
        {
            return null;
        }

        FixedSomBlock? found = null;
        for (var index = 0; index < _boxes.Count; index++)
        {
            if (_boxes[index] is FixedSomBlock candidate && IsCombinable(candidate, run))
            {
                found = candidate;
            }
        }

        return found;
    }

    /// <summary>Gets whether a run belongs to a block.</summary>
    /// <param name="block">The block.</param>
    /// <param name="run">The run.</param>
    /// <returns>True when the run lies in or near the block and is of the same kind.</returns>
    private bool IsCombinable(FixedSomBlock block, FixedSomTextRun run)
    {
        if (block.Runs.Count == 0 || block.IsFloatingImage)
        {
            return false;
        }

        var runRect = run.BoundingRect;
        if (runRect.Bottom <= block.Runs[^1].BoundingRect.Top)
        {
            return false;
        }

        var compareLine = GetCompareLine(block, runRect);
        if ((block.IsWhiteSpace || run.IsWhiteSpace) && !IsWhiteSpaceCombinable(block, run, compareLine))
        {
            return false;
        }

        return HaveSameLinearPart(block.Matrix, run.Matrix) && IsHeightCompatible(block, runRect, compareLine) && IsNearBlock(block, run, compareLine);
    }

    /// <summary>Gets whether a run lies near a block, comes from another element than its last run, and is not separated from it by a ruling line.</summary>
    /// <param name="block">The block.</param>
    /// <param name="run">The run.</param>
    /// <param name="compareLine">The run that the run is on another line than, or null.</param>
    /// <returns>True when the run may join the block.</returns>
    private bool IsNearBlock(FixedSomBlock block, FixedSomTextRun run, FixedSomTextRun? compareLine)
    {
        var runRect = run.BoundingRect;
        var inflate = GetHorizontalInflate(block, run, compareLine);
        return IsSpatiallyCombinable(block.BoundingRect, runRect, inflate, runRect.Height * VerticalInflateFactor)
            && block.Runs[^1].MarkupIndex != run.MarkupIndex
            && !IsSeparatedByLine(block.BoundingRect, runRect);
    }

    /// <summary>Gets whether a ruling line lies between a block and a run that is combinable otherwise.</summary>
    /// <param name="blockRect">The bounds of the block.</param>
    /// <param name="runRect">The bounds of the run.</param>
    /// <returns>True when a horizontal line lies between them, or a vertical line when they overlap vertically.</returns>
    private bool IsSeparatedByLine(Rect blockRect, Rect runRect)
    {
        var margin = runRect.Height * VerticalOverlapRatio;
        var blockBelow = (runRect.Bottom - margin) < blockRect.Top;
        var runBelow = !blockBelow && (runRect.Top + margin) > blockRect.Bottom;
        if (runBelow || blockBelow)
        {
            var top = runBelow ? blockRect.Bottom - margin : runRect.Bottom - margin;
            var bottom = runBelow ? runRect.Top + margin : blockRect.Top + margin;
            return _lines.IsHorizontallySeparated(Math.Max(blockRect.Left, runRect.Left), top, Math.Min(blockRect.Right, runRect.Right), bottom);
        }

        var left = Math.Min(blockRect.Right, runRect.Right);
        var right = Math.Max(blockRect.Left, runRect.Left);
        return left < right && _lines.IsVerticallySeparated(left, runRect.Top, right, runRect.Bottom);
    }

    /// <summary>Gets whether white space may be combined with a block: it must follow in markup and lie on the same line.</summary>
    /// <param name="block">The block.</param>
    /// <param name="run">The run.</param>
    /// <param name="compareLine">The run that the run is on another line than, or null.</param>
    /// <returns>True when the white space is on the line of the last run.</returns>
    private bool IsWhiteSpaceCombinable(FixedSomBlock block, FixedSomTextRun run, FixedSomTextRun? compareLine) =>
        ReferenceEquals(block, _current)
        && compareLine is null
        && IsSpatiallyCombinable(block.BoundingRect, run.BoundingRect, run.DefaultCharWidth * WhiteSpaceInflateFactor, 0);

    /// <summary>Gets how far a run may be away from a block horizontally and still belong to it.</summary>
    /// <param name="block">The block.</param>
    /// <param name="run">The run.</param>
    /// <param name="compareLine">The run that the run is on another line than, or null.</param>
    /// <returns>The distance.</returns>
    private double GetHorizontalInflate(FixedSomBlock block, FixedSomTextRun run, FixedSomTextRun? compareLine)
    {
        var width = Math.Max(run.DefaultCharWidth, MinimumCharWidth);
        var heightRatio = GetRatio(block.LineHeight, run.BoundingRect.Height);
        var consecutive = ReferenceEquals(block, _current) && compareLine is null && heightRatio < ConsecutiveHeightRatio;
        return consecutive ? ConsecutiveInflate : width * HorizontalInflateFactor;
    }
}
