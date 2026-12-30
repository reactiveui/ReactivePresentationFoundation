// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Media;

/// <summary>Decodes a bounded reachable graph of raw TrueType glyph descriptions.</summary>
/// <remarks>
/// The graph preserves simple points and composite records; it does not flatten
/// transforms, resolve point attachments, add phantom points, interpret instructions,
/// apply variations or create rendering geometry. Budgets count unique decoded data,
/// not hypothetical flattened instances. Unreachable glyph payloads are not decoded.
/// </remarks>
internal sealed partial class OpenTypeGlyphGraph
{
    /// <summary>Initializes a new instance of the <see cref="OpenTypeGlyphGraph"/> class.</summary>
    /// <param name="rootGlyphId">The requested root.</param>
    /// <param name="glyphs">The exclusively owned, complete reachable graph.</param>
    /// <param name="profile">The font's declared maximum-profile limits.</param>
    /// <param name="rootComponentDepth">The greatest component-edge depth from the root.</param>
    private OpenTypeGlyphGraph(ushort rootGlyphId, Dictionary<ushort, Glyph> glyphs, MaximumProfile profile, int rootComponentDepth)
    {
        RootGlyphId = rootGlyphId;
        Glyphs = new ReadOnlyDictionary<ushort, Glyph>(glyphs);
        Profile = profile;
        RootComponentDepth = rootComponentDepth;
    }

    /// <summary>Gets the requested root identifier.</summary>
    internal ushort RootGlyphId { get; }

    /// <summary>Gets all unique reachable glyphs, indexed by identifier.</summary>
    internal IReadOnlyDictionary<ushort, Glyph> Glyphs { get; }

    /// <summary>Gets the font's declared maximum-profile limits.</summary>
    internal MaximumProfile Profile { get; }

    /// <summary>Gets the greatest component-edge depth from the root.</summary>
    internal int RootComponentDepth { get; }

    /// <summary>Reads a reachable simple/composite graph with explicit work and allocation bounds.</summary>
    /// <param name="data">The complete standalone TrueType SFNT.</param>
    /// <param name="glyphId">The requested root identifier.</param>
    /// <param name="limits">The caller's complete resource limits.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The immutable raw graph.</returns>
    /// <exception cref="InvalidDataException">A table, reachable glyph, graph edge or resource limit is invalid.</exception>
    internal static OpenTypeGlyphGraph Read(ReadOnlySpan<byte> data, int glyphId, ReadLimits limits, int directoryOffset = 0)
    {
        ValidateLimits(limits);
        return Read(data, ReadTables(data, directoryOffset), glyphId, limits);
    }

    /// <summary>Reads a reachable simple/composite graph from the glyph tables that were validated before.</summary>
    /// <param name="data">The complete font bytes that <paramref name="tables"/> was read from.</param>
    /// <param name="tables">The validated glyph tables of the face.</param>
    /// <param name="glyphId">The requested root identifier.</param>
    /// <param name="limits">The caller's complete resource limits.</param>
    /// <param name="rounded">Whether to keep the integer design points of the instantiated font.</param>
    /// <returns>The immutable raw graph.</returns>
    /// <exception cref="InvalidDataException">A reachable glyph, graph edge or resource limit is invalid.</exception>
    internal static OpenTypeGlyphGraph Read(ReadOnlySpan<byte> data, GlyphTables tables, int glyphId, ReadLimits limits, bool rounded = false)
    {
        ArgumentNullException.ThrowIfNull(tables);
        ValidateLimits(limits);
        ArgumentOutOfRangeException.ThrowIfNegative(glyphId);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyphId, tables.GlyphCount);
        var glyf = data.Slice(tables.GlyphData.Offset, tables.GlyphData.Length);
        var budget = new Budget(limits);
        var nodes = Traverse(glyf, tables.Offsets, (ushort)glyphId, budget, limits.MaximumDepth, out var rootComponentDepth);
        if (!rounded && tables.Instance is { } instance)
        {
            ApplyExact(nodes, data.Slice(instance.Offset, instance.Length));
        }

        return new((ushort)glyphId, nodes, tables.Profile, rootComponentDepth);
    }

    /// <summary>Validates limits before reading or allocating any font data.</summary>
    /// <param name="limits">The caller's budgets.</param>
    internal static void ValidateLimits(ReadLimits limits)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limits.MaximumGlyphs);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaximumPoints);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaximumComponents);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaximumInstructionBytes);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaximumDepth);
    }

    /// <summary>Normalizes and validates the complete short or long loca index.</summary>
    /// <param name="data">The complete font.</param>
    /// <param name="tables">The validated table directory.</param>
    /// <param name="head">The complete font header.</param>
    /// <param name="glyphCount">The nonzero glyph count.</param>
    /// <param name="glyfLength">The byte length of the glyph-data table.</param>
    /// <returns>The monotonic, bounded glyph-data offsets.</returns>
    private static int[] ReadLocations(ReadOnlySpan<byte> data, Dictionary<uint, OpenTypeFontMetrics.TableRange> tables, ReadOnlySpan<byte> head, int glyphCount, int glyfLength)
    {
        Require(I16(head, GlyphDataFormatOffset) == 0);

        var format = I16(head, LocaFormatOffset);
        var entrySize = format switch
        {
            0 => WordSize,
            1 => DoubleWordSize,
            _ => throw new InvalidDataException("The TrueType loca format is not 0 or 1."),
        };
        var loca = OpenTypeFontMetrics.GetTable(data, tables, LocaTag, (glyphCount + 1) * entrySize);
        var offsets = new int[glyphCount + 1];
        for (var i = 0; i < offsets.Length; i++)
        {
            var offset = format == 0 ? (uint)(U16(loca, i * WordSize) * WordSize) : U32(loca, i * DoubleWordSize);
            Require(offset <= glyfLength && (i == 0 || offset >= offsets[i - 1]));
            offsets[i] = (int)offset;
        }

        return offsets;
    }

    /// <summary>Walks the graph iteratively, detecting active-path cycles and cached depth violations.</summary>
    /// <param name="glyf">The complete glyph-data table.</param>
    /// <param name="offsets">The validated loca offsets.</param>
    /// <param name="root">The root glyph.</param>
    /// <param name="budget">The remaining unique-data budgets.</param>
    /// <param name="maximumDepth">The maximum component-edge path length.</param>
    /// <param name="rootComponentDepth">The longest component-edge path from the root.</param>
    /// <returns>The unique reachable glyph nodes.</returns>
    private static Dictionary<ushort, Glyph> Traverse(ReadOnlySpan<byte> glyf, int[] offsets, ushort root, Budget budget, int maximumDepth, out int rootComponentDepth)
    {
        var traversal = new TraversalState(offsets.Length - 1);
        var nodes = traversal.Nodes;
        var states = traversal.States;
        var heights = traversal.Heights;
        var stack = traversal.Stack;
        AddNode(glyf, offsets, root, 0, budget, traversal);
        while (stack.Count != 0)
        {
            var frame = stack[^1];
            var node = nodes[frame.GlyphId];
            if (frame.NextComponent == node.Components.Count)
            {
                FinishNode(frame.GlyphId, states, heights, stack);
                continue;
            }

            var child = node.Components[frame.NextComponent].GlyphId;
            stack[^1] = frame with { NextComponent = frame.NextComponent + 1 };
            Require(states.GetValueOrDefault(child) != ActiveState);
            var depth = frame.Depth + 1;
            Require(depth <= maximumDepth);
            if (states.GetValueOrDefault(child) == CompleteState)
            {
                Require((long)depth + heights.GetValueOrDefault(child) <= maximumDepth);
                heights[frame.GlyphId] = Math.Max(heights.GetValueOrDefault(frame.GlyphId), heights.GetValueOrDefault(child) + 1);
                continue;
            }

            AddNode(glyf, offsets, child, depth, budget, traversal);
        }

        rootComponentDepth = heights.GetValueOrDefault(root);
        return nodes;
    }

    /// <summary>Decodes one unique node after charging its node budget.</summary>
    /// <param name="glyf">The complete glyph-data table.</param>
    /// <param name="offsets">The validated offsets.</param>
    /// <param name="id">The new node ID.</param>
    /// <param name="depth">The current path depth.</param>
    /// <param name="budget">The remaining budgets.</param>
    /// <param name="traversal">The grouped traversal storage.</param>
    private static void AddNode(ReadOnlySpan<byte> glyf, int[] offsets, ushort id, int depth, Budget budget, TraversalState traversal)
    {
        budget.ChargeGlyph();
        var node = ReadGlyph(glyf.Slice(offsets[id], offsets[id + 1] - offsets[id]), id, traversal.GlyphCount, budget);
        traversal.Nodes.Add(id, node);
        traversal.States[id] = ActiveState;
        traversal.Stack.Add(new(id, 0, depth));
    }

    /// <summary>Completes a node and propagates its subtree height to its active parent.</summary>
    /// <param name="id">The completed node.</param>
    /// <param name="states">The traversal states.</param>
    /// <param name="heights">The completed subtree heights.</param>
    /// <param name="stack">The active path.</param>
    private static void FinishNode(ushort id, Dictionary<ushort, byte> states, Dictionary<ushort, int> heights, List<Frame> stack)
    {
        states[id] = CompleteState;
        stack.RemoveAt(stack.Count - 1);
        if (stack.Count == 0)
        {
            return;
        }

        var parent = stack[^1].GlyphId;
        heights[parent] = Math.Max(heights.GetValueOrDefault(parent), heights.GetValueOrDefault(id) + 1);
    }

    /// <summary>Reads one glyph header and its complete simple or composite record payload.</summary>
    /// <param name="data">The loca-bounded glyph bytes.</param>
    /// <param name="id">The glyph ID.</param>
    /// <param name="glyphCount">The exclusive child glyph ID limit.</param>
    /// <param name="budget">The remaining budgets.</param>
    /// <returns>The raw immutable node.</returns>
    private static Glyph ReadGlyph(ReadOnlySpan<byte> data, ushort id, int glyphCount, Budget budget)
    {
        if (data.IsEmpty)
        {
            return new(id, null, null, [], [], [], []);
        }

        Require(data.Length >= GlyphHeaderLength);
        var reader = new GlyphReader(data);
        var contours = reader.ReadInt16();
        var bounds = new GlyphBounds(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16());
        Require(bounds.XMin <= bounds.XMax && bounds.YMin <= bounds.YMax);
        return contours < 0 ? ReadComposite(ref reader, id, contours, bounds, glyphCount, budget) : ReadSimple(ref reader, id, contours, bounds, budget);
    }

    /// <summary>Reads copied instructions after checking both the data and allocation budget.</summary>
    /// <param name="reader">The current glyph reader.</param>
    /// <param name="budget">The remaining budgets.</param>
    /// <returns>The uninterpreted instruction bytes.</returns>
    private static byte[] ReadInstructions(ref GlyphReader reader, Budget budget)
    {
        var length = reader.ReadUInt16();
        var bytes = reader.ReadBytes(length);
        budget.ChargeInstructions(length);
        return bytes.ToArray();
    }
}
