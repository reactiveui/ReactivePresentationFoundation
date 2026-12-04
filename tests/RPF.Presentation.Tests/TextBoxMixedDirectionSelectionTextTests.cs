// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a text box draws the selected text of a line that mixes text directions with the selection text brush.</summary>
[NotInParallel]
public sealed class TextBoxMixedDirectionSelectionTextTests
{
    /// <summary>The width of each character of the fixed advance measurer, which is also the font size.</summary>
    private const double Advance = 10;

    /// <summary>The width of the text box.</summary>
    private const double Width = 100;

    /// <summary>The height of the text box.</summary>
    private const double Height = 60;

    /// <summary>A left-to-right word, a blank and a Hebrew word of two letters.</summary>
    private const string Mixed = "ab אב";

    /// <summary>The first selected character, which is the second letter of the Latin word.</summary>
    private const int SelectionStart = 1;

    /// <summary>The number of selected characters: the second Latin letter, the blank and the first Hebrew letter.</summary>
    private const int SelectionLength = 3;

    /// <summary>The number of characters before the Hebrew run.</summary>
    private const int LatinCharacters = 3;

    /// <summary>The offset of the Hebrew run.</summary>
    private const double HebrewLeft = LatinCharacters * Advance;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs fixed advances.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FixedAdvanceTextMeasurer();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>The selected characters of both runs are drawn in the selection text brush, each where it sits in its run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectedTextOfBothDirectionsUsesTheSelectionTextBrush()
    {
        var box = Create();
        box.Select(SelectionStart, SelectionLength);
        _ = box.Focus();
        var parts = Parts(box);

        await Assert.That(string.Join(',', parts.ConvertAll(static part => $"{part.Text}:{part.Kind}"))).IsEqualTo("a:plain,b :selected,א:selected,ב:plain");
        await Assert.That(parts[0].X).IsEqualTo(0.0);
        await Assert.That(parts[1].X).IsEqualTo(Advance);
        await Assert.That(parts[2].X).IsEqualTo(HebrewLeft + Advance);
        await Assert.That(parts[3].X).IsEqualTo(HebrewLeft);
    }

    /// <summary>Without a selection the runs are drawn whole in the foreground.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnselectedRunsAreDrawnWhole()
    {
        var box = Create();
        _ = box.Focus();
        var parts = Parts(box);

        await Assert.That(string.Join(',', parts.ConvertAll(static part => $"{part.Text}:{part.Kind}"))).IsEqualTo("ab :plain,אב:plain");
    }

    /// <summary>Creates a laid out text box with mixed text and a red selection text brush.</summary>
    /// <returns>The text box.</returns>
    private static TextBox Create()
    {
        var box = new TextBox { Text = Mixed, FontSize = Advance, BorderThickness = default, Padding = default, SelectionTextBrush = Brushes.Red };
        box.Measure(new(Width, Height));
        box.Arrange(new(0, 0, Width, Height));
        return box;
    }

    /// <summary>Records the drawn text of a text box.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The text, its position and whether it is drawn selected.</returns>
    private static List<(string Text, string Kind, double X)> Parts(TextBox box)
    {
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var parts = new List<(string, string, double)>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                parts.Add((text.Text.Text, ReferenceEquals(text.Text.Foreground, Brushes.Red) ? "selected" : "plain", text.Origin.X));
            }
        }

        return parts;
    }
}
