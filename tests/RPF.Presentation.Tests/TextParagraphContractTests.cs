// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks application-extensible paragraph, marker and text-source contracts.</summary>
public sealed class TextParagraphContractTests
{
    /// <summary>The initial application font size.</summary>
    private const double InitialEmSize = 12;

    /// <summary>The number of font em units in a default tab increment.</summary>
    private const int TabEmCount = 4;

    /// <summary>A deliberately negative font size supplied by the application.</summary>
    private const double NegativeEmSize = -3;

    /// <summary>A distinct application-defined paragraph/tab distance.</summary>
    private const double OverrideDistance = 25;

    /// <summary>Virtual defaults use current run properties without caching or validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphDefaultsReadCurrentRunProperties()
    {
        RunProperties properties = new() { EmSize = InitialEmSize };
        TextParagraphProperties paragraph = new Paragraph(properties);
        await Assert.That(paragraph.AlwaysCollapsible).IsFalse();
        await Assert.That(paragraph.TextDecorations).IsNull();
        await Assert.That(paragraph.ParagraphIndent).IsEqualTo(0);
        await Assert.That(paragraph.Tabs).IsNull();
        await Assert.That(paragraph.DefaultTextRunProperties).IsSameReferenceAs(properties);
        await Assert.That(paragraph.DefaultIncrementalTab).IsEqualTo(TabEmCount * InitialEmSize);
        properties.EmSize = NegativeEmSize;
        await Assert.That(paragraph.DefaultIncrementalTab).IsEqualTo(TabEmCount * NegativeEmSize);
    }

    /// <summary>All optional paragraph slots remain overridable through the base contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphOptionalOverridesDispatch()
    {
        TextParagraphProperties paragraph = new CustomParagraph(new RunProperties());
        await Assert.That(paragraph.AlwaysCollapsible).IsTrue();
        await Assert.That(paragraph.ParagraphIndent).IsEqualTo(OverrideDistance);
        await Assert.That(paragraph.DefaultIncrementalTab).IsEqualTo(OverrideDistance);
        await Assert.That(paragraph.TextDecorations).IsSameReferenceAs(CustomParagraph.Decorations);
        await Assert.That(paragraph.Tabs).IsSameReferenceAs(CustomParagraph.TabStops);
    }

    /// <summary>Source callbacks preserve caller indices and returned object identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceAndMarkerCallbacksDispatch()
    {
        TextRun run = new TextEndOfLine(1);
        TextSpan<CultureSpecificCharacterBufferRange> preceding = new(0, new(CultureInfo.InvariantCulture, default));
        Source implementation = new(run, preceding);
        TextSource source = implementation;
        TextMarkerProperties marker = new Marker(source);
        await Assert.That(source.GetTextRun(int.MinValue)).IsSameReferenceAs(run);
        await Assert.That(implementation.RunIndex).IsEqualTo(int.MinValue);
        await Assert.That(source.GetPrecedingText(int.MaxValue)).IsSameReferenceAs(preceding);
        await Assert.That(implementation.PrecedingLimit).IsEqualTo(int.MaxValue);
        await Assert.That(source.GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int.MinValue)).IsEqualTo(int.MinValue);
        await Assert.That(marker.TextSource).IsSameReferenceAs(source);
        await Assert.That(marker.Offset).IsEqualTo(NegativeEmSize);
    }

    /// <summary>The source stores all caller pixel scales without validation or normalization.</summary>
    /// <param name="value">The supplied pixel scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1D)]
    [Arguments(0D)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    public async Task SourcePixelsPerDipRetainsCallerValue(double value)
    {
        TextSource source = new Source(new TextEndOfLine(1), new(0, new(CultureInfo.InvariantCulture, default))) { PixelsPerDip = value };
        await Assert.That(BitConverter.DoubleToInt64Bits(source.PixelsPerDip)).IsEqualTo(BitConverter.DoubleToInt64Bits(value));
    }

    /// <summary>Implemented virtual getters and source DPI accessors retain explicit accessor metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AccessorsDoNotAcquireCompilerGeneratedAttributes()
    {
        Type attribute = typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute);
        foreach (PropertyInfo property in typeof(TextParagraphProperties).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            await Assert.That(property.GetMethod!.IsDefined(attribute, false)).IsFalse();
        }

        PropertyInfo dpi = typeof(TextSource).GetProperty(nameof(TextSource.PixelsPerDip))!;
        await Assert.That(dpi.GetMethod!.IsDefined(attribute, false)).IsFalse();
        await Assert.That(dpi.SetMethod!.IsDefined(attribute, false)).IsFalse();
    }

    /// <summary>Supplies the mandatory paragraph slots from an application subclass.</summary>
    /// <param name="properties">The retained run properties.</param>
    private class Paragraph(TextRunProperties properties) : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => TextAlignment.Left;

        /// <inheritdoc/>
        public override double LineHeight => 0;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => true;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties => properties;

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;
    }

    /// <summary>Supplies all optional paragraph overrides.</summary>
    /// <param name="properties">The retained run properties.</param>
    private sealed class CustomParagraph(TextRunProperties properties) : Paragraph(properties)
    {
        /// <summary>The retained application decoration list.</summary>
        internal static readonly TextDecorationCollection Decorations = new();

        /// <summary>The retained application tab list.</summary>
        internal static readonly IList<TextTabProperties> TabStops = [new(TextTabAlignment.Left, OverrideDistance, 0, 0)];

        /// <inheritdoc/>
        public override bool AlwaysCollapsible => true;

        /// <inheritdoc/>
        public override double ParagraphIndent => OverrideDistance;

        /// <inheritdoc/>
        public override double DefaultIncrementalTab => OverrideDistance;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => Decorations;

        /// <inheritdoc/>
        public override IList<TextTabProperties> Tabs => TabStops;
    }

    /// <summary>Retains a marker source and an unrestricted application offset.</summary>
    /// <param name="source">The marker source.</param>
    private sealed class Marker(TextSource source) : TextMarkerProperties
    {
        /// <inheritdoc/>
        public override double Offset => NegativeEmSize;

        /// <inheritdoc/>
        public override TextSource TextSource => source;
    }

    /// <summary>Records callbacks while returning retained application objects.</summary>
    /// <param name="run">The retained run.</param>
    /// <param name="preceding">The retained preceding-text span.</param>
    private sealed class Source(TextRun run, TextSpan<CultureSpecificCharacterBufferRange> preceding) : TextSource
    {
        /// <summary>Gets the latest requested run index.</summary>
        internal int RunIndex { get; private set; }

        /// <summary>Gets the latest preceding-text limit.</summary>
        internal int PrecedingLimit { get; private set; }

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            RunIndex = textSourceCharacterIndex;
            return run;
        }

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit)
        {
            PrecedingLimit = textSourceCharacterIndexLimit;
            return preceding;
        }

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Supplies mutable font sizes and ordinary run properties.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new("Example");

        /// <inheritdoc/>
        public override double FontRenderingEmSize => EmSize;

        /// <inheritdoc/>
        public override double FontHintingEmSize => EmSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations { get; } = new();

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => Brushes.Transparent;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects { get; } = new();

        /// <summary>Gets or sets the application's font size.</summary>
        internal double EmSize { get; set; } = InitialEmSize;
    }
}
