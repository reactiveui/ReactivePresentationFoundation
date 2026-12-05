// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using RPF.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the rich text box shapes its text with the OpenType features of the typography, and draws script text smaller only when the font has no script glyphs.</summary>
[NotInParallel]
public sealed class RichTextBoxScriptFeatureTests
{
    /// <summary>A text of six letters.</summary>
    private const string Letters = "abcdef";

    /// <summary>The width of the rich text box that is drawn.</summary>
    private const double Width = 300;

    /// <summary>The height of the rich text box that is drawn.</summary>
    private const double Height = 100;

    /// <summary>The font size of the text that is drawn.</summary>
    private const double FontSize = 12;

    /// <summary>The share of the font size at which text is drawn when the font has no script glyphs.</summary>
    private const double ScriptShare = 2.0 / 3.0;

    /// <summary>The tolerance of the comparison of sizes.</summary>
    private const double Tolerance = 0.0001;

    /// <summary>The offset of the first selected letter.</summary>
    private const int SelectionStart = 1;

    /// <summary>The number of selected letters.</summary>
    private const int SelectionLength = 3;

    /// <summary>The number of text parts that the selected letters split a paragraph into.</summary>
    private const int ThreeParts = 3;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers a shaper whose fonts have script glyphs.</summary>
    [Before(Test)]
    public void BeforeTest() => _previousMeasurer = TextServices.Measurer;

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>Superscript text of a font that has script glyphs is shaped with the sups feature and keeps its size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuperscriptWithScriptGlyphsKeepsItsSize()
    {
        var shaper = new FeatureShaper(true);
        TextServices.Measurer = shaper;
        var box = Create(Letters);
        Select(box, SelectionStart, SelectionLength);
        EditingCommands.ToggleSuperscript.Execute(null, box);

        var texts = Texts(box);

        await Assert.That(texts.Count).IsEqualTo(ThreeParts);
        await Assert.That(texts[1].Text.FontSize).IsEqualTo(FontSize);
        await Assert.That(texts[1].Origin.Y).IsEqualTo(texts[0].Origin.Y);
        await Assert.That(shaper.Requested.Contains("sups")).IsTrue();
        await Assert.That(texts[1].Shaping.Features).Contains("sups");
    }

    /// <summary>Subscript text of a font that has script glyphs is not lowered, because the glyphs are.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubscriptWithScriptGlyphsIsNotLowered()
    {
        TextServices.Measurer = new FeatureShaper(true);
        var box = Create(Letters);
        Select(box, SelectionStart, SelectionLength);
        EditingCommands.ToggleSubscript.Execute(null, box);

        var texts = Texts(box);

        await Assert.That(texts[1].Text.FontSize).IsEqualTo(FontSize);
        await Assert.That(texts[1].Origin.Y).IsEqualTo(texts[0].Origin.Y);
        await Assert.That(texts[1].Shaping.Features).Contains("subs");
    }

    /// <summary>Script text of a font that has no script glyphs is drawn at two thirds of the size, and subscript text is lowered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScriptTextWithoutScriptGlyphsIsDrawnSmaller()
    {
        TextServices.Measurer = new FeatureShaper(false);
        var box = Create(Letters);
        Select(box, SelectionStart, SelectionLength);
        EditingCommands.ToggleSuperscript.Execute(null, box);
        var up = Texts(box);
        EditingCommands.ToggleSubscript.Execute(null, box);
        var down = Texts(box);

        await Assert.That(Math.Abs(up[1].Text.FontSize - (FontSize * ScriptShare))).IsLessThan(Tolerance);
        await Assert.That(up[1].Origin.Y).IsEqualTo(up[0].Origin.Y);
        await Assert.That(down[1].Origin.Y).IsGreaterThan(down[0].Origin.Y);
    }

    /// <summary>The typography properties of a run reach the shaper as OpenType features.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypographyPropertiesReachTheShaper()
    {
        var shaper = new FeatureShaper(false);
        TextServices.Measurer = shaper;
        var plain = Texts(Create(Letters));
        var capitals = new Run(Letters);
        Typography.SetCapitals(capitals, FontCapitals.SmallCaps);
        var box = new RichTextBox(new FlowDocument(new Paragraph(capitals))) { FontSize = FontSize };
        box.Measure(new(Width, Height));
        box.Arrange(new(0, 0, Width, Height));

        var texts = Texts(box);

        await Assert.That(texts[0].Shaping.Features).Contains("smcp");
        await Assert.That(plain[0].Shaping.Features).IsNull();
        await Assert.That(shaper.Requested.Contains("smcp")).IsTrue();
    }

    /// <summary>Creates a laid out rich text box with one paragraph.</summary>
    /// <param name="text">The text of the paragraph.</param>
    /// <returns>The rich text box.</returns>
    private static RichTextBox Create(string text)
    {
        var box = new RichTextBox(new FlowDocument(new Paragraph(new Run(text)))) { FontSize = FontSize };
        box.Measure(new(Width, Height));
        box.Arrange(new(0, 0, Width, Height));
        return box;
    }

    /// <summary>Selects letters by their offsets in the first paragraph.</summary>
    /// <param name="box">The rich text box.</param>
    /// <param name="start">The first offset.</param>
    /// <param name="length">The number of letters.</param>
    private static void Select(RichTextBox box, int start, int length)
    {
        var first = box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        for (var index = 0; index < start; index++)
        {
            first = first.GetNextInsertionPosition(LogicalDirection.Forward)!;
        }

        var last = first;
        for (var index = 0; index < length; index++)
        {
            last = last.GetNextInsertionPosition(LogicalDirection.Forward)!;
        }

        box.Selection.Select(first, last);
    }

    /// <summary>Records the text that the rich text box draws.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The text commands in drawing order.</returns>
    private static List<FormattedTextDrawCommand> Texts(RichTextBox box)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(box, drawing);
        var commands = new List<FormattedTextDrawCommand>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                commands.Add(text);
            }
        }

        return commands;
    }

    /// <summary>A shaper that makes a run narrower when it is shaped with a script feature, as a font with script glyphs does.</summary>
    /// <param name="hasScriptGlyphs">Whether the shaper substitutes narrower glyphs for the script features.</param>
    private sealed class FeatureShaper(bool hasScriptGlyphs) : ITextMeasurer, ITextRunShaper
    {
        /// <summary>The share of the width that script glyphs take.</summary>
        private const double ScriptWidth = 0.5;

        /// <summary>Gets the features of all requests, separated by semicolons.</summary>
        internal string Requested { get; private set; } = string.Empty;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface, TextShapingOptions options)
        {
            Requested += $";{options.Features}";
            return new(text.Length * fontSize * Share(options), fontSize);
        }

        /// <inheritdoc/>
        public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface, TextShapingOptions options)
        {
            Requested += $";{options.Features}";
            var width = fontSize * Share(options);
            var clusters = new List<TextCluster>(text.Length);
            for (var index = 0; index < text.Length; index++)
            {
                clusters.Add(new(index, 1, index * width, width, false));
            }

            return clusters;
        }

        /// <summary>Gets the share of the width that a run takes.</summary>
        /// <param name="options">The shaping options.</param>
        /// <returns>The share.</returns>
        private double Share(in TextShapingOptions options) =>
            hasScriptGlyphs && options.Features is { } features && (features.Contains("sups", StringComparison.Ordinal) || features.Contains("subs", StringComparison.Ordinal)) ? ScriptWidth : 1;
    }
}
