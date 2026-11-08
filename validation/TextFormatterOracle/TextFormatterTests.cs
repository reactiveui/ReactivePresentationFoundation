// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace TextFormatterOracle;

/// <summary>Contracts against genuine Windows WPF, without RPF references.</summary>
public sealed class TextFormatterTests
{
    /// <summary>A finite paragraph width.</summary>
    private const double ParagraphWidth = 100;

    /// <summary>The public declared method count.</summary>
    private const int PublicMethodCount = 7;

    /// <summary>The stage at which default run properties are validated.</summary>
    private const int RunPropertiesStage = 3;

    /// <summary>Requires the intended servicing runtime and exact accessible abstract surface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MetadataMatchesWpfContract()
    {
        var type = typeof(TextFormatter);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(typeof(IDisposable).IsAssignableFrom(type)).IsTrue();
        await Assert.That(FileVersionInfo.GetVersionInfo(type.Assembly.Location).ProductVersion!.StartsWith("10.0.13", StringComparison.Ordinal)).IsTrue();
        await Assert.That(methods.Length).IsEqualTo(PublicMethodCount);
        var signatures = new List<string>();
        foreach (var method in methods)
        {
            if (method.IsAbstract)
            {
                signatures.Add(Signature(method));
            }
        }

        signatures.Sort(StringComparer.Ordinal);
        await Assert.That(string.Join(";", signatures)).IsEqualTo(
            "FormatLine(TextSource,Int32,Double,TextParagraphProperties,TextLineBreak)->TextLine;FormatLine(TextSource,Int32,Double,TextParagraphProperties,TextLineBreak,TextRunCache)->TextLine;FormatMinMaxParagraphWidth(TextSource,Int32,TextParagraphProperties)->MinMaxParagraphWidth;FormatMinMaxParagraphWidth(TextSource,Int32,TextParagraphProperties,TextRunCache)->MinMaxParagraphWidth");
        var constructor = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0];
        await Assert.That(constructor.IsFamily).IsTrue();
        await Assert.That(constructor.GetParameters().Length).IsEqualTo(0);
        var dispose = type.GetMethod(nameof(IDisposable.Dispose))!;
        await Assert.That(dispose.IsVirtual && !dispose.IsAbstract && !dispose.IsFinal).IsTrue();
        await Assert.That(type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length).IsEqualTo(0);
    }

    /// <summary>Rejects undefined formatting modes with the named enum argument.</summary>
    /// <param name="value">Undefined underlying enum value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(2)]
    [Arguments(int.MinValue)]
    [Arguments(int.MaxValue)]
    public async Task CreateInvalidModeThrows(int value)
    {
        var exception = await Assert.That(() => TextFormatter.Create((TextFormattingMode)value)).Throws<InvalidEnumArgumentException>();
        await Assert.That(exception!.ParamName).IsEqualTo("textFormattingMode");
    }

    /// <summary>Factory calls own distinct identities and repeated disposal permits subsequent formatting.</summary>
    /// <param name="mode">A supported formatting mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextFormattingMode.Ideal)]
    [Arguments(TextFormattingMode.Display)]
    public async Task CreateIdentityAndDisposal(TextFormattingMode mode)
    {
        using var first = TextFormatter.Create(mode);
        using var second = TextFormatter.Create(mode);
        using var defaultFormatter = TextFormatter.Create();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first, defaultFormatter)).IsFalse();
        using (var initialLine = first.FormatLine(new TerminalSource(), 0, ParagraphWidth, new ParagraphProperties(), null))
        {
            await Assert.That(initialLine.Length).IsEqualTo(1);
        }

        first.Dispose();
        first.Dispose();
        using var line = first.FormatLine(new TerminalSource(), 0, ParagraphWidth, new ParagraphProperties(), null);
        await Assert.That(line.Length).IsEqualTo(1);
    }

    /// <summary>A cached terminal run avoids callbacks until changed or invalidated.</summary>
    /// <param name="mode">The native formatting mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextFormattingMode.Ideal)]
    [Arguments(TextFormattingMode.Display)]
    public async Task TerminalMinMaxCacheReuse(TextFormattingMode mode)
    {
        const int AfterChange = 2;
        const int AfterInvalidation = 3;
        using var formatter = TextFormatter.Create(mode);
        var source = new TerminalSource();
        var cache = new TextRunCache();
        var properties = new ParagraphProperties();
        var first = formatter.FormatMinMaxParagraphWidth(source, 0, properties, cache);
        await Assert.That(first.MinWidth).IsEqualTo(0.0);
        await Assert.That(first.MaxWidth).IsEqualTo(0.0);
        await Assert.That(source.Requests.Count).IsEqualTo(1);
        var second = formatter.FormatMinMaxParagraphWidth(source, 0, properties, cache);
        await Assert.That(second.MinWidth).IsEqualTo(0.0);
        await Assert.That(second.MaxWidth).IsEqualTo(0.0);
        await Assert.That(source.Requests.Count).IsEqualTo(1);
        cache.Change(0, 1, 1);
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, properties, cache);
        await Assert.That(source.Requests.Count).IsEqualTo(AfterChange);
        cache.Invalidate();
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, properties, cache);
        await Assert.That(source.Requests.Count).IsEqualTo(AfterInvalidation);
    }

    /// <summary>Run caches retain terminal runs across sources and formatting modes until overlapping edits.</summary>
    /// <param name="changeIndex">The edit offset relative to the cached run.</param>
    /// <param name="expectedCalls">Callbacks expected after editing.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1, 0)]
    [Arguments(0, 1)]
    [Arguments(1, 1)]
    [Arguments(2, 1)]
    [Arguments(3, 1)]
    [Arguments(4, 1)]
    [Arguments(5, 1)]
    [Arguments(6, 1)]
    [Arguments(7, 1)]
    [Arguments(8, 0)]
    public async Task TerminalCacheAcrossSources(int changeIndex, int expectedCalls)
    {
        const int StartIndex = 7;
        using var ideal = TextFormatter.Create(TextFormattingMode.Ideal);
        using var display = TextFormatter.Create(TextFormattingMode.Display);
        var first = new TerminalSource();
        var second = new TerminalSource { ThrowOnRequest = true };
        var cache = new TextRunCache();
        var properties = new ParagraphProperties();
        _ = ideal.FormatMinMaxParagraphWidth(first, StartIndex, properties, cache);
        await Assert.That(first.Requests.Count).IsEqualTo(1);
        _ = display.FormatMinMaxParagraphWidth(second, StartIndex, properties, cache);
        await Assert.That(second.Requests.Count).IsEqualTo(0);
        second.ThrowOnRequest = false;
        cache.Change(changeIndex, 1, 1);
        _ = display.FormatMinMaxParagraphWidth(second, StartIndex, properties, cache);
        await Assert.That(second.Requests.Count).IsEqualTo(expectedCalls);
        cache.Invalidate();
        _ = ideal.FormatMinMaxParagraphWidth(second, StartIndex, properties, cache);
        await Assert.That(second.Requests.Count).IsEqualTo(expectedCalls + 1);
    }

    /// <summary>Exceptions from the text source are propagated and do not cache a terminal run.</summary>
    /// <param name="mode">The native formatting mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextFormattingMode.Ideal)]
    [Arguments(TextFormattingMode.Display)]
    public async Task SourceFailureDoesNotCacheRun(TextFormattingMode mode)
    {
        const int AfterRecovery = 2;
        using var formatter = TextFormatter.Create(mode);
        var source = new TerminalSource { ThrowOnRequest = true };
        var cache = new TextRunCache();
        var properties = new ParagraphProperties();
        await Assert.That(() => formatter.FormatMinMaxParagraphWidth(source, 0, properties, cache)).Throws<InvalidOperationException>();
        await Assert.That(source.Requests.Count).IsEqualTo(1);
        source.ThrowOnRequest = false;
        var widths = formatter.FormatMinMaxParagraphWidth(source, 0, properties, cache);
        await Assert.That(source.Requests.Count).IsEqualTo(AfterRecovery);
        await Assert.That(widths.MinWidth).IsEqualTo(0.0);
        await Assert.That(widths.MaxWidth).IsEqualTo(0.0);
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, properties, cache);
        await Assert.That(source.Requests.Count).IsEqualTo(AfterRecovery);
    }

    /// <summary>Adjacent cached terminal runs expose reference-sensitive span coalescing.</summary>
    /// <param name="shared">Whether adjacent callbacks return the same terminal object.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AdjacentTerminalCacheCoalescing(bool shared)
    {
        const int PrimedRequests = 2;
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource { SharedTerminal = shared ? new TextEndOfParagraph(1) : null };
        var cache = new TextRunCache();
        var properties = new ParagraphProperties();
        _ = formatter.FormatMinMaxParagraphWidth(source, 0, properties, cache);
        _ = formatter.FormatMinMaxParagraphWidth(source, 1, properties, cache);
        await Assert.That(source.Requests.Count).IsEqualTo(PrimedRequests);
        cache.Change(1, 0, 0);
        var throwing = new TerminalSource { ThrowOnRequest = true };
        if (shared)
        {
            await Assert.That(() => formatter.FormatMinMaxParagraphWidth(throwing, 0, properties, cache)).Throws<InvalidOperationException>();
            await Assert.That(throwing.Requests.Count).IsEqualTo(1);
        }
        else
        {
            _ = formatter.FormatMinMaxParagraphWidth(throwing, 0, properties, cache);
            await Assert.That(throwing.Requests.Count).IsEqualTo(0);
        }
    }

    /// <summary>Validation rejects earlier null arguments before width and font validation or source callbacks.</summary>
    /// <param name="operation">Zero selects FormatLine; one selects the min/max overload.</param>
    /// <param name="stage">The last absent argument in validation order.</param>
    /// <param name="parameter">Expected first rejected argument name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, "textSource")]
    [Arguments(0, 1, "textRunCache")]
    [Arguments(0, 2, "paragraphProperties")]
    [Arguments(0, 3, "paragraphProperties.DefaultTextRunProperties")]
    [Arguments(0, 4, "paragraphProperties.DefaultTextRunProperties.Typeface")]
    [Arguments(1, 0, "textSource")]
    [Arguments(1, 1, "textRunCache")]
    [Arguments(1, 2, "paragraphProperties")]
    [Arguments(1, 3, "paragraphProperties.DefaultTextRunProperties")]
    [Arguments(1, 4, "paragraphProperties.DefaultTextRunProperties.Typeface")]
    public async Task ValidationNullOrdering(int operation, int stage, string parameter)
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource();
        var properties = stage < RunPropertiesStage ? null : new ParagraphProperties(stage == RunPropertiesStage ? null : new RunProperties(null));
        var exception = await Assert.That(() =>
        {
            if (operation == 0)
            {
                using var line = formatter.FormatLine(stage == 0 ? null : source, -1, -1, properties, null, stage <= 1 ? null : new TextRunCache());
            }
            else
            {
                _ = formatter.FormatMinMaxParagraphWidth(stage == 0 ? null : source, -1, properties, stage <= 1 ? null : new TextRunCache());
            }
        }).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo(parameter);
        await Assert.That(source.Requests.Count).IsEqualTo(0);
    }

    /// <summary>Invalid widths are rejected before callbacks, even when the font size is also invalid.</summary>
    /// <param name="width">An invalid paragraph width.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1.0)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    [Arguments(double.MaxValue)]
    public async Task FormatLineWidthValidation(double width)
    {
        using var formatter = TextFormatter.Create();
        var source = new TerminalSource();
        var properties = new ParagraphProperties(new RunProperties(new Typeface("Arial"), -1));
        var exception = await Assert.That(() => formatter.FormatLine(source, 0, width, properties, null)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(exception!.ParamName).IsEqualTo("paragraphWidth");
        await Assert.That(source.Requests.Count).IsEqualTo(0);
    }

    /// <summary>Terminal-only paragraphs have no text width and preserve supplied source indices across overloads.</summary>
    /// <param name="mode">A supported formatting mode.</param>
    /// <param name="index">The starting source index, including the unchecked negative case.</param>
    /// <param name="cached">Whether to use the caller-owned cache overloads.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextFormattingMode.Ideal, 0, false)]
    [Arguments(TextFormattingMode.Ideal, 7, true)]
    [Arguments(TextFormattingMode.Display, 7, false)]
    [Arguments(TextFormattingMode.Ideal, -1, true)]
    [Arguments(TextFormattingMode.Display, 0, true)]
    [Arguments(TextFormattingMode.Display, -1, false)]
    public async Task TerminalParagraphFormats(TextFormattingMode mode, int index, bool cached)
    {
        using var formatter = TextFormatter.Create(mode);
        var source = new TerminalSource();
        var properties = new ParagraphProperties();
        using var line = cached ? formatter.FormatLine(source, index, ParagraphWidth, properties, null, new()) : formatter.FormatLine(source, index, ParagraphWidth, properties, null);
        await Assert.That(line.Length).IsEqualTo(index < 0 ? 1 - index : 1);
        await Assert.That(line.NewlineLength).IsEqualTo(index < 0 ? 1 - index : 1);
        await Assert.That(line.Width).IsEqualTo(0.0);
        await Assert.That(line.WidthIncludingTrailingWhitespace).IsEqualTo(0.0);
        await Assert.That(line.HasOverflowed).IsFalse();
        await Assert.That(line.Height).IsGreaterThan(0.0);
        await Assert.That(source.Requests[0]).IsEqualTo(index);
        if (index < 0)
        {
            return;
        }

        var widths = cached
            ? formatter.FormatMinMaxParagraphWidth(new TerminalSource(), index, properties, new())
            : formatter.FormatMinMaxParagraphWidth(new TerminalSource(), index, properties);
        await Assert.That(widths.MinWidth).IsEqualTo(0.0);
        await Assert.That(widths.MaxWidth).IsEqualTo(0.0);
    }

    /// <summary>Builds an ordered, readable API signature.</summary>
    /// <param name="method">The method to describe.</param>
    /// <returns>The method signature.</returns>
    private static string Signature(MethodInfo method)
    {
        var names = new List<string>();
        foreach (var parameter in method.GetParameters())
        {
            names.Add(parameter.ParameterType.Name);
        }

        return $"{method.Name}({string.Join(",", names)})->{method.ReturnType.Name}";
    }

    /// <summary>Supplies only the paragraph terminator and records source requests.</summary>
    private sealed class TerminalSource : TextSource
    {
        /// <summary>Gets source indices requested by WPF.</summary>
        internal List<int> Requests { get; } = [];

        /// <summary>Gets or sets a value indicating whether source callbacks fail.</summary>
        internal bool ThrowOnRequest { get; set; }

        /// <summary>Gets or sets the terminal object reused across callbacks.</summary>
        internal TextEndOfParagraph? SharedTerminal { get; set; }

        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            Requests.Add(textSourceCharacterIndex);
            if (ThrowOnRequest)
            {
                throw new InvalidOperationException("Controlled text source failure.");
            }

            return SharedTerminal ?? new TextEndOfParagraph(1);
        }

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Provides explicit left-to-right paragraph settings.</summary>
    private sealed class ParagraphProperties : TextParagraphProperties
    {
        /// <summary>The default run settings.</summary>
        private readonly TextRunProperties? _runProperties;

        /// <summary>Initializes a new instance of the <see cref="ParagraphProperties"/> class with a specific font.</summary>
        internal ParagraphProperties()
            : this(new RunProperties(new Typeface("Arial")))
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ParagraphProperties"/> class.</summary>
        /// <param name="runProperties">The run settings, optionally absent for validation tests.</param>
        internal ParagraphProperties(TextRunProperties? runProperties) => _runProperties = runProperties;

        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        public override TextAlignment TextAlignment => TextAlignment.Left;

        public override double LineHeight => 0;

        public override bool FirstLineInParagraph => true;

        public override TextRunProperties DefaultTextRunProperties => _runProperties!;

        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        public override TextMarkerProperties TextMarkerProperties => null!;

        public override double Indent => 0;
    }

    /// <summary>Provides explicit font and culture inputs without assuming platform font metrics.</summary>
    /// <param name="typeface">The requested face.</param>
    /// <param name="size">The rendering size.</param>
    private sealed class RunProperties(Typeface? typeface, double size = 12) : TextRunProperties
    {
        public override Typeface Typeface => typeface!;

        public override double FontRenderingEmSize => size;

        public override double FontHintingEmSize => size;

        public override TextDecorationCollection TextDecorations => null!;

        public override Brush ForegroundBrush => Brushes.Black;

        public override Brush BackgroundBrush => null!;

        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        public override TextEffectCollection TextEffects => null!;
    }
}
