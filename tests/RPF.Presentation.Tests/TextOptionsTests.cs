// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies canonical attached text options and dependency-property storage.</summary>
public sealed class TextOptionsTests
{
    /// <summary>An undefined enum backing value.</summary>
    private const int InvalidMode = 99;

    /// <summary>Checks the metadata flags and original hinting owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MetadataMatchesCanonicalDefaultsAndFlags()
    {
        var formatting = (FrameworkPropertyMetadata)TextOptions.TextFormattingModeProperty.GetMetadata(typeof(DependencyObject));
        var rendering = (FrameworkPropertyMetadata)TextOptions.TextRenderingModeProperty.GetMetadata(typeof(DependencyObject));
        var hinting = TextOptions.TextHintingModeProperty.GetMetadata(typeof(DependencyObject));
        await Assert.That(formatting.DefaultValue).IsEqualTo(TextFormattingMode.Ideal);
        await Assert.That(formatting.Inherits && formatting.AffectsMeasure && formatting.AffectsRender).IsTrue();
        await Assert.That(rendering.DefaultValue).IsEqualTo(TextRenderingMode.Auto);
        await Assert.That(rendering.Inherits && rendering.AffectsRender && !rendering.AffectsMeasure).IsTrue();
        await Assert.That(hinting.GetType()).IsEqualTo(typeof(UIPropertyMetadata));
        await Assert.That(hinting.DefaultValue).IsEqualTo(TextHintingMode.Auto);
        await Assert.That(TextOptions.TextHintingModeProperty.OwnerType.FullName).IsEqualTo("MS.Internal.Media.TextOptionsInternal");
    }

    /// <summary>Checks inheritance, local precedence, clearing, and non-inherited hinting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TreeValuesInheritAndLocalValuesCanBeCleared()
    {
        var child = new Border();
        var parent = new Border { Child = child };
        TextOptions.SetTextFormattingMode(parent, TextFormattingMode.Display);
        TextOptions.SetTextRenderingMode(parent, TextRenderingMode.ClearType);
        TextOptions.SetTextHintingMode(parent, TextHintingMode.Animated);
        await Assert.That(TextOptions.GetTextFormattingMode(child)).IsEqualTo(TextFormattingMode.Display);
        await Assert.That(TextOptions.GetTextRenderingMode(child)).IsEqualTo(TextRenderingMode.ClearType);
        await Assert.That(TextOptions.GetTextHintingMode(child)).IsEqualTo(TextHintingMode.Auto);
        TextOptions.SetTextFormattingMode(child, TextFormattingMode.Ideal);
        await Assert.That(TextOptions.GetTextFormattingMode(child)).IsEqualTo(TextFormattingMode.Ideal);
        child.ClearValue(TextOptions.TextFormattingModeProperty);
        await Assert.That(TextOptions.GetTextFormattingMode(child)).IsEqualTo(TextFormattingMode.Display);
    }

    /// <summary>Checks that all accessors reject a null element.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AccessorsRejectNullElements()
    {
        await Assert.That(static () => TextOptions.GetTextFormattingMode(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextOptions.SetTextFormattingMode(null!, TextFormattingMode.Ideal)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextOptions.GetTextRenderingMode(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextOptions.SetTextRenderingMode(null!, TextRenderingMode.Auto)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextOptions.GetTextHintingMode(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextOptions.SetTextHintingMode(null!, TextHintingMode.Auto)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks validation through both attached setters and direct storage.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UndefinedModesAreRejectedWithoutChangingStoredValues()
    {
        var element = new DependencyObject();
        await Assert.That(() => TextOptions.SetTextFormattingMode(element, (TextFormattingMode)InvalidMode)).Throws<ArgumentException>();
        await Assert.That(() => element.SetValue(TextOptions.TextFormattingModeProperty, (TextFormattingMode)(-1))).Throws<ArgumentException>();
        await Assert.That(TextOptions.GetTextFormattingMode(element)).IsEqualTo(TextFormattingMode.Ideal);
        await Assert.That(() => TextOptions.SetTextRenderingMode(element, (TextRenderingMode)InvalidMode)).Throws<ArgumentException>();
        await Assert.That(() => element.SetValue(TextOptions.TextRenderingModeProperty, (TextRenderingMode)(-1))).Throws<ArgumentException>();
        await Assert.That(TextOptions.GetTextRenderingMode(element)).IsEqualTo(TextRenderingMode.Auto);
        await Assert.That(() => TextOptions.SetTextHintingMode(element, (TextHintingMode)InvalidMode)).Throws<ArgumentException>();
        await Assert.That(() => element.SetValue(TextOptions.TextHintingModeProperty, (TextHintingMode)(-1))).Throws<ArgumentException>();
        await Assert.That(TextOptions.GetTextHintingMode(element)).IsEqualTo(TextHintingMode.Auto);
    }

    /// <summary>Checks every defined mode round-trips through real attached storage.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefinedModesRoundTripIndependently()
    {
        var first = new DependencyObject();
        var second = new DependencyObject();
        foreach (var mode in Enum.GetValues<TextFormattingMode>())
        {
            TextOptions.SetTextFormattingMode(first, mode);
            await Assert.That(TextOptions.GetTextFormattingMode(first)).IsEqualTo(mode);
            await Assert.That(first.ReadLocalValue(TextOptions.TextFormattingModeProperty)).IsEqualTo(mode);
        }

        await Assert.That(TextOptions.GetTextFormattingMode(second)).IsEqualTo(TextFormattingMode.Ideal);
        foreach (var mode in Enum.GetValues<TextRenderingMode>())
        {
            TextOptions.SetTextRenderingMode(first, mode);
            await Assert.That(TextOptions.GetTextRenderingMode(first)).IsEqualTo(mode);
            await Assert.That(first.ReadLocalValue(TextOptions.TextRenderingModeProperty)).IsEqualTo(mode);
        }

        await Assert.That(TextOptions.GetTextRenderingMode(second)).IsEqualTo(TextRenderingMode.Auto);
        foreach (var mode in Enum.GetValues<TextHintingMode>())
        {
            TextOptions.SetTextHintingMode(first, mode);
            await Assert.That(TextOptions.GetTextHintingMode(first)).IsEqualTo(mode);
            await Assert.That(first.ReadLocalValue(TextOptions.TextHintingModeProperty)).IsEqualTo(mode);
        }

        await Assert.That(TextOptions.GetTextHintingMode(second)).IsEqualTo(TextHintingMode.Auto);
    }
}
