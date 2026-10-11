// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the anchored flow blocks: the floater and the figure, their defaults, their block content and their settable placement.</summary>
[NotInParallel]
public sealed class AnchoredBlockTests
{
    /// <summary>The width, in device-independent units, used by the figure checks.</summary>
    private const double FigureWidth = 120;

    /// <summary>A new floater aligns left, has no width and holds no blocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloaterStartsLeftAlignedWithNoBlocks()
    {
        var floater = new Floater();
        await Assert.That(floater.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(double.IsNaN(floater.Width)).IsTrue();
        await Assert.That(floater.Blocks.Count).IsEqualTo(0);
    }

    /// <summary>A floater created with a paragraph holds it as its block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloaterCreatedWithAParagraphHoldsIt()
    {
        var floater = new Floater(new Paragraph());
        await Assert.That(floater.Blocks.Count).IsEqualTo(1);
    }

    /// <summary>A new figure may delay its placement, wraps on both sides, and is anchored to the content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FigureStartsWithContentAnchorsAndBothSidesWrapped()
    {
        var figure = new Figure();
        await Assert.That(figure.CanDelayPlacement).IsTrue();
        await Assert.That(figure.HorizontalAnchor).IsEqualTo(FigureHorizontalAnchor.ContentLeft);
        await Assert.That(figure.VerticalAnchor).IsEqualTo(FigureVerticalAnchor.ContentTop);
        await Assert.That(figure.WrapDirection).IsEqualTo(WrapDirection.Both);
        await Assert.That(figure.HorizontalOffset).IsEqualTo(0D);
    }

    /// <summary>A figure keeps the width that is set on it, and its block is the one it was created with.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FigureKeepsItsWidthAndBlock()
    {
        var figure = new Figure(new Paragraph());
        var width = new FigureLength(FigureWidth);
        figure.Width = width;
        await Assert.That(figure.Width).IsEqualTo(width);
        await Assert.That(figure.Blocks.Count).IsEqualTo(1);
    }

    /// <summary>Figure and floater serialization decisions follow the manager's writer mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockSerializationDependsOnManager()
    {
        AnchoredBlock[] blocks = [new Figure(), new Figure(new Paragraph()), new Floater(), new Floater(new Paragraph())];
        var manager = new System.Windows.Markup.XamlDesignerSerializationManager(null!);
        foreach (var block in blocks)
        {
            await Assert.That(block.ShouldSerializeBlocks(null!)).IsFalse();
            await Assert.That(block.ShouldSerializeBlocks(manager)).IsTrue();
            await Assert.That(WriterSerializationDecision(block)).IsFalse();
        }

        var attribute = typeof(AnchoredBlock).GetMethod(nameof(AnchoredBlock.ShouldSerializeBlocks))!.GetCustomAttribute<EditorBrowsableAttribute>();
        await Assert.That(attribute!.State).IsEqualTo(EditorBrowsableState.Never);
    }

    /// <summary>Checks serialization with an XML-backed manager.</summary>
    /// <param name="block">The anchored block.</param>
    /// <returns>The serialization decision.</returns>
    private static bool WriterSerializationDecision(AnchoredBlock block)
    {
        using var text = new StringWriter();
        using var writer = System.Xml.XmlWriter.Create(text);
        return block.ShouldSerializeBlocks(new(writer));
    }
}
