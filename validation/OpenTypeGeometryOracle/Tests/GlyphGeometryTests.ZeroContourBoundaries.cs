// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks validation boundaries when a composite contains a present zero-contour glyph.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>Checks that clearing does not hide an absent or singleton sibling.</summary>
    /// <param name="singleton">Whether the unsupported sibling is a singleton instead of an absent glyph.</param>
    /// <param name="emptyFirst">Whether the present zero-contour glyph precedes the unsupported sibling.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ZeroContourComponentDoesNotHideUnsupportedLeaves(bool singleton, bool emptyFirst)
    {
        CompositeComponent empty = new(0x03, 0x05, 0, 0, []);
        CompositeComponent unsupported = new(0x03, singleton ? (ushort)1 : (ushort)0, 0, 0, []);
        FontPoint[]? points = singleton ? [new(0x32, 0, true)] : null;
        var bytes = ZeroContourFont(emptyFirst ? [empty, unsupported] : [unsupported, empty], points);

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks point attachments remain unsupported even when their indices are otherwise ordinary.</summary>
    /// <param name="emptyFirst">Whether the zero-contour component precedes the attached component.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ZeroContourComponentDoesNotAllowPointAttachments(bool emptyFirst)
    {
        CompositeComponent anchor = new(0x03, 1, 0, 0, []);
        CompositeComponent empty = new(0x03, 0x05, 0, 0, []);
        CompositeComponent attached = new(1, 0x02, 0, 0, []);
        var bytes = ZeroContourFont(emptyFirst ? [anchor, empty, attached] : [anchor, attached, empty]);

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks unsupported policies and malformed component references are still checked after an empty leaf.</summary>
    /// <param name="invalidReference">Whether to use an out-of-range glyph instead of an unsupported metric policy.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ZeroContourComponentDoesNotHideInvalidSiblings(bool invalidReference)
    {
        CompositeComponent empty = new(0x03, 0x05, 0, 0, []);
        CompositeComponent sibling = invalidReference ? new(0x03, GlyphCount, 0, 0, []) : new(0x0203, 1, 0, 0, []);
        var bytes = ZeroContourFont([empty, sibling]);

        if (invalidReference)
        {
            await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<InvalidDataException>();
        }
        else
        {
            await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
        }
    }

    /// <summary>Checks empty output still consumes raw decoding and composite expansion budgets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroContourComponentDoesNotBypassResourceLimits()
    {
        var bytes = ZeroContourFont([new(0x03, 0x05, 0, 0, []), new(0x03, 1, 0, 0, [])]);
        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits with { MaximumComponents = 1 }, Expansion)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion with { MaximumComponentOperations = 1 })).Throws<InvalidDataException>();
    }

    /// <summary>Builds an independent composite with a present zero-contour glyph in slot five.</summary>
    /// <param name="components">The ordered composite records.</param>
    /// <param name="points">Optional replacement points for glyph one.</param>
    /// <returns>The encoded font.</returns>
    private static byte[] ZeroContourFont(CompositeComponent[] components, FontPoint[]? points = null)
    {
        CompositeGlyph root = new(new(0x32, 0, 0x1C3, 0x258), components);
        return CreateComposite(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points) { EmptyGlyphHasHeader = true });
    }
}
