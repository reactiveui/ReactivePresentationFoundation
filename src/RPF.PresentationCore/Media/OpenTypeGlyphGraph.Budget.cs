// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Tracks allocation budgets while decoding raw glyph data.</summary>
internal sealed partial class OpenTypeGlyphGraph
{
    /// <summary>Tracks remaining unique-data budgets before allocation.</summary>
    private sealed class Budget
    {
        /// <summary>The remaining node count.</summary>
        private int _glyphs;

        /// <summary>The remaining decoded point count.</summary>
        private int _points;

        /// <summary>The remaining component-record count.</summary>
        private int _components;

        /// <summary>The remaining copied instruction bytes.</summary>
        private int _instructions;

        /// <summary>Initializes a new instance of the <see cref="Budget"/> class.</summary>
        /// <param name="limits">The validated budgets.</param>
        internal Budget(ReadLimits limits)
        {
            _glyphs = limits.MaximumGlyphs;
            _points = limits.MaximumPoints;
            _components = limits.MaximumComponents;
            _instructions = limits.MaximumInstructionBytes;
        }

        /// <summary>Gets the remaining point capacity before allocating contour endpoints.</summary>
        internal int RemainingPoints => _points;

        /// <summary>Charges one unique glyph node.</summary>
        internal void ChargeGlyph() => Charge(ref _glyphs, 1);

        /// <summary>Charges a complete simple-glyph point array.</summary>
        /// <param name="count">The decoded point count.</param>
        internal void ChargePoints(int count) => Charge(ref _points, count);

        /// <summary>Charges one component record.</summary>
        internal void ChargeComponent() => Charge(ref _components, 1);

        /// <summary>Charges a copied instruction buffer.</summary>
        /// <param name="count">The instruction byte count.</param>
        internal void ChargeInstructions(int count) => Charge(ref _instructions, count);

        /// <summary>Checks and deducts one nonnegative resource charge.</summary>
        /// <param name="remaining">The remaining capacity.</param>
        /// <param name="count">The requested charge.</param>
        private static void Charge(ref int remaining, int count)
        {
            Require(count <= remaining);
            remaining -= count;
        }
    }
}
