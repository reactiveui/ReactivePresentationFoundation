// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Formats a whole paragraph of mixed runs line after line.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The paragraph width of the end-to-end test.</summary>
    private const double NarrowParagraph = 50;

    /// <summary>The size of the larger text of the end-to-end test.</summary>
    private const double LargerEm = 14;

    /// <summary>The width of the embedded object of the end-to-end test.</summary>
    private const double ObjectWidth = 8;

    /// <summary>The height of the embedded object of the end-to-end test.</summary>
    private const double ObjectHeight = 9;

    /// <summary>The baseline of the embedded object of the end-to-end test.</summary>
    private const double ObjectBaseline = 7;

    /// <summary>The lines of a paragraph of three runs, an embedded object and a paragraph end cover the text exactly once, fit the paragraph and draw their glyphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphFormatsLineAfterLineUntilItsEnd()
    {
        var box = new BoxObject(ObjectWidth, ObjectHeight, ObjectBaseline);
        var source = new ScriptSource()
            .Add("AAA BBB ", new LineRun())
            .Add("AB BA ", new LineRun { Size = LargerEm, Foreground = Brushes.Blue })
            .Add(box)
            .Add("BB AA", new LineRun { Foreground = Brushes.Green })
            .End();
        var paragraph = new LineParagraph();
        var index = 0;
        var covered = 0;
        var top = 0.0;
        var lines = 0;
        var glyphCommands = 0;
        while (true)
        {
            using var line = FormatTextLine(source, index, NarrowParagraph, paragraph);
            await Assert.That(line.Length).IsGreaterThan(0);
            await Assert.That(line.Width).IsLessThanOrEqualTo(NarrowParagraph + LineTolerance);
            using var recorder = new DrawingRecorder();
            line.Draw(recorder, new(0, top), InvertAxes.None);
            foreach (var command in recorder.Commands)
            {
                if (command is GeometryDrawCommand { Geometry: not null, Brush: not SolidColorBrush { Color.R: byte.MaxValue, Color.G: 0 } } geometry)
                {
                    glyphCommands++;
                    await Assert.That(geometry.Geometry.Bounds.Bottom).IsLessThanOrEqualTo(top + line.Baseline + GeometryTolerance);
                    await Assert.That(geometry.Geometry.Bounds.Left).IsGreaterThanOrEqualTo(line.Start);
                }
            }

            covered += line.Length;
            index += line.Length;
            top += line.Height;
            lines++;
            if (line.NewlineLength > 0)
            {
                break;
            }
        }

        await Assert.That(covered).IsEqualTo(source.Length);
        await Assert.That(lines).IsGreaterThan(1);
        await Assert.That(glyphCommands).IsGreaterThanOrEqualTo(lines);
        await Assert.That(box.DrawCalls).IsEqualTo(1);
    }
}
