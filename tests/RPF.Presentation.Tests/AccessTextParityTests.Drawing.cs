// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <summary>Checks observable text drawing for overflow policies.</summary>
public sealed partial class AccessTextParityTests
{
    /// <summary>Checks the actual text sent to the drawing context after truncation.</summary>
    /// <param name="trimming">The overflow policy.</param>
    /// <param name="width">The available width.</param>
    /// <param name="expected">The text retained by drawing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextTrimming.None, 1, "Alpha beta gamma delta")]
    [Arguments(TextTrimming.CharacterEllipsis, 1, "…")]
    [Arguments(TextTrimming.WordEllipsis, 1, "…")]
    [Arguments(TextTrimming.CharacterEllipsis, double.PositiveInfinity, "Alpha beta gamma delta")]
    [Arguments(TextTrimming.WordEllipsis, double.PositiveInfinity, "Alpha beta gamma delta")]
    public async Task TrimmingChangesDrawnTextWithoutChangingSource(TextTrimming trimming, double width, string expected)
    {
        const double fontSize = 20;
        const double height = 25;
        const string text = "Alpha beta gamma delta";
        var control = new AccessText { Text = text, FontSize = fontSize, TextTrimming = trimming };
        control.Measure(new(width, height));
        control.Arrange(new(0, 0, double.IsPositiveInfinity(width) ? control.DesiredSize.Width : width, height));
        var block = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        using var drawing = new DrawingRecorder();
        block.RenderDrawing(drawing);
        List<string> textParts = [];
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand formatted)
            {
                textParts.Add(formatted.Text.Text);
            }
        }

        await Assert.That(string.Concat(textParts)).IsEqualTo(expected);
        await Assert.That(control.Text).IsEqualTo(text);
    }
}
