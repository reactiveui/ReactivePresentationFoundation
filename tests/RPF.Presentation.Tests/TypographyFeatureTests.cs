// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks that typography properties compile into the OpenType features WPF passes to the shaper.</summary>
[NotInParallel]
public sealed class TypographyFeatureTests
{
    /// <summary>The font size.</summary>
    private const double FontSize = 10;

    /// <summary>The arranged size.</summary>
    private const double Extent = 200;

    /// <summary>The stylistic alternate that is selected.</summary>
    private const int AlternateIndex = 2;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs fixed advances.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FixedAdvanceTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The default typography adds no features, so text is shaped with the defaults of the font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTypographyHasNoFeatures()
    {
        var target = new TextBlock { Text = "0", FontSize = FontSize };
        await Assert.That(Features(target)).IsNull();
    }

    /// <summary>Enabled properties add their features after the default ones, in WPF's order; disabled ones add nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnabledPropertiesAddFeaturesInWpfOrder()
    {
        var run = new Run("0");
        var target = new TextBlock { FontSize = FontSize };
        target.Inlines.Add(run);
        Typography.SetSlashedZero(target, true);
        Typography.SetCapitals(run, FontCapitals.SmallCaps);
        Typography.SetStylisticAlternates(run, AlternateIndex);
        Typography.SetNumeralStyle(run, FontNumeralStyle.OldStyle);
        Typography.SetNumeralAlignment(run, FontNumeralAlignment.Tabular);
        Typography.SetKerning(run, false);
        await Assert.That(Features(target)).IsEqualTo("calt,clig,zero,liga,salt=2,smcp,tnum,onum");
    }

    /// <summary>Typography properties affect measure and render, and are inherited, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypographyPropertiesAffectMeasureAndRender()
    {
        var metadata = (FrameworkPropertyMetadata)Typography.StylisticSet1Property.GetMetadata(typeof(TextBlock));
        await Assert.That(metadata.AffectsMeasure).IsTrue();
        await Assert.That(metadata.AffectsRender).IsTrue();
        await Assert.That(metadata.Inherits).IsTrue();
    }

    /// <summary>Gets the features the first text run of a text block is shaped with.</summary>
    /// <param name="target">The text block.</param>
    /// <returns>The features.</returns>
    private static string? Features(TextBlock target)
    {
        target.Measure(new(Extent, Extent));
        target.Arrange(new(0, 0, Extent, Extent));
        using var drawing = new DrawingRecorder();
        target.RenderDrawing(drawing);
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                return text.Shaping.Features;
            }
        }

        throw new InvalidOperationException("The text block drew no text.");
    }
}
