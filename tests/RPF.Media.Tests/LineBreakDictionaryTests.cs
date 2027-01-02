// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media.TextFormatting;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the dictionary breaking of Thai, Lao, Khmer and Myanmar text in the line breaker through the breaker behind <c>IComplexScriptBreaker</c>.</summary>
[NotInParallel]
public sealed class LineBreakDictionaryTests
{
    /// <summary>The tolerance of one ideal unit.</summary>
    private const double Tolerance = 1.0 / 300;

    /// <summary>Four Thai consonants.</summary>
    private const string FourConsonants = "\x0E01\x0E02\x0E03\x0E04";

    /// <summary>The word "hello" in Thai, followed by the word for "polite particle".</summary>
    private const string ThaiGreeting = "\x0E2A\x0E27\x0E31\x0E2A\x0E14\x0E35\x0E04\x0E23\x0E31\x0E1A";

    /// <summary>The offset after the first word of the greeting.</summary>
    private const int GreetingBoundary = 6;

    /// <summary>The offset in the middle of the four consonants.</summary>
    private const int MiddleBoundary = 2;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Removes the registered measurer, so that the managed font file shaper is used.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = null;
    }

    /// <summary>Restores the measurer and the platform breaker.</summary>
    [After(Test)]
    public void AfterTest()
    {
        TextServices.Measurer = _previous;
        ComplexScriptBreaking.Override = null;
    }

    /// <summary>The offsets of a breaker are found for the runs of complex script text only, relative to the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundariesComeFromTheBreakerForComplexScriptRunsOnly()
    {
        ComplexScriptBreaking.Override = new FixedBreaker(MiddleBoundary);
        var boundaries = ComplexScriptBreaking.FindBoundaries($"ab{FourConsonants}cd");

        await Assert.That(boundaries).IsNotNull();
        await Assert.That(boundaries!.Length).IsEqualTo(1);
        await Assert.That(boundaries[0]).IsEqualTo(MiddleBoundary + MiddleBoundary);
        await Assert.That(ComplexScriptBreaking.FindBoundaries("abcd")).IsNull();
    }

    /// <summary>A breaker that cannot analyze the text makes the run fall back to the boundaries between clusters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ABreakerThatFailsFallsBackToClusterBoundaries()
    {
        ComplexScriptBreaking.Override = new FailingBreaker();
        var boundaries = ComplexScriptBreaking.FindBoundaries(FourConsonants);

        await Assert.That(boundaries).IsNotNull();
        await Assert.That(boundaries!.Length).IsGreaterThan(1);
    }

    /// <summary>A boundary of the breaker lets the line break inside a run of letters that is otherwise unbreakable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADictionaryBoundaryShortensTheSmallestWidth()
    {
        using var scope = CreateScope();
        ComplexScriptBreaking.Override = new FixedBreaker();
        var whole = MinWidth(FourConsonants);
        ComplexScriptBreaking.Override = new FixedBreaker(MiddleBoundary);
        var split = MinWidth(FourConsonants);

        await Assert.That(split).IsLessThan(whole - Tolerance);
        await Assert.That(split).IsGreaterThan(0);
    }

    /// <summary>Clusters are the fallback unit where the system has no dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClusterBoundariesBreakBetweenEveryCluster()
    {
        using var scope = CreateScope();
        ComplexScriptBreaking.Override = ClusterComplexScriptBreaker.Instance;
        var clusters = MinWidth(FourConsonants);
        ComplexScriptBreaking.Override = new FixedBreaker();
        var whole = MinWidth(FourConsonants);

        await Assert.That(clusters).IsLessThan(whole - Tolerance);
    }

    /// <summary>The word break iterator of the ICU library of the system finds the word boundary of a Thai greeting where the library is installed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheIcuBreakerFindsTheBoundaryOfAThaiGreeting()
    {
        var breaker = OperatingSystem.IsWindows() ? null : IcuComplexScriptBreaker.TryCreate();
        if (breaker is null)
        {
            Skip.Test("The ICU library is not installed.");
            return;
        }

        List<int> boundaries = [];
        var analyzed = breaker.TryFindBoundaries(ThaiGreeting, boundaries);

        await Assert.That(analyzed).IsTrue();
        await Assert.That(boundaries.Contains(GreetingBoundary)).IsTrue();
    }

    /// <summary>Creates the font scope of the tests.</summary>
    /// <returns>The scope.</returns>
    private static SystemFontScope CreateScope()
    {
        var scope = SystemFontScope.CreateEmpty();
        scope.Write("alpha.ttf", ControlledTrueTypeFont.CreateSystemFace(SystemFontScope.Alpha, SystemFontScope.RegularFace, SystemFontScope.Regular, italic: false));
        SystemFontCatalog.UseDirectories([scope.Folder]);
        return scope;
    }

    /// <summary>Measures the smallest width of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The smallest width.</returns>
    private static double MinWidth(string text)
    {
        using var formatter = TextFormatter.Create();
        return formatter.FormatMinMaxParagraphWidth(new Source(text), 0, new Paragraph()).MinWidth;
    }

    /// <summary>A breaker that reports fixed offsets of each run.</summary>
    /// <param name="offsets">The offsets.</param>
    private sealed class FixedBreaker(params int[] offsets) : IComplexScriptBreaker
    {
        /// <inheritdoc/>
        public bool TryFindBoundaries(ReadOnlySpan<char> text, List<int> boundaries)
        {
            for (var index = 0; index < offsets.Length; index++)
            {
                boundaries.Add(offsets[index]);
            }

            return true;
        }
    }

    /// <summary>A breaker that never analyzes anything.</summary>
    private sealed class FailingBreaker : IComplexScriptBreaker
    {
        /// <inheritdoc/>
        public bool TryFindBoundaries(ReadOnlySpan<char> text, List<int> boundaries) => false;
    }

    /// <summary>The run properties of the tests.</summary>
    private sealed class Properties : TextRunProperties
    {
        /// <summary>The em size of the text.</summary>
        private const double Em = 20;

        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new(SystemFontScope.Alpha);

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
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => null!;
    }

    /// <summary>The paragraph properties of the tests.</summary>
    private sealed class Paragraph : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => TextAlignment.Left;

        /// <inheritdoc/>
        public override double LineHeight => 0;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => false;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties { get; } = new Properties();

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;
    }

    /// <summary>A text source of one run of characters followed by the end of the paragraph.</summary>
    /// <param name="text">The text.</param>
    private sealed class Source(string text) : TextSource
    {
        /// <summary>The properties of the characters.</summary>
        private readonly Properties _properties = new();

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex) => textSourceCharacterIndex < text.Length
            ? new TextCharacters(text, textSourceCharacterIndex, text.Length - textSourceCharacterIndex, _properties)
            : new TextEndOfParagraph(1);

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }
}
