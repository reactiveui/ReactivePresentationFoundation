// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using static System.Windows.Media.OpenTypeGlyphGraph;
using static System.Windows.Media.OpenTypeGlyphOutline;

namespace RPF.Presentation.Tests;

/// <summary>Checks affine component placement and exact ordinary-point attachment.</summary>
public sealed partial class OpenTypeGlyphOutlineTests
{
    /// <summary>Checks default/unscaled/scaled/conflicting offset policies in unhinted design space.</summary>
    /// <param name="flags">The raw component policy flags.</param>
    /// <param name="x">The expected contour start x.</param>
    /// <param name="y">The expected contour start y.</param>
    /// <param name="lastX">The expected last line endpoint x.</param>
    /// <param name="lastY">The expected last line endpoint y.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x000B, 10, 20, 10, 70)]
    [Arguments(0x080B, 5, 10, 5, 60)]
    [Arguments(0x100B, 10, 20, 10, 70)]
    [Arguments(0x180B, 10, 20, 10, 70)]
    [Arguments(0x080F, 5, 10, 5, 60)]
    public async Task AppliesExplicitOffsetPoliciesWithoutPixelGridRounding(ushort flags, double x, double y, double lastX, double lastY)
    {
        var half = new ComponentTransform(0x2000, 0, 0, 0x2000);
        var contour = Outline(1, Triangle(), Composite(Xy(0, 0x0A, 0x14, flags, half))).Contours[0];
        await Assert.That(contour.Start).IsEqualTo(new(x, y));
        await Assert.That(contour.Segments[1].End).IsEqualTo(new(lastX, lastY));
    }

    /// <summary>Checks coefficient orientation, reflection, rotation, shear and unequal scales.</summary>
    /// <param name="matrix">The raw big-endian F2DOT14 coefficients.</param>
    /// <param name="x1">The first line endpoint x.</param>
    /// <param name="y1">The first line endpoint y.</param>
    /// <param name="x2">The second line endpoint x.</param>
    /// <param name="y2">The second line endpoint y.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("00004000C0000000", 0, 100, -100, 0)]
    [Arguments("40002000E0004000", 100, 50, -50, 100)]
    [Arguments("C000000000004000", -100, 0, 0, 100)]
    [Arguments("6000000000002000", 150, 0, 0, 50)]
    public async Task AppliesOpenTypeMatrixCoefficientOrder(string matrix, double x1, double y1, double x2, double y2)
    {
        var contour = Outline(1, Triangle(), Composite(Xy(0, 0, 0, 0x0083, Matrix(matrix)))).Contours[0];
        await Assert.That(contour.Segments[0].End).IsEqualTo(new(x1, y1));
        await Assert.That(contour.Segments[1].End).IsEqualTo(new(x2, y2));
    }

    /// <summary>Aligns a transformed child point to an already transformed prior parent point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlignsOrdinaryPointsAfterChildTransformAndParentPlacement()
    {
        var first = Xy(0, 0x0A, 0x14, 0x000B, new(0x2000, 0, 0, 0x2000));
        var attached = new Component(0x0081, 0, 1, 1, new(0, 0x4000, -0x4000, 0));
        var outline = Outline(1, Triangle(), Composite(first, attached));
        await Assert.That(outline.Contours.Count).IsEqualTo(0x02);
        await Assert.That(outline.Contours[1].Start).IsEqualTo(new(0x3C, -0x50));
        await Assert.That(outline.Contours[1].Segments[0].End).IsEqualTo(outline.Contours[0].Segments[0].End);
        await Assert.That(outline.Contours[1].Segments[1].End).IsEqualTo(new(-0x28, -0x50));
    }

    /// <summary>Checks transform composition across nested raw glyphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComposesNestedScaleAndTranslationInChildOrder()
    {
        var first = Composite(Xy(0, 0x0A, 0x14, 0x000B, new(0x2000, 0, 0, 0x2000)));
        var second = Composite(Xy(1, -0x05, 0x03, 0x0043, new(0x6000, 0, 0, 0x2000)));
        var contour = Outline(0x02, Triangle(), first, second).Contours[0];
        await Assert.That(contour.Start).IsEqualTo(new(0x0A, 0x0D));
        await Assert.That(contour.Segments[0].End).IsEqualTo(new(0x55, 0x0D));
        await Assert.That(contour.Segments[1].End).IsEqualTo(new(0x0A, 0x26));
    }

    /// <summary>Rejects valid phantom-point ranges explicitly instead of inventing metric positions.</summary>
    /// <param name="parent">The parent point index.</param>
    /// <param name="child">The child point index.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(3, 0)]
    [Arguments(6, 0)]
    [Arguments(0, 3)]
    [Arguments(0, 6)]
    public async Task RejectsUnsupportedPhantomPointAttachments(int parent, int child)
    {
        var graph = Graph(1, Triangle(), Composite(Xy(0, 0, 0), new(0x0001, 0, parent, child, Identity)));
        await Assert.That(() => System.Windows.Media.OpenTypeGlyphOutline.Create(graph, Limits)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects attachment targets beyond both ordinary and phantom points as malformed.</summary>
    /// <param name="parent">The parent point index.</param>
    /// <param name="child">The child point index.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(7, 0)]
    [Arguments(0, 7)]
    [Arguments(65_535, 0)]
    public async Task RejectsInvalidPointAttachmentTargets(int parent, int child)
    {
        var graph = Graph(1, Triangle(), Composite(Xy(0, 0, 0), new(0x0001, 0, parent, child, Identity)));
        await Assert.That(() => System.Windows.Media.OpenTypeGlyphOutline.Create(graph, Limits)).Throws<InvalidDataException>();
    }

    /// <summary>Decodes fixture matrix values without duplicating outline transform formulas.</summary>
    /// <param name="hex">The four signed coefficients.</param>
    /// <returns>The raw transform.</returns>
    private static ComponentTransform Matrix(string hex)
    {
        var bytes = Convert.FromHexString(hex);
        var position = 0;
        return new(ReadMatrixWord(bytes, ref position), ReadMatrixWord(bytes, ref position), ReadMatrixWord(bytes, ref position), ReadMatrixWord(bytes, ref position));
    }

    /// <summary>Reads the next raw matrix word.</summary>
    /// <param name="bytes">The encoded coefficients.</param>
    /// <param name="position">The current byte position.</param>
    /// <returns>The signed coefficient.</returns>
    private static short ReadMatrixWord(ReadOnlySpan<byte> bytes, ref int position)
    {
        var value = BinaryPrimitives.ReadInt16BigEndian(bytes[position..]);
        position += WordSize;
        return value;
    }
}
