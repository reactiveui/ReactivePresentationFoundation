// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines finite-arithmetic constants and bounded memoized assembly storage.</summary>
internal sealed partial class OpenTypeGlyphOutline
{
    /// <summary>The raw point on-curve bit.</summary>
    private const byte OnCurveMask = 0x01;

    /// <summary>The composite signed-XY-argument bit.</summary>
    private const ushort XyArgumentsMask = 0x0002;

    /// <summary>The component offset-scaling bit.</summary>
    private const ushort ScaledOffsetMask = 0x0800;

    /// <summary>The component unscaled-offset bit.</summary>
    private const ushort UnscaledOffsetMask = 0x1000;

    /// <summary>The number of phantom points following real contour points.</summary>
    private const int PhantomPointCount = 4;

    /// <summary>The exact divisor for signed F2DOT14 coefficients.</summary>
    private const double FixedPointScale = 16_384;

    /// <summary>The number of native component product steps per design unit.</summary>
    private const double ComponentProductScale = 64;

    /// <summary>The divisor for implied-point averages.</summary>
    private const double MidpointDivisor = 2;

    /// <summary>Selects the coordinate checks for an assembly.</summary>
    private enum CoordinatePolicy
    {
        /// <summary>Allows all finite mathematical coordinates.</summary>
        Mathematical,

        /// <summary>Bounds intermediates to signed-word range while allowing fractional values.</summary>
        SignedWordRange,

        /// <summary>Bounds intermediates to signed-word range and requires each affine product to be integral.</summary>
        SignedWordRangeWithIntegralProducts,

        /// <summary>Rounds each affine product to native geometry precision and bounds intermediates to signed-word range.</summary>
        Geometry,
    }

    /// <summary>Rejects invalid attachment targets, nonfinite arithmetic and exhausted budgets.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidDataException("The unhinted glyph assembly contains an invalid attachment, nonfinite coordinate or exceeded resource limit.");
    }

    /// <summary>Stores an iterative assembly frame.</summary>
    /// <param name="Id">The raw glyph ID.</param>
    /// <param name="NextComponent">The next component to visit.</param>
    /// <param name="Depth">The root-to-node component-edge count.</param>
    private readonly record struct Frame(ushort Id, int NextComponent, int Depth);

    /// <summary>Tracks all actual cached point/contour storage and emitted segment operations.</summary>
    private sealed class ExpansionBudget
    {
        /// <summary>The remaining stored point slots.</summary>
        private int _points;

        /// <summary>The remaining stored contour endpoint slots.</summary>
        private int _contours;

        /// <summary>The remaining emitted segment commands.</summary>
        private int _segments;

        /// <summary>The remaining processed component records.</summary>
        private int _components;

        /// <summary>Initializes a new instance of the <see cref="ExpansionBudget"/> class.</summary>
        /// <param name="limits">The validated limits.</param>
        internal ExpansionBudget(ExpansionLimits limits)
        {
            _points = limits.MaximumStoredPoints;
            _contours = limits.MaximumStoredContours;
            _segments = limits.MaximumSegments;
            _components = limits.MaximumComponentOperations;
        }

        /// <summary>Gets the remaining point storage before planning a complete allocation.</summary>
        internal int RemainingPoints => _points;

        /// <summary>Gets the remaining contour storage before planning a complete allocation.</summary>
        internal int RemainingContours => _contours;

        /// <summary>Charges both exact-sized shape buffers before allocation.</summary>
        /// <param name="points">The point slots.</param>
        /// <param name="contours">The endpoint slots.</param>
        internal void ChargeStorage(int points, int contours)
        {
            Require(points <= _points && contours <= _contours);
            _points -= points;
            _contours -= contours;
        }

        /// <summary>Charges one actual emitted output command.</summary>
        internal void ChargeSegment()
        {
            Require(_segments != 0);
            _segments--;
        }

        /// <summary>Charges one component processing operation.</summary>
        internal void ChargeComponent()
        {
            Require(_components != 0);
            _components--;
        }
    }

    /// <summary>Groups all mutable state for one independent bounded assembly.</summary>
    private sealed class AssemblyState
    {
        /// <summary>Initializes a new instance of the <see cref="AssemblyState"/> class.</summary>
        /// <param name="graph">The validated raw graph.</param>
        /// <param name="limits">The validated expansion limits.</param>
        /// <param name="policy">The coordinate domain for this assembly.</param>
        /// <param name="synthesizeAbsentComponents">Whether to assemble missing glyph records as singleton component contours.</param>
        internal AssemblyState(OpenTypeGlyphGraph graph, ExpansionLimits limits, CoordinatePolicy policy, bool synthesizeAbsentComponents)
        {
            Graph = graph;
            Budget = new(limits);
            MaximumDepth = limits.MaximumDepth;
            Policy = policy;
            SynthesizeAbsentComponents = synthesizeAbsentComponents;
        }

        /// <summary>Gets the raw input graph.</summary>
        internal OpenTypeGlyphGraph Graph { get; }

        /// <summary>Gets the remaining expansion budgets.</summary>
        internal ExpansionBudget Budget { get; }

        /// <summary>Gets the maximum component-edge depth.</summary>
        internal int MaximumDepth { get; }

        /// <summary>Gets the coordinate domain for this assembly.</summary>
        internal CoordinatePolicy Policy { get; }

        /// <summary>Gets whether missing glyph records become singleton contours when used as components.</summary>
        internal bool SynthesizeAbsentComponents { get; }

        /// <summary>Gets whether the caller selected signed-word intermediate coordinate limits; geometry assembly has no such limit.</summary>
        internal bool SignedWordRange => Policy is CoordinatePolicy.SignedWordRange or CoordinatePolicy.SignedWordRangeWithIntegralProducts;

        /// <summary>Gets the uniquely cached assembled shapes.</summary>
        internal Dictionary<ushort, Shape> Shapes { get; } = [];

        /// <summary>Gets the active traversal path identities.</summary>
        internal HashSet<ushort> Active { get; } = [];

        /// <summary>Gets completed subtree heights for cached-depth checks.</summary>
        internal Dictionary<ushort, int> Heights { get; } = [];

        /// <summary>Gets the iterative traversal frames.</summary>
        internal List<Frame> Stack { get; } = [];
    }
}
