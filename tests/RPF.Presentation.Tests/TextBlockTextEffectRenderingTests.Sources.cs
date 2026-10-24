// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks structural source positions, wrapping and baseline placement of effected glyphs.</summary>
public sealed partial class TextBlockTextEffectRenderingTests
{
    /// <summary>Counts each sibling Run's start and end symbols when resolving the second Run's collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SiblingRunCollectionUsesGlobalContainerPosition()
    {
        const int SecondRunTextStart = 5;
        var first = new Run("AB");
        var second = new Run("CD") { TextEffects = [Effect(SecondRunTextStart, 1, Brushes.Blue)] };
        var target = new TextBlock(first) { FontSize = FontSize, Foreground = Brushes.Green };
        target.Inlines.Add(second);
        Layout(target);
        var glyphs = Glyphs(Draw(target));
        await Assert.That(glyphs.Length).IsEqualTo(ThreeFragments);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AB");
        await Assert.That(glyphs[1].Text.Text).IsEqualTo("C");
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Blue);
        await Assert.That(glyphs[2].Text.Text).IsEqualTo("D");
        await Assert.That(ColorOf(glyphs[2])).IsEqualTo(Colors.Green);
    }

    /// <summary>Includes empty wrappers, line-break edges and embedded object symbols in absolute positions.</summary>
    /// <param name="prefixKind">The structural prefix to create.</param>
    /// <param name="textStart">The first visible character's source position.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 3)]
    [Arguments(1, 3)]
    [Arguments(2, 4)]
    [Arguments(3, 3)]
    public async Task StructuralPrefixAdvancesSourcePosition(int prefixKind, int textStart)
    {
        const int EmbeddedObjectKind = 2;
        Inline prefix = prefixKind switch
        {
            0 => new Run(),
            1 => new LineBreak(),
            EmbeddedObjectKind => new InlineUIContainer(new Border { Width = FontSize, Height = FontSize }),
            _ => new InlineUIContainer(),
        };
        var target = new TextBlock(prefix) { FontSize = FontSize, Foreground = Brushes.Green };
        target.Inlines.Add(new Run("AB") { TextEffects = [Effect(textStart, 1, Brushes.Blue)] });
        Layout(target);
        var glyphs = Glyphs(Draw(target));
        await Assert.That(glyphs.Length).IsEqualTo(PairCount);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Green);
    }

    /// <summary>Does not confuse the Run's opening symbol with its first text character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunOpeningSymbolRangeHasNoVisibleEffect()
    {
        var target = new TextBlock(new Run("AV") { TextEffects = [Effect(0, 1, Brushes.Red)] }) { FontSize = FontSize, Foreground = Brushes.Green };
        Layout(target);
        var glyphs = Glyphs(Draw(target));
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AV");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Green);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(PairWidth);
    }

    /// <summary>Counts both UTF-16 units of a supplementary character before the following character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SupplementaryCharacterAdvancesTheSourceByTwoUtf16Units()
    {
        const int FollowingCharacterPosition = 3;
        var target = new TextBlock(new Run("\U0001F600A") { TextEffects = [Effect(FollowingCharacterPosition, 1, Brushes.Red)] }) { FontSize = FontSize, Foreground = Brushes.Green };
        Layout(target);
        var glyphs = Glyphs(Draw(target));
        await Assert.That(glyphs.Length).IsEqualTo(PairCount);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("\U0001F600");
        await Assert.That(glyphs[1].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Green);
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Red);
    }

    /// <summary>Keeps source ranges absolute while painting each wrapped line at its own origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappedRangeRetainsSourceOffsetsAndLineOrigins()
    {
        const int FourFragments = 4;
        var target = new TextBlock
        {
            Text = "ABCD",
            FontSize = FontSize,
            Foreground = Brushes.Green,
            TextWrapping = TextWrapping.Wrap,
            TextEffects = [Effect(1, PairCount, Brushes.Blue)],
        };
        Layout(target, FontSize + FontSize);
        var glyphs = Glyphs(Draw(target));
        await Assert.That(glyphs.Length).IsEqualTo(FourFragments);
        await Assert.That(glyphs[1].Text.Text).IsEqualTo("B");
        await Assert.That(glyphs[1].Origin).IsEqualTo(new(FontSize, 0));
        await Assert.That(glyphs[2].Text.Text).IsEqualTo("C");
        await Assert.That(glyphs[2].Origin).IsEqualTo(new(0, FontSize));
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[2])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[3])).IsEqualTo(Colors.Green);
    }

    /// <summary>Uses baseline alignment before applying drawing effects without expanding measured extent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuperscriptEffectPreservesBaselinePlacementAndMeasuredExtent()
    {
        const double LargeSize = 24;
        const double AnchorTop = 3;
        const double ExpectedHeight = 27;
        const double Translation = 5;
        const int SecondRunTextStart = 4;
        var effect = Effect(SecondRunTextStart, 1, Brushes.Red);
        effect.Transform = new TranslateTransform(0, Translation);
        var target = new TextBlock(new Run("A") { FontSize = LargeSize }) { FontSize = FontSize };
        target.Inlines.Add(new Run("B") { BaselineAlignment = BaselineAlignment.Superscript, TextEffects = [effect] });
        Layout(target);
        var commands = Draw(target);
        var glyphs = Glyphs(commands);
        await Assert.That(glyphs.Length).IsEqualTo(PairCount);
        await Assert.That(glyphs[0].Origin).IsEqualTo(new(0, AnchorTop));
        await Assert.That(glyphs[1].Origin).IsEqualTo(new(LargeSize, 0));
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Red);
        await Assert.That(target.DesiredSize).IsEqualTo(new(LargeSize + FontSize, ExpectedHeight));
        await Assert.That(((TransformDrawCommand)commands[1]).Transform!.Value).IsEqualTo(effect.Transform.Value);
    }

    /// <summary>Treats explicit null as an empty collection for both source paths.</summary>
    /// <param name="useInline">Whether to use a logical Run.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullCollectionPaintsOrdinaryGlyphs(bool useInline)
    {
        var target = useInline
            ? new TextBlock(new Run("AV") { TextEffects = null! })
            : new TextBlock { Text = "AV", TextEffects = null! };
        target.FontSize = FontSize;
        target.Foreground = Brushes.Green;
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(ColorOf(Glyphs(commands)[0])).IsEqualTo(Colors.Green);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(PairWidth);
    }
}
