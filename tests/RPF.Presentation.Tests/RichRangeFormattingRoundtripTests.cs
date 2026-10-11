// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies rich formats preserve visual ancestor formatting on imported text runs.</summary>
public sealed class RichRangeFormattingRoundtripTests
{
    /// <summary>The number of simultaneous ancestor and child decoration ranges.</summary>
    private const int CombinedDecorationCount = 2;

    /// <summary>Verifies HTML combines decoration ranges and retains nearest character backgrounds.</summary>
    /// <param name="roundtrip">Whether to save and reload the imported HTML before inspecting it.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HtmlPreservesNestedBackgroundAndCombinedDecorationRanges(bool roundtrip)
    {
        var html = "<p style='background-color:#ff0;text-decoration:underline'><s>A</s><span style='background-color:#00f;text-decoration:none'>B</span></p>"u8.ToArray();
        var document = new FlowDocument();
        await using var input = new MemoryStream(html);
        new TextRange(document.ContentStart, document.ContentEnd).Load(input, DataFormats.Html);
        if (roundtrip)
        {
            document = Roundtrip(document, DataFormats.Html);
        }

        var first = new TextRange(document.ContentStart, DocumentTextPositions.AtTextOffset(document, 1));
        var second = new TextRange(DocumentTextPositions.AtTextOffset(document, 1), DocumentTextPositions.AtTextOffset(document, "AB".Length));
        var firstBackground = (SolidColorBrush?)first.GetPropertyValue(TextElement.BackgroundProperty);
        ArgumentNullException.ThrowIfNull(firstBackground);
        await Assert.That(firstBackground.Color).IsEqualTo(Color.FromRgb(byte.MaxValue, byte.MaxValue, 0));
        var secondBackground = (SolidColorBrush?)second.GetPropertyValue(TextElement.BackgroundProperty);
        ArgumentNullException.ThrowIfNull(secondBackground);
        await Assert.That(secondBackground.Color).IsEqualTo(Color.FromRgb(0, 0, byte.MaxValue));
        var firstDecorations = (TextDecorationCollection?)first.GetPropertyValue(Inline.TextDecorationsProperty);
        ArgumentNullException.ThrowIfNull(firstDecorations);
        await Assert.That(firstDecorations.Count).IsEqualTo(CombinedDecorationCount);
        await Assert.That(HasDecoration(firstDecorations, TextDecorationLocation.Underline)).IsTrue();
        await Assert.That(HasDecoration(firstDecorations, TextDecorationLocation.Strikethrough)).IsTrue();
        var secondDecorations = (TextDecorationCollection?)second.GetPropertyValue(Inline.TextDecorationsProperty);
        ArgumentNullException.ThrowIfNull(secondDecorations);
        await Assert.That(secondDecorations.Count).IsEqualTo(1);
        await Assert.That(secondDecorations[0].Location).IsEqualTo(TextDecorationLocation.Underline);
    }

    /// <summary>Verifies RTF flattens ancestor underline, child strikethrough, and parent background.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RtfPreservesAncestorAndChildVisualFormatting()
    {
        var run = new Run("A") { TextDecorations = TextDecorations.Strikethrough };
        var underline = new Underline(run) { Background = Brushes.Red };
        var document = Roundtrip(new(new Paragraph(underline)), DataFormats.Rtf);
        var range = new TextRange(document.ContentStart, DocumentTextPositions.AtTextOffset(document, 1));
        var background = (SolidColorBrush?)range.GetPropertyValue(TextElement.BackgroundProperty);
        ArgumentNullException.ThrowIfNull(background);
        await Assert.That(background.Color).IsEqualTo(Colors.Red);
        var decorations = (TextDecorationCollection?)range.GetPropertyValue(Inline.TextDecorationsProperty);
        ArgumentNullException.ThrowIfNull(decorations);
        await Assert.That(decorations.Count).IsEqualTo(CombinedDecorationCount);
        await Assert.That(HasDecoration(decorations, TextDecorationLocation.Underline)).IsTrue();
        await Assert.That(HasDecoration(decorations, TextDecorationLocation.Strikethrough)).IsTrue();
    }

    /// <summary>Checks a decoration location without depending on serialization order.</summary>
    /// <param name="decorations">The flattened decoration ranges.</param>
    /// <param name="location">The required range location.</param>
    /// <returns>Whether the decoration collection includes the location.</returns>
    private static bool HasDecoration(TextDecorationCollection decorations, TextDecorationLocation location)
    {
        foreach (var decoration in decorations)
        {
            if (decoration.Location == location)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Saves and reloads the complete rich document through its public range API.</summary>
    /// <param name="document">The document to save.</param>
    /// <param name="format">The rich format identifier.</param>
    /// <returns>The independently imported document.</returns>
    private static FlowDocument Roundtrip(FlowDocument document, string format)
    {
        using var stream = new MemoryStream();
        new TextRange(document.ContentStart, document.ContentEnd).Save(stream, format);
        stream.Position = 0;
        var restored = new FlowDocument();
        new TextRange(restored.ContentStart, restored.ContentEnd).Load(stream, format);
        return restored;
    }
}
