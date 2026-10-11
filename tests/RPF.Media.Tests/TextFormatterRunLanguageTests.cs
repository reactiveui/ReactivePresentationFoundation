// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media.TextFormatting;

namespace RPF.Media.Tests;

/// <summary>Checks that the culture of a text run reaches the shapers of the text formatter as the language of the run.</summary>
[NotInParallel]
public sealed class TextFormatterRunLanguageTests
{
    /// <summary>The text of the runs.</summary>
    private const string Word = "abc";

    /// <summary>A culture whose language selects glyph forms of its own.</summary>
    private const string Serbian = "sr-Cyrl-RS";

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Remembers the registered measurer.</summary>
    [Before(Test)]
    public void BeforeTest() => _previous = TextServices.Measurer;

    /// <summary>Restores the registered measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>A glyph provider is asked to shape a run in the language of its culture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheGlyphProviderReceivesTheLanguageOfTheRun()
    {
        var recorder = new Recorder();
        TextServices.Measurer = recorder;

        _ = ProviderRunShaper.Instance.TryShape(Word, new Properties(CultureInfo.GetCultureInfo(Serbian)), false, new(TextFormattingMode.Ideal, 1), []);

        await Assert.That(recorder.Languages.Count).IsEqualTo(1);
        await Assert.That(recorder.Languages[0]).IsEqualTo(Serbian);
    }

    /// <summary>The invariant culture and the default culture of a text select no language.</summary>
    /// <param name="culture">The name of the culture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments("en-US")]
    public async Task TheDefaultCulturesSelectNoLanguage(string culture)
    {
        var recorder = new Recorder();
        TextServices.Measurer = recorder;

        _ = ProviderRunShaper.Instance.TryShape(Word, new Properties(CultureInfo.GetCultureInfo(culture)), false, new(TextFormattingMode.Ideal, 1), []);

        await Assert.That(recorder.Languages.Count).IsEqualTo(1);
        await Assert.That(recorder.Languages[0]).IsNull();
    }

    /// <summary>A measurer that shapes runs is asked to shape a run without glyphs in the language of its culture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheMeasurerReceivesTheLanguageOfTheRun()
    {
        var recorder = new Recorder();
        TextServices.Measurer = recorder;
        List<ShapedRunData> output = [];

        var shaped = MeasurerRunShaper.Instance.TryShape(Word, new Properties(CultureInfo.GetCultureInfo(Serbian)), false, new(TextFormattingMode.Ideal, 1), output);

        await Assert.That(shaped).IsTrue();
        await Assert.That(output.Count).IsEqualTo(1);
        await Assert.That(recorder.Languages.Count).IsEqualTo(1);
        await Assert.That(recorder.Languages[0]).IsEqualTo(Serbian);
    }

    /// <summary>A measurer that provides glyphs and shapes runs, and records the language of every request.</summary>
    private sealed class Recorder : ITextMeasurer, ITextGlyphProvider, ITextRunShaper
    {
        /// <summary>Gets the language of every shaping request.</summary>
        public List<string?> Languages { get; } = [];

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface, TextShapingOptions options) => Measure(text, fontSize);

        /// <inheritdoc/>
        public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface, TextShapingOptions options)
        {
            Languages.Add(options.Language);
            var clusters = new TextCluster[text.Length];
            for (var index = 0; index < clusters.Length; index++)
            {
                clusters[index] = new(index, 1, index * fontSize, fontSize, false);
            }

            return clusters;
        }

        /// <inheritdoc/>
        public ShapedText? ShapeGlyphs(string text, double fontSize, Typeface? typeface, TextShapingOptions options)
        {
            Languages.Add(options.Language);
            return null;
        }

        /// <inheritdoc/>
        public Geometry? BuildOutline(string text, double fontSize, Typeface? typeface, TextShapingOptions options) => null;
    }

    /// <summary>The run properties of the tests.</summary>
    /// <param name="culture">The culture of the run.</param>
    private sealed class Properties(CultureInfo culture) : TextRunProperties
    {
        /// <summary>The em size of the text.</summary>
        private const double Em = 20;

        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new("Segoe UI");

        /// <inheritdoc/>
        public override double FontRenderingEmSize => Em;

        /// <inheritdoc/>
        public override double FontHintingEmSize => Em;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => null!;

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => null!;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => culture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => null!;
    }
}
