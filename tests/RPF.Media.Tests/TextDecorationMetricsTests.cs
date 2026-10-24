// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Tests;

/// <summary>Checks typed backend decoration metrics and validation at the portable boundary.</summary>
[NotInParallel]
public sealed class TextDecorationMetricsTests
{
    /// <summary>The requested font size.</summary>
    private const double FontSize = 20;

    /// <summary>The signed strikethrough offset returned by the backend.</summary>
    private const double StrikePosition = -7;

    /// <summary>The explicit strikethrough stroke thickness.</summary>
    private const double StrokeThickness = 2;

    /// <summary>The measured test string's scalar count.</summary>
    private const int ScalarCount = 2;

    /// <summary>The repeated portable font request.</summary>
    private const string FontFamilyName = "Portable Sans";

    /// <summary>The installed backend before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Saves the registered backend.</summary>
    [Before(Test)]
    public void BeforeTest() => _previous = TextServices.Measurer;

    /// <summary>Restores the registered backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>Passes the exact request and preserves the backend's signed centerline positions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreservesResolvedMetricsAndRequestedTypeface()
    {
        var expected = new TextDecorationMetrics(-1, 0, StrikePosition, StrokeThickness);
        var backend = new DecorationMeasurer(expected);
        var typeface = new Typeface(new("Portable Serif"), FontStyles.Italic, FontWeights.Bold, FontStretches.Condensed);
        TextServices.Measurer = backend;

        await Assert.That(TextServices.MeasureDecorationMetrics(FontSize, typeface)).IsEqualTo(expected);
        await Assert.That(backend.LastFontSize).IsEqualTo(FontSize);
        await Assert.That(backend.LastTypeface).IsSameReferenceAs(typeface);
    }

    /// <summary>Fails clearly when the current backend cannot provide actual font decoration metrics.</summary>
    /// <param name="registered">Whether a legacy backend is registered.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RequiresDecorationMetricsCapability(bool registered)
    {
        TextServices.Measurer = registered ? new LegacyMeasurer() : null;
        var exception = await Assert.That(static () => TextServices.MeasureDecorationMetrics(FontSize, new(FontFamilyName))).ThrowsExactly<InvalidOperationException>();
        await Assert.That(exception?.Message).Contains(nameof(ITextDecorationMetricsProvider));
    }

    /// <summary>Rejects invalid backend coordinates and stroke sizes without altering valid zero strokes.</summary>
    /// <param name="underlinePosition">The underline position.</param>
    /// <param name="underlineThickness">The underline thickness.</param>
    /// <param name="strikePosition">The strike position.</param>
    /// <param name="strikeThickness">The strike thickness.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(double.NaN, 1, -1, 1)]
    [Arguments(double.PositiveInfinity, 1, -1, 1)]
    [Arguments(double.NegativeInfinity, 1, -1, 1)]
    [Arguments(1, double.NaN, -1, 1)]
    [Arguments(1, double.PositiveInfinity, -1, 1)]
    [Arguments(1, -1, -1, 1)]
    [Arguments(1, 1, double.NaN, 1)]
    [Arguments(1, 1, double.PositiveInfinity, 1)]
    [Arguments(1, 1, double.NegativeInfinity, 1)]
    [Arguments(1, 1, -1, double.NaN)]
    [Arguments(1, 1, -1, double.PositiveInfinity)]
    [Arguments(1, 1, -1, -1)]
    public async Task RejectsInvalidBackendMetrics(double underlinePosition, double underlineThickness, double strikePosition, double strikeThickness)
    {
        TextServices.Measurer = new DecorationMeasurer(new(underlinePosition, underlineThickness, strikePosition, strikeThickness));
        await Assert.That(static () => TextServices.MeasureDecorationMetrics(FontSize, new(FontFamilyName))).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Checks the request before calling the backend.</summary>
    /// <param name="fontSize">The invalid font size.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    public async Task RejectsInvalidFontSizes(double fontSize)
    {
        TextServices.Measurer = new DecorationMeasurer(default);
        await Assert.That(() => TextServices.MeasureDecorationMetrics(fontSize, new(FontFamilyName))).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Rejects a null requested typeface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsNullTypeface()
    {
        TextServices.Measurer = new DecorationMeasurer(default);
        await Assert.That(static () => TextServices.MeasureDecorationMetrics(FontSize, null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Ordinary measurement and baseline fallback do not require decoration capability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LegacyMeasurementRemainsIndependentOfDecorationMetrics()
    {
        TextServices.Measurer = new LegacyMeasurer();
        var typeface = new Typeface(FontFamilyName);
        await Assert.That(TextServices.Measure("ab", FontSize)).IsEqualTo(new(FontSize + FontSize, FontSize));
        await Assert.That(TextServices.MeasureFormatted("ab", FontSize, typeface)).IsEqualTo(new(FontSize + FontSize, FontSize));
        await Assert.That(TextServices.MeasureBaseline("ab", FontSize, typeface)).IsEqualTo(FontSize);
        await Assert.That(TextServices.ShapeFormatted("ab", FontSize, typeface).Count).IsEqualTo(ScalarCount);
    }

    /// <summary>Represents an existing backend without decoration support.</summary>
    private sealed class LegacyMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Returns deterministic metrics and records the font request.</summary>
    /// <param name="metrics">The metrics to return.</param>
    private sealed class DecorationMeasurer(TextDecorationMetrics metrics) : ITextMeasurer, ITextDecorationMetricsProvider
    {
        /// <summary>Gets the last requested size.</summary>
        internal double LastFontSize { get; private set; }

        /// <summary>Gets the last requested typeface.</summary>
        internal Typeface? LastTypeface { get; private set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface)
        {
            LastFontSize = fontSize;
            LastTypeface = typeface;
            return metrics;
        }
    }
}
