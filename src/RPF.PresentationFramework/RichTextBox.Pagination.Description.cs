// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Resumes a fresh pagination description without rebuilding completed lines.</content>
public partial class RichTextBox
{
    /// <summary>The unfinished description of a layout held by a pagination run.</summary>
    internal interface IPaginationDescription
    {
        /// <summary>Continues from the last completed batch or block.</summary>
        /// <param name="deadline">The timestamp after which the caller regains control.</param>
        /// <returns>The complete description or null while there is more work.</returns>
        FlowPaginationModel? Advance(long deadline);
    }

    /// <summary>Retains the break state across block boundaries even when the dispatcher runs between them.</summary>
    private sealed partial class PaginationCollector : IPaginationDescription
    {
        /// <summary>Maximum glyphs or units processed before checking the clock.</summary>
        private const int BatchSize = 128;

        /// <summary>The stable layout being described, absent when updating an earlier model in place.</summary>
        private readonly RichLayout? _source;

        /// <summary>Offsets into each output list at the start of a block.</summary>
        private readonly BlockStarts _starts;

        /// <summary>The first glyph that has not contributed to line extents.</summary>
        private int _nextGlyph;

        /// <summary>The first top-level block not yet collected.</summary>
        private int _nextBlock;

        /// <summary>The first unit whose layout values have not been saved.</summary>
        private int _nextUnit;

        /// <summary>Whether any batch contained an embedded child requiring measurement.</summary>
        private bool _embedded;

        /// <summary>Initializes a new instance of the <see cref="PaginationCollector"/> class.</summary>
        /// <param name="layout">The new layout to describe.</param>
        internal PaginationCollector(RichLayout layout)
            : this([], [], [], [], default)
        {
            _source = layout;
            if (layout.Root is { } root)
            {
                var size = root.Children.Count + 1;
                _starts = new(new int[size], new int[size], new int[size]);
            }
        }

        /// <inheritdoc/>
        FlowPaginationModel? IPaginationDescription.Advance(long deadline)
        {
            var layout = _source!;
            var glyphs = layout.Glyphs;
            while (_nextGlyph < glyphs.Count)
            {
                var end = _nextGlyph + Math.Min(BatchSize, glyphs.Count - _nextGlyph);
                _embedded |= AddToLines(glyphs, _nextGlyph, end, lines);
                _nextGlyph = end;
                if (Expired(deadline))
                {
                    return null;
                }
            }

            if (layout.Root is not { } root)
            {
                return new(units, obstacles, layout.Height, figures) { HasEmbeddedElements = _embedded, Layout = layout };
            }

            while (_nextBlock < root.Children.Count)
            {
                CollectBlocks(root, _nextBlock, _nextBlock + 1, _starts);
                _nextBlock++;
                if (Expired(deadline))
                {
                    return null;
                }
            }

            while (_nextUnit < units.Count)
            {
                var end = _nextUnit + Math.Min(BatchSize, units.Count - _nextUnit);
                SealUnits(units, _nextUnit, end);
                _nextUnit = end;
                if (_nextUnit < units.Count && Expired(deadline))
                {
                    return null;
                }
            }

            return new(units, obstacles, layout.Height, figures)
            {
                HasEmbeddedElements = _embedded,
                BlockUnitStarts = _starts.Units,
                BlockObstacleStarts = _starts.Obstacles,
                BlockFigureStarts = _starts.Figures,
                CarriesBreaks = CarriesBreaks,
                Layout = layout,
            };
        }

        /// <summary>Checks the dispatcher budget without reading the clock on synchronous runs.</summary>
        /// <param name="deadline">The timestamp at which to yield.</param>
        /// <returns>Whether the slice has elapsed.</returns>
        private static bool Expired(long deadline) => deadline != long.MaxValue && Stopwatch.GetTimestamp() >= deadline;
    }
}
