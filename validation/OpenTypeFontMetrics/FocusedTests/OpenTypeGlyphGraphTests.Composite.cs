// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using static System.Windows.Media.OpenTypeGlyphGraph;

namespace RPF.Presentation.Tests;

/// <summary>Checks raw component argument, matrix, instruction and graph semantics.</summary>
public sealed partial class OpenTypeGlyphGraphTests
{
    /// <summary>Checks byte and word XY argument signedness.</summary>
    /// <param name="component">The independently encoded component record.</param>
    /// <param name="x">The expected signed x offset.</param>
    /// <param name="y">The expected signed y offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("00020000807F", -128, 127)]
    [Arguments("00030000FFFF8000", -1, -32_768)]
    public async Task ReadsSignedCompositeXyArguments(string component, int x, int y)
    {
        var node = Read(1, false, Triangle, $"{CompositeHeader}{component}").Glyphs[1];
        await Assert.That(node.ContourCount).IsEqualTo((short?)-1);
        await Assert.That(node.Components[0].Argument1).IsEqualTo(x);
        await Assert.That(node.Components[0].Argument2).IsEqualTo(y);
        await Assert.That(node.Components[0].Transform).IsEqualTo(new(0x4000, 0, 0, 0x4000));
    }

    /// <summary>Preserves unsigned point-number arguments without resolving attachments.</summary>
    /// <param name="component">The point-attachment record following an initial XY component.</param>
    /// <param name="first">The expected raw parent point number.</param>
    /// <param name="second">The expected raw child point number.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("00000000FEFF", 254, 255)]
    [Arguments("000100008000FFFF", 32_768, 65_535)]
    public async Task RetainsUnsignedPointAttachmentArguments(string component, int first, int second)
    {
        var node = Read(1, false, Triangle, $"{CompositeHeader}002200000000{component}").Glyphs[1];
        await Assert.That(node.Components[1].Argument1).IsEqualTo(first);
        await Assert.That(node.Components[1].Argument2).IsEqualTo(second);
        await Assert.That(node.Points.Count).IsEqualTo(0);
    }

    /// <summary>Checks all matrix payload layouts as signed F2DOT14 values.</summary>
    /// <param name="component">The raw component record.</param>
    /// <param name="x">The expected xscale.</param>
    /// <param name="s01">The expected scale01.</param>
    /// <param name="s10">The expected scale10.</param>
    /// <param name="y">The expected yscale.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("000B0000000000002000", 0x2000, 0, 0, 0x2000)]
    [Arguments("00430000000000003000C000", 0x3000, 0, 0, -0x4000)]
    [Arguments("008300000000000040002000E0004000", 0x4000, 0x2000, -0x2000, 0x4000)]
    public async Task ReadsRawCompositeTransformLayouts(string component, short x, short s01, short s10, short y)
    {
        var node = Read(1, false, Triangle, $"{CompositeHeader}{component}").Glyphs[1];
        await Assert.That(node.Components[0].Transform).IsEqualTo(new(x, s01, s10, y));
    }

    /// <summary>Checks negative contour markers, preserved offset policies and instruction flags on earlier components.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesCompositeFlagsAndEarlierInstructionRequest()
    {
        var flagged = Read(1, false, Triangle, "FFFE00000000006400641E0200000000").Glyphs[1];
        await Assert.That(flagged.ContourCount).IsEqualTo((short?)-0x02);
        await Assert.That(flagged.Components[0].Flags).IsEqualTo((ushort)0x1E02);
        var instructed = Read(1, false, Triangle, $"{CompositeHeader}0122000000000002000000000002AABB").Glyphs[1];
        await Assert.That(instructed.Components.Count).IsEqualTo(0x02);
        await Assert.That(instructed.Instructions[0]).IsEqualTo((byte)0xAA);
        await Assert.That(instructed.Instructions[1]).IsEqualTo((byte)0xBB);
    }

    /// <summary>Decodes each reachable DAG node once while preserving repeated child references.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MemoizesSharedAcyclicGlyphGraphs()
    {
        var graph = Read(0x03, false, Triangle, ComponentZero, ComponentZero, $"{CompositeHeader}002200010000000200020000");
        await Assert.That(graph.Glyphs.Count).IsEqualTo(0x04);
        await Assert.That(graph.Glyphs[0x03].Components.Count).IsEqualTo(0x02);
        await Assert.That(graph.Glyphs[0].Points.Count).IsEqualTo(0x03);
        var unreachableCycle = Read(0, false, Triangle, ComponentOne);
        await Assert.That(unreachableCycle.Glyphs.Count).IsEqualTo(1);
    }

    /// <summary>Rejects self and multi-node cycles rather than recursing indefinitely.</summary>
    /// <param name="indirect">Whether the cycle contains two glyph nodes.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsReachableGlyphCycles(bool indirect)
    {
        var bytes = OpenTypeFontMetricsTests.CreateFont(indirect ? CreateTables(false, ComponentOne, ComponentZero) : CreateTables(false, ComponentZero));
        await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, 0, Limits)).Throws<InvalidDataException>();
    }

    /// <summary>Counts the height of cached subtrees when checking a later deeper parent path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AppliesDepthLimitToCachedSubtrees()
    {
        var tables = CreateTables(false, Triangle, ComponentZero, ComponentOne, $"{CompositeHeader}000200020000", $"{CompositeHeader}002200020000000200030000");
        var bytes = OpenTypeFontMetricsTests.CreateFont(tables);
        var exact = Limits with { MaximumDepth = 0x04 };
        await Assert.That(OpenTypeGlyphGraph.Read(bytes, 0x04, exact).Glyphs.Count).IsEqualTo(0x05);
        var exceeded = Limits with { MaximumDepth = 0x03 };
        await Assert.That(() => OpenTypeGlyphGraph.Read(bytes, 0x04, exceeded)).Throws<InvalidDataException>();
    }
}
