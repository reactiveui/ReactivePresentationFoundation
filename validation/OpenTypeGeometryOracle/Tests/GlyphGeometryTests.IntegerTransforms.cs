// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks native-observed integral transforms and pretranslation domain restrictions.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>Pins rotation coordinates from the native composite golden with unscaled integer offsets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RotatesComponentWithUnscaledOffsets()
    {
        CompositeGlyph root = new(new(-0xFCE, 0, 1, 0x258), [new(0x03, 1, -0x1000, 0, []), new(0x1007, 1, 1, 0x03, [0, 0x4000, -0x4000, 0])]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }));
        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(geometry.IsFrozen).IsTrue();
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(path.Figures[1].StartPoint).IsEqualTo(new(0xFE8, -0x35));
        var points = LinePoints(path.Figures[1]);
        await Assert.That(points[0]).IsEqualTo(new(0xFE8, -0x1C5));
        await Assert.That(points[1]).IsEqualTo(new(0xD90, -0x35));
    }

    /// <summary>Rejects an oversized product even when cancellation restores the transformed and final coordinates.</summary>
    /// <param name="slot">The independent affine product that leaves the domain before cancellation.</param>
    /// <param name="attachment">Whether the problematic transform occurs while resolving an ordinary attachment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(2, false)]
    [Arguments(3, false)]
    [Arguments(0, true)]
    [Arguments(1, true)]
    [Arguments(2, true)]
    [Arguments(3, true)]
    public async Task RejectsProductOverflowBeforeCancellation(int slot, bool attachment)
    {
        FontPoint[] leaf = slot == 0
            ? [new(0x4E20, -0x4E20, true), new(0x4E21, -0x4E20, true), new(0x4E20, -0x4E1F, true)]
            : [new(0x4E20, 0x4E20, true), new(0x4E21, 0x4E20, true), new(0x4E20, 0x4E21, true)];
        short[] matrix = slot switch
        {
            0 => [short.MinValue, 0, -0x4000, 0x4000],
            1 => [0x4000, short.MinValue, 0, 0x4000],
            0x02 => [0x4000, 0, short.MinValue, 0x4000],
            _ => [0x4000, 0x4000, 0, short.MinValue],
        };
        CompositeComponent[] components = attachment
            ? [new(0x03, 0x02, 0, 0, []), new(1, 1, 0, 0, matrix)]
            : [new(0x03, 1, 0, 0, matrix)];
        var bounds = slot switch
        {
            0 => new CompositeBounds(-0x4E22, -0x4E20, -0x4E20, -0x4E1F),
            1 => new(0x4E20, -0x4E22, 0x4E21, -0x4E1F),
            0x02 => new(-0x4E22, 0x4E20, -0x4E1F, 0x4E21),
            _ => new(0x4E20, -0x4E22, 0x4E21, -0x4E1F),
        };
        if (attachment)
        {
            bounds = new(slot is 1 or 0x03 ? (short)0x32 : (short)0x30, slot is 1 or 0x03 ? (short)-0x02 : (short)0, 0x1C3, 0x1F5);
        }

        CompositeGlyph root = new(bounds, components);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: leaf));
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        await Assert.That(OpenTypeGlyphOutline.Create(graph, Expansion).Contours.Count).IsGreaterThan(0);
        await Assert.That(() => OpenTypeGlyphOutline.CreateWithSignedWordRange(graph, Expansion)).Throws<NotSupportedException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects transformed sums outside the domain before translation can bring them back.</summary>
    /// <param name="vertical">Whether the pretranslation sum overflow is vertical.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsTransformedOverflowBeforeTranslation(bool vertical)
    {
        FontPoint[] leaf = [new(0x4E20, 0x4E20, true), new(0x4E21, 0x4E20, true), new(0x4E20, 0x4E21, true)];
        short[] matrix = vertical ? [0x4000, 0x4000, 0, 0x4000] : [0x4000, 0, 0x4000, 0x4000];
        CompositeGlyph root = new(new(0x4E20, 0x4E20, 0x4E21, 0x4E21), [new(0x03, 1, vertical ? 0 : -0x4E20, vertical ? -0x4E20 : 0, matrix)]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: leaf));
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        await Assert.That(OpenTypeGlyphOutline.Create(graph, Expansion).Contours[0].Start).IsEqualTo(new(0x4E20, 0x4E20));
        await Assert.That(() => OpenTypeGlyphOutline.CreateWithSignedWordRange(graph, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks inclusive negative product and transformed-point boundaries remain supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptsInclusiveIntegerProductBoundary()
    {
        FontPoint[] leaf = [new(0x4000, 0, true), new(0x3FFF, 0, true), new(0x4000, 1, true)];
        CompositeGlyph root = new(new(short.MinValue, 0, -0x7FFE, 1), [new(0x03, 1, 0, 0, [short.MinValue, 0, 0, 0x4000])]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: leaf, Bearings: new Dictionary<int, short> { [0x03] = short.MinValue }));
        var path = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion));
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(short.MinValue, 0));
        await Assert.That(LinePoints(path.Figures[0])[0]).IsEqualTo(new(-0x7FFE, 0));
    }

    /// <summary>Rejects a product exactly one unit above the maximum before an offset restores valid final points.</summary>
    /// <param name="vertical">Whether the reflected product overflows vertically.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsJustOutsideProductBeforeTranslation(bool vertical)
    {
        FontPoint[] leaf = vertical
            ? [new(0, short.MinValue, true), new(1, -0x7FFF, true), new(1, short.MinValue, true)]
            : [new(short.MinValue, 0, true), new(-0x7FFF, 0, true), new(short.MinValue, 1, true)];
        short[] matrix = vertical ? [0x4000, 0, 0, -0x4000] : [-0x4000, 0, 0, 0x4000];
        var bounds = vertical ? new CompositeBounds(0, 0x7FFE, 1, 0x7FFF) : new(0x7FFE, 0, 0x7FFF, 1);
        CompositeGlyph root = new(bounds, [new(0x03, 1, vertical ? 0 : -1, vertical ? -1 : 0, matrix)]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: leaf, Bearings: new Dictionary<int, short> { [0x03] = bounds.MinimumX }));
        var graph = OpenTypeGlyphGraph.Read(bytes, 0x03, Limits);
        var mathematical = OpenTypeGlyphOutline.Create(graph, Expansion).Contours[0].Start;
        await Assert.That(vertical ? mathematical.Y : mathematical.X).IsEqualTo(short.MaxValue);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks every fractional coefficient and all nonidentity scaled-flag combinations remain explicit exclusions.</summary>
    /// <param name="coefficient">The fractional matrix slot, or negative for scaled-flag exclusions.</param>
    /// <param name="pointAttachment">Whether the scaled flag is paired with ordinary point arguments.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(2, false)]
    [Arguments(3, false)]
    [Arguments(-1, false)]
    [Arguments(-1, true)]
    public async Task RejectsFractionalAndNonidentityScaledFlags(int coefficient, bool pointAttachment)
    {
        short[] matrix = [0x4000, 0, 0, 0x4000];
        if (coefficient >= 0)
        {
            matrix[coefficient] = 0x2000;
        }
        else
        {
            matrix[0] = -0x4000;
        }

        var flags = (ushort)0x03;
        if (coefficient < 0)
        {
            flags = pointAttachment ? (ushort)0x0801 : (ushort)0x0803;
        }

        CompositeGlyph root = new(new(0, 0, 0x1C2, 0x258), [new(0x03, 1, 0, 0, []), new(flags, 1, 0, 0, matrix)]);
        var bytes = CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }));
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }
}
