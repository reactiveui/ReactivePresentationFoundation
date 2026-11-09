// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks formatter extensibility and the portable implementation's explicit limits.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The declared public instance method count.</summary>
    private const int InstanceMethodCount = 5;

    /// <summary>The abstract formatting method count.</summary>
    private const int AbstractMethodCount = 4;

    /// <summary>The finite paragraph width used in valid calls.</summary>
    private const double ParagraphWidth = 100;

    /// <summary>The ordinary rendering and hinting size.</summary>
    private const double FontSize = 12;

    /// <summary>The number of repeated cacheless measurements.</summary>
    private const int MeasurementCalls = 2;

    /// <summary>The validation stage for paragraph properties.</summary>
    private const int ParagraphPropertiesStage = 2;

    /// <summary>The validation stage for default run properties.</summary>
    private const int RunPropertiesStage = 3;

    /// <summary>Checks the public abstract WPF extension points and protected constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContractHasFourAbstractFormattingMethodsAndVirtualDisposal()
    {
        var type = typeof(TextFormatter);
        const BindingFlags Members = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var methods = type.GetMethods(Members);
        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        var constructors = type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance);
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsFamily).IsTrue();
        await Assert.That(constructors[0].GetParameters().Length).IsEqualTo(0);
        await Assert.That(methods.Length).IsEqualTo(InstanceMethodCount);
        await Assert.That(Array.FindAll(methods, static method => method.IsAbstract).Length).IsEqualTo(AbstractMethodCount);
        var dispose = type.GetMethod(nameof(TextFormatter.Dispose), Members)!;
        await Assert.That(dispose.IsVirtual && !dispose.IsAbstract && !dispose.IsFinal).IsTrue();
        using TextFormatter formatter = new ConsumerFormatter();
        formatter.Dispose();
        formatter.Dispose();
    }

    /// <summary>Checks factory validation without loading a native layout backend.</summary>
    /// <param name="value">The invalid metric mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(2)]
    public async Task FactoryRejectsInvalidModes(int value)
    {
        var exception = await Assert.That(() => TextFormatter.Create((TextFormattingMode)value)).Throws<InvalidEnumArgumentException>();
        await Assert.That(exception!.ParamName).IsEqualTo("textFormattingMode");
    }

    /// <summary>Checks that line formatting reports incomplete layout.</summary>
    /// <param name="mode">The metric mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextFormattingMode.Display)]
    public async Task UnimplementedLayoutThrowsInsteadOfReturningFabricatedMetrics(TextFormattingMode mode)
    {
        using var formatter = TextFormatter.Create(mode);
        var source = new TerminalSource();
        var paragraph = new ParagraphProperties();
        var cache = new TextRunCache();
        await Assert.That(() => formatter.FormatLine(source, 0, ParagraphWidth, paragraph, null)).Throws<NotSupportedException>();
        await Assert.That(() => formatter.FormatLine(source, 0, ParagraphWidth, paragraph, null, cache)).Throws<NotSupportedException>();
        await Assert.That(source.RequestCount).IsEqualTo(0);
    }

    /// <summary>Checks zero-width measurement of an empty paragraph at the requested source index.</summary>
    /// <param name="mode">The metric mode.</param>
    /// <param name="index">The source index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextFormattingMode.Ideal, 0)]
    [Arguments(TextFormattingMode.Ideal, 7)]
    [Arguments(TextFormattingMode.Display, 0)]
    [Arguments(TextFormattingMode.Display, 7)]
    public async Task EmptyParagraphHasZeroMinMaxWidth(TextFormattingMode mode, int index)
    {
        using var formatter = TextFormatter.Create(mode);
        var source = new TerminalSource();
        var paragraph = new ParagraphProperties();
        var widths = formatter.FormatMinMaxParagraphWidth(source, index, paragraph);
        await Assert.That(widths.MinWidth).IsEqualTo(0.0);
        await Assert.That(widths.MaxWidth).IsEqualTo(0.0);
        await Assert.That(source.LastIndex).IsEqualTo(index);
        formatter.Dispose();
        await Assert.That(formatter.FormatMinMaxParagraphWidth(source, index, paragraph)).IsEqualTo(widths);
        await Assert.That(source.RequestCount).IsEqualTo(MeasurementCalls);
    }

    /// <summary>Checks that unsupported runs cannot produce empty paragraph metrics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonTerminalContentCannotProduceSuccessfulMeasurement()
    {
        using var formatter = TextFormatter.Create();
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(new CallbackSource(static () => new TextHidden(1)), 0, new ParagraphProperties())).Throws<NotSupportedException>();
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(new TerminalSource(), -1, new ParagraphProperties())).Throws<NotSupportedException>();
    }

    /// <summary>Checks that an invalid width is rejected before layout support is needed.</summary>
    /// <param name="width">The invalid width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1.0)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    [Arguments(double.MaxValue)]
    public async Task LineRejectsInvalidWidth(double width)
    {
        using var formatter = TextFormatter.Create();
        var exception = await Assert.That(() => formatter.FormatLine(new TerminalSource(), 0, width, new ParagraphProperties(), null)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(exception!.ParamName).IsEqualTo("paragraphWidth");
    }

    /// <summary>Checks the explicit cache overload's WPF null precondition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitCacheMustNotBeNull()
    {
        using var formatter = TextFormatter.Create();
        var exception = await Assert.That(() => formatter.FormatMinMaxParagraphWidth(new TerminalSource(), 0, new ParagraphProperties(), null!)).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("textRunCache");
    }

    /// <summary>Checks the source, cache, paragraph, run properties and typeface validation order.</summary>
    /// <param name="stage">The absent argument's stage.</param>
    /// <param name="parameter">The expected argument name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, "textSource")]
    [Arguments(1, "textRunCache")]
    [Arguments(2, "paragraphProperties")]
    [Arguments(3, "paragraphProperties.DefaultTextRunProperties")]
    [Arguments(4, "paragraphProperties.DefaultTextRunProperties.Typeface")]
    public async Task InvalidArgumentPrecedenceMatchesWpf(int stage, string parameter)
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource();
        var paragraph = new ParagraphProperties { Run = stage == RunPropertiesStage ? null! : new RunProperties { Face = null! } };
        var exception = await Assert.That(() => formatter.FormatLine(
            stage == 0 ? null! : source,
            0,
            -1,
            stage <= ParagraphPropertiesStage ? null! : paragraph,
            null,
            stage <= 1 ? null! : new TextRunCache())).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo(parameter);
        await Assert.That(source.RequestCount).IsEqualTo(0);
    }

    /// <summary>Checks font, indent, height and tab validation before any source callback.</summary>
    /// <param name="setting">The property to invalidate.</param>
    /// <param name="parameter">The expected argument name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("font", "paragraphProperties.DefaultTextRunProperties.FontRenderingEmSize")]
    [Arguments("indent", "paragraphProperties.Indent")]
    [Arguments("height", "paragraphProperties.LineHeight")]
    [Arguments("tab", "paragraphProperties.DefaultIncrementalTab")]
    public async Task InvalidParagraphMetricsAreRejectedBeforeSourceCallbacks(string setting, string parameter)
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource();
        var paragraph = new ParagraphProperties
        {
            Run = new RunProperties { Size = setting == "font" ? -1 : FontSize },
            Indentation = setting == "indent" ? double.PositiveInfinity : 0,
            Height = setting == "height" ? double.PositiveInfinity : 0,
            Tab = setting == "tab" ? -1 : FontSize,
        };
        var exception = await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 0, paragraph)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(exception!.ParamName).IsEqualTo(parameter);
        await Assert.That(source.RequestCount).IsEqualTo(0);
    }

    /// <summary>Checks the terminal end-index bound and unsupported paragraph layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedParagraphContentDoesNotProduceMetrics()
    {
        using var formatter = TextFormatter.Create();
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(new TerminalSource(length: UnsupportedTerminalLength), 1, new ParagraphProperties())).Throws<NotSupportedException>();
        var source = new TerminalSource();
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 0, new ParagraphProperties { Indentation = 1 })).Throws<NotSupportedException>();
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 0, new ParagraphProperties { Marker = new MarkerProperties() })).Throws<NotSupportedException>();
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 0, new ParagraphProperties { Height = 1 })).Throws<NotSupportedException>();
        await Assert.That(source.RequestCount).IsEqualTo(0);
    }

    /// <summary>Checks that an unusable display scale cannot return successful paragraph metrics.</summary>
    /// <param name="scale">The display scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task UnsupportedDisplayScaleIsRejectedBeforeSourceCallbacks(double scale)
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource { PixelsPerDip = scale };
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 0, new ParagraphProperties())).Throws<NotSupportedException>();
        await Assert.That(source.RequestCount).IsEqualTo(0);
    }

    /// <summary>A consumer implementing precisely the four public abstract methods.</summary>
    private sealed class ConsumerFormatter : TextFormatter
    {
        /// <inheritdoc/>
        public override TextLine FormatLine(
            TextSource textSource,
            int firstCharIndex,
            double paragraphWidth,
            TextParagraphProperties paragraphProperties,
            TextLineBreak? previousLineBreak) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override TextLine FormatLine(
            TextSource textSource,
            int firstCharIndex,
            double paragraphWidth,
            TextParagraphProperties paragraphProperties,
            TextLineBreak? previousLineBreak,
            TextRunCache textRunCache) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override MinMaxParagraphWidth FormatMinMaxParagraphWidth(TextSource textSource, int firstCharIndex, TextParagraphProperties paragraphProperties) => default;

        /// <inheritdoc/>
        public override MinMaxParagraphWidth FormatMinMaxParagraphWidth(TextSource textSource, int firstCharIndex, TextParagraphProperties paragraphProperties, TextRunCache textRunCache) => default;
    }

    /// <summary>A text source containing only a paragraph terminator.</summary>
    /// <param name="paragraph">Whether to supply a paragraph terminator.</param>
    /// <param name="length">The source run length.</param>
    private sealed class TerminalSource(bool paragraph = true, int length = 1) : TextSource
    {
        /// <summary>Gets the most recently requested source index.</summary>
        public int LastIndex { get; private set; }

        /// <summary>Gets the number of source callbacks.</summary>
        public int RequestCount { get; private set; }

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            LastIndex = textSourceCharacterIndex;
            RequestCount++;
            return paragraph ? new TextEndOfParagraph(length) : new TextEndOfLine(length);
        }

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Supplies ordinary paragraph defaults.</summary>
    private sealed class ParagraphProperties : TextParagraphProperties
    {
        /// <summary>Gets the selected marker.</summary>
        public TextMarkerProperties? Marker { get; init; }

        /// <summary>Gets the selected default run.</summary>
        public TextRunProperties Run { get; init; } = new RunProperties();

        /// <summary>Gets the selected indentation.</summary>
        public double Indentation { get; init; }

        /// <summary>Gets the selected line height.</summary>
        public double Height { get; init; }

        /// <summary>Gets the selected incremental tab width.</summary>
        public double Tab { get; init; } = FontSize;

        /// <summary>Gets the selected alignment.</summary>
        public TextAlignment Alignment { get; init; }

        /// <summary>Gets the selected wrapping.</summary>
        public TextWrapping Wrapping { get; init; } = TextWrapping.Wrap;

        /// <summary>Gets the selected paragraph flow.</summary>
        public FlowDirection Direction { get; init; } = FlowDirection.LeftToRight;

        /// <summary>Gets whether collapse is always requested.</summary>
        public bool Collapsible { get; init; }

        /// <summary>Gets the paragraph decorations.</summary>
        public TextDecorationCollection? Decorations { get; init; }

        /// <summary>Gets the paragraph indentation.</summary>
        public double ParagraphIndentation { get; init; }

        /// <inheritdoc/>
        public override FlowDirection FlowDirection => Direction;

        /// <inheritdoc/>
        public override bool AlwaysCollapsible => Collapsible;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => Decorations!;

        /// <inheritdoc/>
        public override double ParagraphIndent => ParagraphIndentation;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => Alignment;

        /// <inheritdoc/>
        public override double LineHeight => Height;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => true;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties => Run;

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => Wrapping;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => Marker!;

        /// <inheritdoc/>
        public override double Indent => Indentation;

        /// <inheritdoc/>
        public override double DefaultIncrementalTab => Tab;
    }

    /// <summary>A marker used to check the unsupported marker boundary.</summary>
    private sealed class MarkerProperties : TextMarkerProperties
    {
        /// <inheritdoc/>
        public override double Offset => 0;

        /// <inheritdoc/>
        public override TextSource TextSource { get; } = new TerminalSource();
    }

    /// <summary>Supplies ordinary character defaults.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <summary>Gets the selected typeface.</summary>
        public Typeface Face { get; init; } = new("#GLOBAL USER INTERFACE");

        /// <summary>Gets the selected rendering size.</summary>
        public double Size { get; init; } = FontSize;

        /// <summary>Gets the selected run decorations.</summary>
        public TextDecorationCollection? Decorations { get; init; }

        /// <inheritdoc/>
        public override Typeface Typeface => Face;

        /// <inheritdoc/>
        public override double FontRenderingEmSize => Size;

        /// <inheritdoc/>
        public override double FontHintingEmSize => FontSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => Decorations!;

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => null!;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => null!;
    }
}
