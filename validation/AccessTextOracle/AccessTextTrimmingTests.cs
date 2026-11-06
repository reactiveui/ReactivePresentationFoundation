// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace AccessTextOracle;

/// <summary>Checks observable glyph truncation rather than dependency-property forwarding alone.</summary>
[STAThreadExecutor]
public sealed class AccessTextTrimmingTests
{
    /// <summary>Defines text containing several word boundaries.</summary>
    private const string SampleText = "Alpha beta gamma delta";

    /// <summary>Defines the font size used by the deterministic Windows baseline.</summary>
    private const double ProbeFontSize = 20;

    /// <summary>Constrains layout to less than one full line of the selected font.</summary>
    private const double ProbeHeight = 25;

    /// <summary>Checks the actual glyph characters retained in the visual's public drawing.</summary>
    /// <param name="trimming">The selected truncation policy.</param>
    /// <param name="width">The measure and arrangement width.</param>
    /// <param name="wrapping">The selected line wrapping policy.</param>
    /// <param name="expected">The concatenated glyph-run characters.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextTrimming.None, 30, TextWrapping.NoWrap, SampleText)]
    [Arguments(TextTrimming.CharacterEllipsis, 1, TextWrapping.NoWrap, "…")]
    [Arguments(TextTrimming.WordEllipsis, 1, TextWrapping.NoWrap, "…")]
    [Arguments(TextTrimming.CharacterEllipsis, 30, TextWrapping.NoWrap, "A…")]
    [Arguments(TextTrimming.WordEllipsis, 30, TextWrapping.NoWrap, "A…")]
    [Arguments(TextTrimming.CharacterEllipsis, 70, TextWrapping.NoWrap, "Alpha …")]
    [Arguments(TextTrimming.WordEllipsis, 70, TextWrapping.NoWrap, "Alpha …")]
    [Arguments(TextTrimming.CharacterEllipsis, double.PositiveInfinity, TextWrapping.NoWrap, SampleText)]
    [Arguments(TextTrimming.WordEllipsis, double.PositiveInfinity, TextWrapping.NoWrap, SampleText)]
    [Arguments(TextTrimming.None, 30, TextWrapping.Wrap, SampleText)]
    [Arguments(TextTrimming.CharacterEllipsis, 30, TextWrapping.Wrap, "A…")]
    [Arguments(TextTrimming.WordEllipsis, 30, TextWrapping.Wrap, "A…")]
    public async Task TrimmingChangesRenderedGlyphsWithoutChangingLogicalText(TextTrimming trimming, double width, TextWrapping wrapping, string expected)
    {
        var control = new AccessText
        {
            Text = SampleText,
            FontSize = ProbeFontSize,
            TextTrimming = trimming,
            TextWrapping = wrapping,
        };
        control.Measure(new(width, ProbeHeight));
        control.Arrange(new(0, 0, double.IsPositiveInfinity(width) ? control.DesiredSize.Width : width, ProbeHeight));
        control.UpdateLayout();
        var child = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var characters = new StringBuilder();
        AppendGlyphCharacters(VisualTreeHelper.GetDrawing(child), characters);
        await Assert.That(characters.ToString()).IsEqualTo(expected);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo(SampleText);
        await Assert.That(control.Text).IsEqualTo(SampleText);
        await Assert.That(child.TextTrimming).IsEqualTo(trimming);
        await Assert.That(control.RenderSize.Height).IsEqualTo(ProbeHeight);
        await Assert.That(control.DesiredSize.Height).IsEqualTo(ProbeHeight);
    }

    /// <summary>Collects the characters from each glyph run in drawing order.</summary>
    /// <param name="drawing">The visual's drawing.</param>
    /// <param name="characters">The destination buffer.</param>
    private static void AppendGlyphCharacters(Drawing? drawing, StringBuilder characters)
    {
        if (drawing is GlyphRunDrawing glyph)
        {
            foreach (var character in glyph.GlyphRun.Characters)
            {
                _ = characters.Append(character);
            }
        }
        else if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children)
            {
                AppendGlyphCharacters(child, characters);
            }
        }
    }
}
