// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Assembles bounded unhinted TrueType contours in font design space.</summary>
/// <remarks>
/// Supports XY placement and attachment to ordinary contour points. Phantom-point
/// attachments fail explicitly. Pixel grid rounding, hinting,
/// variations, em scaling, y inversion and WPF geometry-object conversion are not applied.
/// Returned closed contours use nonzero winding without flattening quadratic curves.
/// </remarks>
internal sealed partial class OpenTypeGlyphOutline
{
    /// <summary>Initializes a new instance of the <see cref="OpenTypeGlyphOutline"/> class.</summary>
    /// <param name="contours">The exclusively owned, complete output contours.</param>
    private OpenTypeGlyphOutline(Contour[] contours) => Contours = Array.AsReadOnly(contours);

    /// <summary>Gets immutable closed contour commands in design space.</summary>
    internal IReadOnlyList<Contour> Contours { get; }

    /// <summary>Assembles raw glyphs and converts their points to bounded exact curve commands.</summary>
    /// <param name="graph">The validated raw glyph graph.</param>
    /// <param name="limits">The independent intermediate-storage and output-command budgets.</param>
    /// <returns>The immutable unhinted contour outline.</returns>
    /// <exception cref="InvalidDataException">An attachment, finite-arithmetic check or resource limit fails.</exception>
    /// <exception cref="NotSupportedException">A component references a phantom point.</exception>
    internal static OpenTypeGlyphOutline Create(OpenTypeGlyphGraph graph, ExpansionLimits limits)
        => Create(graph, limits, CoordinatePolicy.Mathematical);

    /// <summary>Assembles bounded contours using the selected coordinate policy.</summary>
    /// <param name="graph">The validated raw glyph graph.</param>
    /// <param name="limits">The independent intermediate-storage and output-command budgets.</param>
    /// <param name="policy">The coordinate domain for component placement and cached points.</param>
    /// <param name="synthesizeAbsentComponents">Whether to assemble missing glyph records as singleton component contours.</param>
    /// <param name="transform">An optional transform of each assembled real point before contour conversion.</param>
    /// <returns>The immutable unhinted contour outline.</returns>
    private static OpenTypeGlyphOutline Create(
        OpenTypeGlyphGraph graph,
        ExpansionLimits limits,
        CoordinatePolicy policy,
        bool synthesizeAbsentComponents = false,
        Func<OutlinePoint, OutlinePoint>? transform = null)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ValidateLimits(limits);
        var state = new AssemblyState(graph, limits, policy, synthesizeAbsentComponents);
        var shape = Assemble(state);
        if (transform is not null)
        {
            foreach (ref var point in shape.Points.AsSpan())
            {
                point = point with { Position = transform(point.Position) };
            }
        }

        return new(ConvertContours(shape, state.Budget));
    }

    /// <summary>Validates explicit nonnegative resource limits.</summary>
    /// <param name="limits">The caller's limits.</param>
    private static void ValidateLimits(ExpansionLimits limits)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaximumStoredPoints);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaximumStoredContours);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaximumSegments);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaximumComponentOperations);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaximumDepth);
    }

    /// <summary>Assembles each node once without recursive calls or cached-depth bypasses.</summary>
    /// <param name="state">The complete mutable assembly state.</param>
    /// <returns>The assembled root shape.</returns>
    private static Shape Assemble(AssemblyState state)
    {
        AddFrame(state, state.Graph.RootGlyphId, 0);
        while (state.Stack.Count != 0)
        {
            var frame = state.Stack[^1];
            var node = state.Graph.Glyphs[frame.Id];
            if (frame.NextComponent == node.Components.Count)
            {
                CompleteFrame(state, frame.Id, node);
                continue;
            }

            state.Budget.ChargeComponent();
            var child = node.Components[frame.NextComponent].GlyphId;
            state.Stack[^1] = frame with { NextComponent = frame.NextComponent + 1 };
            Require(!state.Active.Contains(child));
            var depth = frame.Depth + 1;
            Require(depth <= state.MaximumDepth);
            if (state.Shapes.ContainsKey(child))
            {
                var height = state.Heights[child];
                Require((long)depth + height <= state.MaximumDepth);
                state.Heights[frame.Id] = Math.Max(state.Heights[frame.Id], height + 1);
                continue;
            }

            AddFrame(state, child, depth);
        }

        return state.Shapes[state.Graph.RootGlyphId];
    }

    /// <summary>Starts one checked active-path frame.</summary>
    /// <param name="state">The assembly storage.</param>
    /// <param name="id">The glyph ID.</param>
    /// <param name="depth">The current path depth.</param>
    private static void AddFrame(AssemblyState state, ushort id, int depth)
    {
        Require(state.Graph.Glyphs.ContainsKey(id));
        Require(state.Active.Add(id));
        state.Heights.Add(id, 0);
        state.Stack.Add(new(id, 0, depth));
    }

    /// <summary>Publishes one complete cached shape and its verified subtree height.</summary>
    /// <param name="state">The assembly storage.</param>
    /// <param name="id">The completing glyph ID.</param>
    /// <param name="node">The decoded raw node.</param>
    private static void CompleteFrame(AssemblyState state, ushort id, OpenTypeGlyphGraph.Glyph node)
    {
        var shape = node.Components.Count == 0 ? AssembleSimple(node, state) : AssembleComposite(node, state);
        if (state.SignedWordRange)
        {
            foreach (var point in shape.Points)
            {
                ValidateSignedWordPoint(point.Position);
            }
        }

        state.Shapes.Add(id, shape);
        _ = state.Active.Remove(id);
        state.Stack.RemoveAt(state.Stack.Count - 1);
        if (state.Stack.Count == 0)
        {
            return;
        }

        var parent = state.Stack[^1].Id;
        state.Heights[parent] = Math.Max(state.Heights[parent], state.Heights[id] + 1);
    }

    /// <summary>Copies a simple glyph after charging all intermediate storage.</summary>
    /// <param name="node">The raw simple or empty node.</param>
    /// <param name="state">The assembly storage and budgets.</param>
    /// <returns>The assembled real-point shape.</returns>
    private static Shape AssembleSimple(OpenTypeGlyphGraph.Glyph node, AssemblyState state)
    {
        if (state.SynthesizeAbsentComponents && node.GlyphId != state.Graph.RootGlyphId && node.ContourCount is null)
        {
            state.Budget.ChargeStorage(1, 1);
            return new([new(default, true)], [0]);
        }

        state.Budget.ChargeStorage(node.Points.Count, node.ContourEnds.Count);
        var points = new RealPoint[node.Points.Count];
        var ends = new int[node.ContourEnds.Count];
        for (var i = 0; i < points.Length; i++)
        {
            var point = node.Points[i];
            points[i] = new(new(point.X, point.Y), (point.Flags & OnCurveMask) != 0);
        }

        for (var i = 0; i < ends.Length; i++)
        {
            ends[i] = node.ContourEnds[i];
        }

        return new(points, ends);
    }
}
