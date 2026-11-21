// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMFixedBlock.cs.
namespace System.Windows.Documents;

/// <summary>A paragraph of a fixed page: text runs that belong together, with the bounds that hold them.</summary>
internal sealed class FixedSomBlock : IFixedSomBox
{
    /// <summary>The height ratio below which a last run is taken for a subscript or a superscript.</summary>
    private const double ScriptRatio = 0.75;

    /// <summary>The number of runs from which a run before the last one exists.</summary>
    private const int MinRunsForScript = 2;

    /// <summary>The number of left to right runs.</summary>
    private int _ltrCount;

    /// <summary>The number of right to left runs.</summary>
    private int _rtlCount;

    /// <summary>Gets the bounds of all runs, in the coordinates of the page.</summary>
    public Rect BoundingRect { get; private set; } = Rect.Empty;

    /// <inheritdoc/>
    public bool IsRtl => _rtlCount > _ltrCount;

    /// <summary>Gets the runs of the block, in reading order after <see cref="SortRuns"/>.</summary>
    internal List<FixedSomTextRun> Runs { get; } = [];

    /// <summary>Gets the image that the block holds instead of text, or null.</summary>
    internal FixedSomImage? Image { get; private set; }

    /// <summary>Gets a value indicating whether the block is one image that has no text around it.</summary>
    internal bool IsFloatingImage => Image is not null;

    /// <summary>Gets the rotation and scale of the first run; the offsets are zero.</summary>
    internal Matrix Matrix { get; private set; }

    /// <summary>Gets a value indicating whether the block holds only white space.</summary>
    internal bool IsWhiteSpace => Runs.Count > 0 && AreAllWhiteSpace(Runs);

    /// <summary>Gets the height of a line of the block.</summary>
    internal double LineHeight
    {
        get
        {
            if (Runs.Count == 0)
            {
                return 0;
            }

            var last = Runs[^1];
            return Runs.Count >= MinRunsForScript && IsScript(Runs[^MinRunsForScript], last) ? Runs[^MinRunsForScript].BoundingRect.Height : last.BoundingRect.Height;
        }
    }

    /// <summary>Adds a run to the block.</summary>
    /// <param name="run">The run.</param>
    internal void AddRun(FixedSomTextRun run)
    {
        Runs.Add(run);
        BoundingRect = BoundingRect.IsEmpty ? run.BoundingRect : Rect.Union(BoundingRect, run.BoundingRect);
        if (Runs.Count == 1)
        {
            var matrix = run.Matrix;
            matrix.OffsetX = 0;
            matrix.OffsetY = 0;
            Matrix = matrix;
        }

        run.Block = this;
        if (run.IsWhiteSpace)
        {
            return;
        }

        if (run.IsRtl)
        {
            _rtlCount++;
        }
        else
        {
            _ltrCount++;
        }
    }

    /// <summary>Makes the image the content of the block.</summary>
    /// <param name="image">The image.</param>
    internal void AddImage(FixedSomImage image)
    {
        Image = image;
        BoundingRect = image.BoundingRect;
        var matrix = image.Matrix;
        matrix.OffsetX = 0;
        matrix.OffsetY = 0;
        Matrix = matrix;
    }

    /// <summary>Adds the runs of another block to this block.</summary>
    /// <param name="block">The other block.</param>
    internal void CombineWith(FixedSomBlock block)
    {
        for (var index = 0; index < block.Runs.Count; index++)
        {
            AddRun(block.Runs[index]);
        }
    }

    /// <summary>Puts the runs of the block in reading order.</summary>
    internal void SortRuns() => Runs.Sort(FixedSomTextRun.Compare);

    /// <summary>Gets whether every run holds only white space.</summary>
    /// <param name="runs">The runs.</param>
    /// <returns>True when no run holds other characters.</returns>
    private static bool AreAllWhiteSpace(List<FixedSomTextRun> runs)
    {
        for (var index = 0; index < runs.Count; index++)
        {
            if (!runs[index].IsWhiteSpace)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether a last run is a subscript or a superscript of the run before it.</summary>
    /// <param name="run">The run before the last run.</param>
    /// <param name="last">The last run.</param>
    /// <returns>True when the last run is clearly smaller and shares no edge with the other run.</returns>
    private static bool IsScript(FixedSomTextRun run, FixedSomTextRun last)
    {
        var runRect = run.BoundingRect;
        var lastRect = last.BoundingRect;
        return (lastRect.Height / runRect.Height) < ScriptRatio
            && !LayoutTransformMath.AreClose(runRect.Left, lastRect.Left)
            && !LayoutTransformMath.AreClose(runRect.Right, lastRect.Right)
            && !LayoutTransformMath.AreClose(runRect.Top, lastRect.Top)
            && !LayoutTransformMath.AreClose(runRect.Bottom, lastRect.Bottom);
    }
}
