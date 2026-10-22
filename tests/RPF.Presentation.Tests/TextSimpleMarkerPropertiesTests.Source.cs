// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks retained marker source state and formatting.</summary>
public sealed partial class TextSimpleMarkerPropertiesTests
{
    /// <summary>Symbol snapshots compare formatting values while ignoring pixel scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SymbolPropertiesUseCanonicalValueEquality()
    {
        MutableRunProperties defaults = new();
        var first = Create(TextMarkerStyle.Disc, 1, defaults).TextSource.GetTextRun(0).Properties;
        var second = Create(TextMarkerStyle.Disc, 1, defaults).TextSource.GetTextRun(0).Properties;
        second.PixelsPerDip = UpdatedPixelsPerDip;
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        defaults.CurrentFontRenderingEmSize = UpdatedEmSize;
        var changed = Create(TextMarkerStyle.Disc, 1, defaults).TextSource.GetTextRun(0).Properties;
        await Assert.That(first.Equals(changed)).IsFalse();
        await Assert.That(first.Equals(string.Empty)).IsFalse();
    }

    /// <summary>Preceding text keeps the requested span length while clamping its buffer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrecedingTextClampsBufferButRetainsRequestedLength()
    {
        TextSource source = Create(TextMarkerStyle.Decimal, Ten, new()).TextSource;
        TextSpan<CultureSpecificCharacterBufferRange> shortSpan = source.GetPrecedingText(1);
        TextSpan<CultureSpecificCharacterBufferRange> longSpan = source.GetPrecedingText(LongPrecedingLimit);
        TextSpan<CultureSpecificCharacterBufferRange> negativeSpan = source.GetPrecedingText(NegativePrecedingLimit);
        await Assert.That(shortSpan.Length).IsEqualTo(1);
        await Assert.That(ReadCharacters(shortSpan.Value.CharacterBufferRange)).IsEqualTo("1");
        await Assert.That(longSpan.Length).IsEqualTo(LongPrecedingLimit);
        await Assert.That(ReadCharacters(longSpan.Value.CharacterBufferRange)).IsEqualTo("10.");
        await Assert.That(negativeSpan.Length).IsEqualTo(NegativePrecedingLimit);
        await Assert.That(negativeSpan.Value.CharacterBufferRange.Length).IsEqualTo(0);
    }

    /// <summary>Null and neutral cultures normalize while specific cultures retain identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrecedingTextUsesSpecificCulture()
    {
        MutableRunProperties missing = new() { CurrentCultureInfo = null! };
        MutableRunProperties invariant = new() { CurrentCultureInfo = CultureInfo.InvariantCulture };
        MutableRunProperties neutral = new() { CurrentCultureInfo = CultureInfo.GetCultureInfo("fr") };
        CultureInfo specific = CultureInfo.GetCultureInfo("de-DE");
        MutableRunProperties specified = new() { CurrentCultureInfo = specific };
        await Assert.That(Create(TextMarkerStyle.Decimal, 1, missing).TextSource.GetPrecedingText(1).Value.CultureInfo.Name)
            .IsEqualTo(string.Empty);
        await Assert.That(Create(TextMarkerStyle.Decimal, 1, invariant).TextSource.GetPrecedingText(1).Value.CultureInfo.Name)
            .IsEqualTo(string.Empty);
        await Assert.That(Create(TextMarkerStyle.Decimal, 1, neutral).TextSource.GetPrecedingText(1).Value.CultureInfo.Name)
            .IsEqualTo("fr-FR");
        await Assert.That(Create(TextMarkerStyle.Decimal, 1, specified).TextSource.GetPrecedingText(1).Value.CultureInfo)
            .IsSameReferenceAs(specific);
    }

    /// <summary>Numbered markers retain their default properties and publish source DPI on character fetch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumberedSourceSharesDefaultsAndPublishesPixelsBeforeCharacters()
    {
        MutableRunProperties defaults = new() { PixelsPerDip = 1 };
        TextSource source = Create(TextMarkerStyle.Decimal, Ten, defaults).TextSource;
        await Assert.That(source.PixelsPerDip).IsEqualTo(1);
        source.PixelsPerDip = UpdatedPixelsPerDip;
        await Assert.That(defaults.PixelsPerDip).IsEqualTo(1);
        TextCharacters run = (TextCharacters)source.GetTextRun(0);
        await Assert.That(run.Properties).IsSameReferenceAs(defaults);
        await Assert.That(defaults.PixelsPerDip).IsEqualTo(UpdatedPixelsPerDip);
    }

    /// <summary>Terminal lookup leaves DPI unchanged; a negative lookup publishes it before throwing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourcePixelPublicationFollowsCharacterLookupOrder()
    {
        MutableRunProperties defaults = new() { PixelsPerDip = 1 };
        TextSource source = Create(TextMarkerStyle.Decimal, 1, defaults).TextSource;
        source.PixelsPerDip = UpdatedPixelsPerDip;
        _ = source.GetTextRun(PastSymbol + 1);
        await Assert.That(defaults.PixelsPerDip).IsEqualTo(1);
        await Assert.That(() => source.GetTextRun(NegativeIndex)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(defaults.PixelsPerDip).IsEqualTo(UpdatedPixelsPerDip);
    }

    /// <summary>A bullet snapshots scalar and reference formatting when the marker is created.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BulletFormattingIsSnapshotWithSharedObjects()
    {
        Typeface initialFace = new(new FontFamily("Example"), FontStyles.Italic, FontWeights.Bold, FontStretches.Expanded);
        TextDecorationCollection decorations = new();
        Brush foreground = Brushes.Red;
        Brush background = Brushes.Blue;
        CultureInfo culture = CultureInfo.GetCultureInfo("de-DE");
        MutableRunProperties defaults = new()
        {
            CurrentTypeface = initialFace,
            CurrentForegroundBrush = foreground,
            CurrentBackgroundBrush = background,
            CurrentCultureInfo = culture,
        };
        defaults.SetDecorations(decorations);
        TextSource source = Create(TextMarkerStyle.Disc, NegativeIndex, defaults).TextSource;
        defaults.CurrentTypeface = new("Changed");
        defaults.CurrentFontRenderingEmSize = UpdatedEmSize;
        defaults.CurrentFontHintingEmSize = UpdatedEmSize;
        defaults.SetDecorations(new());
        defaults.CurrentForegroundBrush = Brushes.Green;
        defaults.CurrentBackgroundBrush = Brushes.Yellow;
        defaults.CurrentCultureInfo = CultureInfo.GetCultureInfo("fr-FR");
        defaults.CurrentBaselineAlignment = BaselineAlignment.Subscript;
        TextRunProperties snapshot = source.GetTextRun(0).Properties;
        await Assert.That(snapshot).IsNotSameReferenceAs(defaults);
        await Assert.That(snapshot.Typeface.FontFamily.Source).IsEqualTo("Wingdings");
        await Assert.That(snapshot.Typeface.Style).IsEqualTo(initialFace.Style);
        await Assert.That(snapshot.Typeface.Weight).IsEqualTo(initialFace.Weight);
        await Assert.That(snapshot.Typeface.Stretch).IsEqualTo(initialFace.Stretch);
        await Assert.That(snapshot.FontRenderingEmSize).IsEqualTo(InitialEmSize);
        await Assert.That(snapshot.FontHintingEmSize).IsEqualTo(InitialHintingSize);
        await Assert.That(snapshot.TextDecorations).IsSameReferenceAs(decorations);
        await Assert.That(snapshot.ForegroundBrush).IsSameReferenceAs(foreground);
        await Assert.That(snapshot.BackgroundBrush).IsSameReferenceAs(background);
        await Assert.That(snapshot.BaselineAlignment).IsEqualTo(BaselineAlignment.Superscript);
        await Assert.That(snapshot.CultureInfo).IsSameReferenceAs(culture);
        await Assert.That(snapshot.TextEffects).IsNull();
        await Assert.That(snapshot.TypographyProperties).IsNull();
        await Assert.That(snapshot.NumberSubstitution).IsNull();
    }
}
