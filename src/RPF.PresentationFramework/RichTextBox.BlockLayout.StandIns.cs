// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Keeps where the stand-ins of inline user interface elements are in a layout, and whether the elements still have the size that the layout was made with.</content>
public partial class RichTextBox
{
    /// <summary>Finds the first top level block of a layout from which the inline stand-ins of every block still report the size that the layout was made with.</summary>
    /// <param name="layout">The layout, which keeps its states.</param>
    /// <param name="blocks">The number of blocks at the start that are to be taken.</param>
    /// <returns>The number of blocks at the start whose inline stand-ins report the same size.</returns>
    private static int LimitByStandIns(RichLayout layout, int blocks)
    {
        if (blocks <= 0 || layout.StandIns is not { } standIns || layout.Checkpoints is not { } checkpoints || blocks >= checkpoints.Count)
        {
            return blocks;
        }

        var end = checkpoints[blocks].GlyphCount;
        for (var index = 0; index < standIns.Count && standIns[index] < end; index++)
        {
            var glyph = standIns[index];
            if (!IsStandInCurrent(layout.Glyphs[glyph]))
            {
                return FindBlockOfGlyph(checkpoints, blocks, glyph);
            }
        }

        return blocks;
    }

    /// <summary>Finds the first top level block of a layout after which the inline stand-ins of every block still report the size that the layout was made with.</summary>
    /// <param name="layout">The layout, which keeps its states.</param>
    /// <param name="first">The index of the first block that is looked at.</param>
    /// <returns>The index of the first block after the last block from <paramref name="first"/> on whose inline stand-in reports another size, or <paramref name="first"/>.</returns>
    private static int FindCurrentStandInsFrom(RichLayout layout, int first)
    {
        if (layout.StandIns is not { } standIns || layout.Checkpoints is not { } checkpoints || first >= checkpoints.Count)
        {
            return first;
        }

        var start = checkpoints[first].GlyphCount;
        for (var index = standIns.Count - 1; index >= 0 && standIns[index] >= start; index--)
        {
            var glyph = standIns[index];
            if (!IsStandInCurrent(layout.Glyphs[glyph]))
            {
                return FindBlockOfGlyph(checkpoints, checkpoints.Count - 1, glyph) + 1;
            }
        }

        return first;
    }

    /// <summary>Checks whether every inline stand-in of a layout still reports the size that the layout was made with.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether every stand-in reports the same size.</returns>
    private static bool AreStandInsCurrent(RichLayout layout)
    {
        if (layout.StandIns is not { } standIns)
        {
            return true;
        }

        for (var index = 0; index < standIns.Count; index++)
        {
            if (!IsStandInCurrent(layout.Glyphs[standIns[index]]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks whether the stand-in of a glyph still reports the size that its line was laid out with.</summary>
    /// <param name="glyph">The glyph of an inline user interface container.</param>
    /// <returns>Whether the stand-in reports the same size.</returns>
    private static bool IsStandInCurrent(RichGlyph glyph) => glyph.Element is InlineUIContainer { Child: FlowMeasureProxy standIn } && standIn.IsMeasuredAsInLine();

    /// <summary>Finds the top level block that holds a glyph.</summary>
    /// <param name="checkpoints">The states before the blocks.</param>
    /// <param name="last">The index of a block at or after the block of the glyph.</param>
    /// <param name="glyph">The index of the glyph.</param>
    /// <returns>The index of the block.</returns>
    private static int FindBlockOfGlyph(List<FlowLayoutCheckpoint> checkpoints, int last, int glyph)
    {
        var block = last;
        while (block > 0 && checkpoints[block].GlyphCount > glyph)
        {
            block--;
        }

        return block;
    }

    /// <summary>Keeps where the inline stand-ins of the layout are.</summary>
    private sealed partial class FlowBlockLayoutBuilder
    {
        /// <summary>The indices of the glyphs of inline stand-ins found so far, or null when none were found.</summary>
        private List<int>? _standIns;

        /// <summary>The index of the first glyph that was not looked at for inline stand-ins.</summary>
        private int _standInScan;

        /// <summary>Takes the inline stand-ins of the glyphs that were taken from an earlier layout.</summary>
        /// <param name="earlier">The earlier layout.</param>
        /// <param name="glyphCount">The number of glyphs taken from its start.</param>
        private void TakeStandIns(RichLayout earlier, int glyphCount)
        {
            if (earlier.StandIns is { } standIns)
            {
                for (var index = 0; index < standIns.Count && standIns[index] < glyphCount; index++)
                {
                    (_standIns ??= []).Add(standIns[index]);
                }
            }

            _standInScan = glyphCount;
        }

        /// <summary>Takes the inline stand-ins of the glyphs at the end of an earlier layout that were moved into this layout.</summary>
        /// <param name="earlier">The earlier layout.</param>
        /// <param name="firstGlyph">The index in the earlier layout of the first glyph that was moved.</param>
        /// <param name="shift">The index in this layout of a glyph less its index in the earlier layout.</param>
        private void TakeTailStandIns(RichLayout earlier, int firstGlyph, int shift)
        {
            if (earlier.StandIns is { } standIns)
            {
                var index = standIns.Count;
                while (index > 0 && standIns[index - 1] >= firstGlyph)
                {
                    index--;
                }

                for (; index < standIns.Count; index++)
                {
                    (_standIns ??= []).Add(standIns[index] + shift);
                }
            }

            _standInScan = _glyphs.Count;
        }

        /// <summary>Looks for inline stand-ins in the glyphs that were laid out since the last look.</summary>
        private void ScanStandIns()
        {
            for (var index = _standInScan - _glyphBase; index < _glyphs.Count; index++)
            {
                if (_glyphs[index].Element is InlineUIContainer { Child: FlowMeasureProxy })
                {
                    (_standIns ??= []).Add(_glyphBase + index);
                }
            }

            _standInScan = _glyphBase + _glyphs.Count;
        }
    }
}
