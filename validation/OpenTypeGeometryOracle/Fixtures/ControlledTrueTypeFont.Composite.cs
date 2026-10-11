// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;

namespace RPF.FontOracle;

/// <summary>Builds independently controlled composite records and their complete font profile.</summary>
internal static partial class ControlledTrueTypeFont
{
    /// <summary>Creates a complete font with independently declared component records and bounds.</summary>
    /// <param name="fixture">The complete composite controls.</param>
    /// <returns>The checksum-adjusted font bytes.</returns>
    internal static byte[] CreateComposite(CompositeFixture fixture)
    {
        var font = Create(unitsPerEm: fixture.Units, bearing: fixture.LeafBearing, curve: new(fixture.Identity, null, null, fixture.LeafPoints));
        var tables = CopyFixtureTables(font);
        var glyphs = CopyFixtureGlyphs(tables);
        var maxp = tables[0x6D617870];
        UpdateCompositeLeaves(glyphs, maxp, fixture);

        var composites = DefaultComposites(fixture.LeafPoints);
        foreach (var pair in fixture.Glyphs)
        {
            composites[pair.Key] = pair.Value;
        }

        foreach (var pair in composites)
        {
            glyphs[pair.Key] = EncodeComposite(pair.Value);
        }

        var (glyf, loca) = GlyphTables(glyphs);
        tables[0x676C7966] = glyf;
        tables[0x6C6F6361] = loca;
        UpdateCompositeProfile(maxp, composites, fixture);
        UpdateCompositeBounds(tables[0x68656164], composites, fixture.LeafPoints);
        UpdateCompositeHorizontalMetrics(tables, fixture);

        if (fixture.VerticalMetrics)
        {
            AddVerticalTables(tables);
        }

        U32(tables[0x68656164], 0x08, 0);
        return Wrap(tables);
    }

    /// <summary>Creates a depth-three metric graph with exactly 32,758 or 32,759 expanded points.</summary>
    /// <param name="overLimit">Whether to add a curve and shorten the repeated polygon by one point.</param>
    /// <param name="attach">Whether to attach the second polygon by real points and use its metrics.</param>
    /// <returns>The independent font controls.</returns>
    internal static CompositeFixture MetricPointLimitFixture(bool overLimit, bool attach = false)
    {
        const int lastSupportedPointCount = 32_758;
        const int parentPoint = (lastSupportedPointCount / 0x02) - 0x03;
        const int childPoint = parentPoint + 1;
        var leafCount = (lastSupportedPointCount / 0x02) - (overLimit ? 1 : 0);
        var points = new FontPoint[leafCount];
        FontPoint[] triangle = [new(0x32, 0, true), new(0x1C2, 0, true), new(0x32, 0x258, true)];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = triangle[index % triangle.Length];
        }

        CompositeComponent child = new(0x0203, 0x04, 0x14, 0, []);
        CompositeComponent curve = new(0x03, 0x02, -0x1E, 0, []);
        CompositeComponent secondPolygon = attach ? new(0x0201, 1, parentPoint, childPoint, []) : new(0x03, 1, -0x1E, 0, []);
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [0x03] = new(new(overLimit ? (short)0x14 : (short)0x28, 0, 0x1FE, 0x258), overLimit ? [child, curve] : [child]),
            [0x04] = new(new(0x14, 0, 0x1EA, 0x258), [child with { Glyph = 0x06 }, secondPolygon]),
            [0x06] = new(new(0x46, 0, 0x1D6, 0x258), [child with { Glyph = 1 }]),
        };
        return new(glyphs, LeafBearing: 0x75, LeafPoints: points);
    }

    /// <summary>Replaces simple glyph bodies with independently controlled contour endpoints or instructions.</summary>
    /// <param name="glyphs">The mutable glyph payloads.</param>
    /// <param name="maxp">The mutable maximum profile.</param>
    /// <param name="fixture">The independent controls for the simple glyphs.</param>
    private static void UpdateCompositeLeaves(byte[][] glyphs, byte[] maxp, CompositeFixture fixture)
    {
        if (fixture.LeafEnds is { } ends && fixture.LeafPoints is { } points)
        {
            glyphs[1] = Simple(points, ends);
        }

        if (fixture.LeafHeaderMinimumX is { } minimum)
        {
            U16(glyphs[1], WordSize, minimum);
        }

        if (fixture.CurveHeaderMinimumX is { } curveMinimum)
        {
            U16(glyphs[0x02], WordSize, curveMinimum);
        }

        if (fixture.EmptyGlyphInstructions is { } instructions)
        {
            const int instructionLengthOffset = 10;
            const int instructionDataOffset = instructionLengthOffset + WordSize;
            var emptyGlyph = new byte[instructionDataOffset + instructions.Length];
            U16(emptyGlyph, instructionLengthOffset, instructions.Length);
            instructions.CopyTo(emptyGlyph.AsSpan(instructionDataOffset));
            glyphs[0x05] = emptyGlyph;
            U16(maxp, 0x1A, instructions.Length);
        }
        else if (fixture.EmptyGlyphHasHeader)
        {
            glyphs[0x05] = Convert.FromHexString("00000000000000000000");
        }

        if (fixture.MaterializedAbsentGlyph is { } singletonGlyph)
        {
            glyphs[singletonGlyph] = Simple([new(0, 0, true)]);
        }

        if (fixture.EmptyGlyphHeaderMinimumX is not { } emptyMinimum)
        {
            return;
        }

        U16(glyphs[0x05], WordSize, emptyMinimum);
    }

    /// <summary>Authors full metrics and optionally encodes the repeated advance as a bearing-only tail.</summary>
    /// <param name="tables">The mutable horizontal metric tables.</param>
    /// <param name="fixture">The independent metric declarations.</param>
    private static void UpdateCompositeHorizontalMetrics(Dictionary<uint, byte[]> tables, CompositeFixture fixture)
    {
        var metrics = tables[0x686D7478];
        if (fixture.Bearings is { } bearings)
        {
            foreach (var pair in bearings)
            {
                U16(metrics, (pair.Key * DoubleWordSize) + WordSize, pair.Value);
            }
        }

        if (fixture.Advances is { } advances)
        {
            foreach (var pair in advances)
            {
                U16(metrics, pair.Key * DoubleWordSize, pair.Value);
            }
        }

        var count = fixture.LongHorizontalMetricCount;
        if (count == GlyphCount)
        {
            return;
        }

        var longLength = count * DoubleWordSize;
        var compressed = new byte[longLength + ((GlyphCount - count) * WordSize)];
        metrics.AsSpan(0, longLength).CopyTo(compressed);
        for (var index = count; index < GlyphCount; index++)
        {
            metrics.AsSpan((index * DoubleWordSize) + WordSize, WordSize)
                .CopyTo(compressed.AsSpan(longLength + ((index - count) * WordSize)));
        }

        tables[0x686D7478] = compressed;
        U16(tables[0x68686561], 0x22, count);
    }

    /// <summary>Copies tables from the fixture writer without using the production parser.</summary>
    /// <param name="font">The complete fixture font.</param>
    /// <returns>The mutable independent table payloads.</returns>
    private static Dictionary<uint, byte[]> CopyFixtureTables(byte[] font)
    {
        var count = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(0x04));
        var tables = new Dictionary<uint, byte[]>();
        for (var index = 0; index < count; index++)
        {
            var record = DirectoryHeaderSize + (index * DirectoryRecordSize);
            var tag = BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record));
            var offset = checked((int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record + 0x08)));
            var length = checked((int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(record + 0x0C)));
            tables.Add(tag, font.AsSpan(offset, length).ToArray());
        }

        return tables;
    }

    /// <summary>Copies the seven known glyph slots from the fixture's long location array.</summary>
    /// <param name="tables">The independent table payloads.</param>
    /// <returns>The exclusively owned glyph bodies.</returns>
    private static byte[][] CopyFixtureGlyphs(Dictionary<uint, byte[]> tables)
    {
        var glyphs = new byte[GlyphCount][];
        var loca = tables[0x6C6F6361];
        var glyf = tables[0x676C7966];
        for (var index = 0; index < glyphs.Length; index++)
        {
            var start = checked((int)BinaryPrimitives.ReadUInt32BigEndian(loca.AsSpan(index * DoubleWordSize)));
            var end = checked((int)BinaryPrimitives.ReadUInt32BigEndian(loca.AsSpan((index + 1) * DoubleWordSize)));
            glyphs[index] = glyf.AsSpan(start, end - start).ToArray();
        }

        return glyphs;
    }

    /// <summary>Declares every default composite without reading production models.</summary>
    /// <param name="leafPoints">Optional replacement leaf coordinates that also determine otherwise-unreferenced default glyph bounds.</param>
    /// <returns>The independent default graph.</returns>
    private static Dictionary<int, CompositeGlyph> DefaultComposites(FontPoint[]? leafPoints)
    {
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [0x03] = new(new(0x19, 1, 0xE2, 0x12E), [new(0x0803, 1, 1, 0x03, [0x2000])]),
            [0x04] = new(new(0x19, 1, 0xE2, 0x12E), [new(0x0807, 1, 1, 0x03, [0x2000])]),
            [0x06] = new(new(0x32, 0, 0x1C2, 0x258), [new(0x0203, 1, 0, 0, [])]),
        };
        if (leafPoints is null)
        {
            return glyphs;
        }

        glyphs[0x03] = glyphs[0x03] with { Bounds = DefaultLeafBounds(leafPoints, true, false) };
        glyphs[0x04] = glyphs[0x04] with { Bounds = DefaultLeafBounds(leafPoints, true, true) };
        glyphs[0x06] = glyphs[0x06] with { Bounds = DefaultLeafBounds(leafPoints, false, false) };
        return glyphs;
    }

    /// <summary>Keeps the default identity/half-scale fixture headers consistent with a replaced simple leaf.</summary>
    /// <param name="points">The independent replacement leaf.</param>
    /// <param name="half">Whether the default component has half scale.</param>
    /// <param name="rounded">Whether its default half-unit offsets are grid-rounded.</param>
    /// <returns>Integer bounds enclosing the exact control-point coordinates.</returns>
    private static CompositeBounds DefaultLeafBounds(FontPoint[] points, bool half, bool rounded)
    {
        const double halfScale = 0.5;
        var scale = half ? halfScale : 1;
        var horizontal = 0D;
        var vertical = 0D;
        if (half)
        {
            horizontal = rounded ? 1 : halfScale;
            vertical = rounded ? 0x02 : 1 + halfScale;
        }

        var minimumHorizontal = double.PositiveInfinity;
        var minimumVertical = double.PositiveInfinity;
        var maximumHorizontal = double.NegativeInfinity;
        var maximumVertical = double.NegativeInfinity;
        foreach (var point in points)
        {
            minimumHorizontal = Math.Min(minimumHorizontal, (point.X * scale) + horizontal);
            minimumVertical = Math.Min(minimumVertical, (point.Y * scale) + vertical);
            maximumHorizontal = Math.Max(maximumHorizontal, (point.X * scale) + horizontal);
            maximumVertical = Math.Max(maximumVertical, (point.Y * scale) + vertical);
        }

        return new(
            checked((short)Math.Floor(minimumHorizontal)),
            checked((short)Math.Floor(minimumVertical)),
            checked((short)Math.Ceiling(maximumHorizontal)),
            checked((short)Math.Ceiling(maximumVertical)));
    }

    /// <summary>Encodes declared components using the SFNT signed/unsigned argument layouts.</summary>
    /// <param name="glyph">The independent composite glyph.</param>
    /// <returns>The glyph payload.</returns>
    private static byte[] EncodeComposite(CompositeGlyph glyph)
    {
        const int instructionsFlag = 0x0100;
        using var bytes = new MemoryStream();
        WriteWord(bytes, -1);
        WriteWord(bytes, glyph.Bounds.MinimumX);
        WriteWord(bytes, glyph.Bounds.MinimumY);
        WriteWord(bytes, glyph.Bounds.MaximumX);
        WriteWord(bytes, glyph.Bounds.MaximumY);
        for (var index = 0; index < glyph.Components.Length; index++)
        {
            var component = glyph.Components[index];
            var matrixFlag = component.Matrix.Length switch
            {
                0 => 0,
                1 => 0x08,
                0x02 => 0x40,
                0x04 => 0x80,
                _ => throw new ArgumentException("A controlled component matrix must contain zero, one, two or four values.", nameof(glyph)),
            };
            var finalComponent = index == glyph.Components.Length - 1;
            var flags = (component.Flags & ~0x00E8) | matrixFlag | (finalComponent ? 0 : 0x20);
            if (finalComponent && glyph.Instructions is not null)
            {
                flags |= instructionsFlag;
            }

            WriteWord(bytes, flags);
            WriteWord(bytes, component.Glyph);
            if ((flags & 1) != 0)
            {
                WriteWord(bytes, component.FirstArgument);
                WriteWord(bytes, component.SecondArgument);
            }
            else
            {
                bytes.WriteByte(unchecked((byte)component.FirstArgument));
                bytes.WriteByte(unchecked((byte)component.SecondArgument));
            }

            foreach (var coefficient in component.Matrix)
            {
                WriteWord(bytes, coefficient);
            }
        }

        if (glyph.Instructions is { } instructions)
        {
            WriteWord(bytes, instructions.Length);
            bytes.Write(instructions);
        }

        return bytes.ToArray();
    }

    /// <summary>Computes profile maxima over all declared fixture roots.</summary>
    /// <param name="maxp">The mutable version-one profile.</param>
    /// <param name="glyphs">Every composite definition.</param>
    /// <param name="fixture">The independent simple leaf and optional profile override.</param>
    private static void UpdateCompositeProfile(byte[] maxp, Dictionary<int, CompositeGlyph> glyphs, CompositeFixture fixture)
    {
        var leaf = new CompositeSize(fixture.LeafPoints?.Length ?? 0x03, fixture.LeafEnds?.Length ?? 1, 0);
        var maximum = new CompositeSize(0, 0, 0);
        var components = 0;
        foreach (var pair in glyphs)
        {
            var size = MeasureComposite(pair.Key, glyphs, leaf, fixture, []);
            maximum = new(Math.Max(maximum.Points, size.Points), Math.Max(maximum.Contours, size.Contours), Math.Max(maximum.Depth, size.Depth));
            components = Math.Max(components, pair.Value.Components.Length);
            if (pair.Value.Instructions is { } instructions)
            {
                const int maxInstructionsOffset = 0x1A;
                U16(maxp, maxInstructionsOffset, Math.Max(BinaryPrimitives.ReadUInt16BigEndian(maxp.AsSpan(maxInstructionsOffset)), instructions.Length));
            }
        }

        U16(maxp, 0x06, Math.Max(leaf.Points, 0x03));
        U16(maxp, 0x08, Math.Max(leaf.Contours, 1));
        U16(maxp, 0x0A, maximum.Points);
        U16(maxp, 0x0C, maximum.Contours);
        U16(maxp, 0x1C, components);
        U16(maxp, 0x1E, maximum.Depth);
        if (fixture.MaxpOverride is not { } profile)
        {
            return;
        }

        U16(maxp, profile.Offset, profile.Value);
    }

    /// <summary>Measures a tiny trusted fixture graph while rejecting accidental cycles.</summary>
    /// <param name="glyph">The fixture glyph identifier.</param>
    /// <param name="glyphs">The independent component graph.</param>
    /// <param name="leaf">The glyph-one size.</param>
    /// <param name="fixture">The controls for absent and present empty glyphs.</param>
    /// <param name="active">The current fixture path.</param>
    /// <returns>The exact expanded size.</returns>
    private static CompositeSize MeasureComposite(int glyph, Dictionary<int, CompositeGlyph> glyphs, CompositeSize leaf, CompositeFixture fixture, HashSet<int> active)
    {
        if (!glyphs.TryGetValue(glyph, out var composite))
        {
            return glyph switch
            {
                _ when glyph == fixture.MaterializedAbsentGlyph => new(1, 1, 0),
                0 when fixture.CountAbsentComponentsInProfile => new(1, 1, 0),
                0x05 when fixture.CountAbsentComponentsInProfile && !fixture.EmptyGlyphHasHeader && fixture.EmptyGlyphInstructions is null => new(1, 1, 0),
                0 or 0x05 => new(0, 0, 0),
                1 => leaf,
                _ => new(0x03, 1, 0),
            };
        }

        if (!active.Add(glyph))
        {
            throw new ArgumentException("The controlled composite fixture contains a cycle.", nameof(glyph));
        }

        var size = new CompositeSize(0, 0, 0);
        foreach (var component in composite.Components)
        {
            var child = MeasureComposite(component.Glyph, glyphs, leaf, fixture, active);
            size = new(checked(size.Points + child.Points), checked(size.Contours + child.Contours), Math.Max(size.Depth, child.Depth + 1));
        }

        _ = active.Remove(glyph);
        return size;
    }

    /// <summary>Expands global bounds to cover all independently declared component headers.</summary>
    /// <param name="head">The mutable font header.</param>
    /// <param name="glyphs">The independent composite headers.</param>
    /// <param name="leafPoints">The optional replacement leaf covered by the global font bounds.</param>
    private static void UpdateCompositeBounds(byte[] head, Dictionary<int, CompositeGlyph> glyphs, FontPoint[]? leafPoints)
    {
        foreach (var glyph in glyphs.Values)
        {
            U16(head, 0x24, Math.Min(BinaryPrimitives.ReadInt16BigEndian(head.AsSpan(0x24)), glyph.Bounds.MinimumX));
            U16(head, 0x26, Math.Min(BinaryPrimitives.ReadInt16BigEndian(head.AsSpan(0x26)), glyph.Bounds.MinimumY));
            U16(head, 0x28, Math.Max(BinaryPrimitives.ReadInt16BigEndian(head.AsSpan(0x28)), glyph.Bounds.MaximumX));
            U16(head, 0x2A, Math.Max(BinaryPrimitives.ReadInt16BigEndian(head.AsSpan(0x2A)), glyph.Bounds.MaximumY));
        }

        if (leafPoints is null)
        {
            return;
        }

        foreach (var point in leafPoints)
        {
            U16(head, 0x24, Math.Min(BinaryPrimitives.ReadInt16BigEndian(head.AsSpan(0x24)), point.X));
            U16(head, 0x26, Math.Min(BinaryPrimitives.ReadInt16BigEndian(head.AsSpan(0x26)), point.Y));
            U16(head, 0x28, Math.Max(BinaryPrimitives.ReadInt16BigEndian(head.AsSpan(0x28)), point.X));
            U16(head, 0x2A, Math.Max(BinaryPrimitives.ReadInt16BigEndian(head.AsSpan(0x2A)), point.Y));
        }
    }

    /// <summary>Adds explicit vertical metrics to separate phantom observations from synthesized fallback.</summary>
    /// <param name="tables">The independent mutable table payloads.</param>
    private static void AddVerticalTables(Dictionary<uint, byte[]> tables)
    {
        var vhea = new byte[HheaSize];
        U32(vhea, 0, 0x00010000);
        U16(vhea, 0x04, Ascent);
        U16(vhea, 0x06, Descent);
        U16(vhea, 0x0A, UnitsPerEm);
        U16(vhea, 0x10, 0x2BC);
        U16(vhea, 0x14, 1);
        U16(vhea, 0x22, GlyphCount);
        var vmtx = new byte[GlyphCount * DoubleWordSize];
        for (var glyph = 0; glyph < GlyphCount; glyph++)
        {
            U16(vmtx, glyph * DoubleWordSize, UnitsPerEm);
            U16(vmtx, (glyph * DoubleWordSize) + WordSize, 0x64);
        }

        tables[0x76686561] = vhea;
        tables[0x766D7478] = vmtx;
    }

    /// <summary>Stores signed-word declared glyph-header bounds.</summary>
    /// <param name="MinimumX">The lower horizontal bound.</param>
    /// <param name="MinimumY">The lower vertical bound.</param>
    /// <param name="MaximumX">The upper horizontal bound.</param>
    /// <param name="MaximumY">The upper vertical bound.</param>
    internal readonly record struct CompositeBounds(short MinimumX, short MinimumY, short MaximumX, short MaximumY);

    /// <summary>Stores independent recursive fixture maxima.</summary>
    /// <param name="Points">The expanded point count.</param>
    /// <param name="Contours">The expanded contour count.</param>
    /// <param name="Depth">The maximum component-edge depth.</param>
    private readonly record struct CompositeSize(int Points, int Contours, int Depth);

    /// <summary>Stores independently supplied composite font controls.</summary>
    /// <param name="Glyphs">The replacement composite definitions.</param>
    /// <param name="Units">The font design scale.</param>
    /// <param name="LeafBearing">The glyph-one left bearing.</param>
    /// <param name="Identity">The optional native font-cache identity.</param>
    /// <param name="LeafPoints">The optional independent simple glyph-one points.</param>
    /// <param name="Bearings">Optional independently chosen horizontal bearings.</param>
    /// <param name="VerticalMetrics">Whether to include explicit vertical metrics.</param>
    internal sealed record CompositeFixture(
        IReadOnlyDictionary<int, CompositeGlyph> Glyphs,
        int Units = UnitsPerEm,
        short LeafBearing = 0x78,
        string Identity = "",
        FontPoint[]? LeafPoints = null,
        IReadOnlyDictionary<int, short>? Bearings = null,
        bool VerticalMetrics = false)
    {
        /// <summary>Gets optional contour endpoints for the replacement points in glyph one.</summary>
        internal ushort[]? LeafEnds { get; init; }

        /// <summary>Gets the optional independent glyph-one header minimum x.</summary>
        internal short? LeafHeaderMinimumX { get; init; }

        /// <summary>Gets the optional independent glyph-two header minimum x.</summary>
        internal short? CurveHeaderMinimumX { get; init; }

        /// <summary>Gets optional independently chosen horizontal advances.</summary>
        internal IReadOnlyDictionary<int, ushort>? Advances { get; init; }

        /// <summary>Gets the number of full horizontal metrics before the bearing-only tail.</summary>
        internal int LongHorizontalMetricCount { get; init; } = GlyphCount;

        /// <summary>Gets an optional raw maxp word override for testing a declared profile.</summary>
        internal (int Offset, int Value)? MaxpOverride { get; init; }

        /// <summary>Gets whether the empty component uses a zero-contour header instead of an absent loca interval.</summary>
        internal bool EmptyGlyphHasHeader { get; init; }

        /// <summary>Gets whether the profile counts each absent component as a singleton point and contour.</summary>
        internal bool CountAbsentComponentsInProfile { get; init; }

        /// <summary>Gets the optional absent slot to encode as a real on-curve singleton at the origin.</summary>
        internal ushort? MaterializedAbsentGlyph { get; init; }

        /// <summary>Gets the independent horizontal minimum of the present zero-contour glyph.</summary>
        internal short? EmptyGlyphHeaderMinimumX { get; init; }

        /// <summary>Gets optional instructions for a present zero-contour glyph.</summary>
        internal byte[]? EmptyGlyphInstructions { get; init; }
    }

    /// <summary>Stores independently declared raw composite bounds and components.</summary>
    /// <param name="Bounds">The declared raw bounds.</param>
    /// <param name="Components">The ordered component records.</param>
    /// <param name="Instructions">The optional raw instruction bytes appended after the final component.</param>
    internal sealed record CompositeGlyph(CompositeBounds Bounds, CompositeComponent[] Components, byte[]? Instructions = null);

    /// <summary>Stores independent placement flags, arguments and raw F2DOT14 coefficients.</summary>
    /// <param name="Flags">The original placement and metric flags; layout flags derive from Matrix length.</param>
    /// <param name="Glyph">The referenced glyph identifier.</param>
    /// <param name="FirstArgument">The horizontal offset or parent point number.</param>
    /// <param name="SecondArgument">The vertical offset or child point number.</param>
    /// <param name="Matrix">Zero, one, two or four raw signed coefficients.</param>
    internal sealed record CompositeComponent(ushort Flags, ushort Glyph, int FirstArgument, int SecondArgument, short[] Matrix);
}
