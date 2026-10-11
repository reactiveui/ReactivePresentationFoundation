// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the attached typography properties, the instance typography object and element access.</summary>
[NotInParallel]
public sealed class TypographyTests
{
    /// <summary>A new typography object has the WPF default values.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsMatchTheWpfDefaults()
    {
        var typography = new TextBlock().Typography;

        await Assert.That(typography.Kerning).IsTrue();
        await Assert.That(typography.StandardLigatures).IsTrue();
        await Assert.That(typography.ContextualLigatures).IsTrue();
        await Assert.That(typography.ContextualAlternates).IsTrue();
        await Assert.That(typography.Capitals).IsEqualTo(FontCapitals.Normal);
        await Assert.That(typography.AnnotationAlternates).IsEqualTo(0);
        await Assert.That(typography.DiscretionaryLigatures).IsFalse();
        await Assert.That(typography.StylisticSet1).IsFalse();
    }

    /// <summary>The attached accessors store a value on the element and read it back.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AttachedAccessorsStoreAndReadTheValue()
    {
        var border = new Border();

        Typography.SetCapitals(border, FontCapitals.SmallCaps);
        Typography.SetStylisticSet9(border, true);

        await Assert.That(Typography.GetCapitals(border)).IsEqualTo(FontCapitals.SmallCaps);
        await Assert.That(Typography.GetStylisticSet9(border)).IsTrue();
        await Assert.That(Typography.GetStylisticSet10(border)).IsFalse();
    }

    /// <summary>Writing an instance property of an element's typography object changes the element's value.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task InstancePropertyWritesThroughToTheElement()
    {
        var block = new TextBlock();

        block.Typography.Kerning = false;
        block.Typography.Fraction = FontFraction.Stacked;

        await Assert.That(Typography.GetKerning(block)).IsFalse();
        await Assert.That(Typography.GetFraction(block)).IsEqualTo(FontFraction.Stacked);
        await Assert.That(block.Typography.Kerning).IsFalse();
    }

    /// <summary>A child text element inherits the typography value of its parent.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ChildElementInheritsTheValue()
    {
        var block = new TextBlock();
        var span = new Span();
        block.Inlines.Add(span);

        Typography.SetNumeralStyle(block, FontNumeralStyle.OldStyle);

        await Assert.That(Typography.GetNumeralStyle(span)).IsEqualTo(FontNumeralStyle.OldStyle);
    }

    /// <summary>The typography objects of different elements keep their own values.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ElementsKeepTheirOwnValues()
    {
        var first = new TextBlock().Typography;
        var second = new TextBlock().Typography;

        first.StylisticSet20 = true;

        await Assert.That(first.StylisticSet20).IsTrue();
        await Assert.That(second.StylisticSet20).IsFalse();
    }

    /// <summary>The accessors reject a null element.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AccessorsRejectANullElement()
    {
        await Assert.That(static () => Typography.GetKerning(null)).Throws<ArgumentNullException>();
        await Assert.That(static () => Typography.SetKerning(null, true)).Throws<ArgumentNullException>();
    }

    /// <summary>The text and document elements expose the typography object of their own values.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ElementsExposeTheirTypography()
    {
        var textBox = new TextBox();
        var document = new FlowDocument();

        await Assert.That(textBox.Typography).IsNotNull();
        await Assert.That(document.Typography).IsNotNull();
        await Assert.That(textBox.Typography.Kerning).IsTrue();

        textBox.Typography.StylisticSet5 = true;

        await Assert.That(Typography.GetStylisticSet5(textBox)).IsTrue();
    }

    /// <summary>The last stylistic set is stored independently of the first.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LastStylisticSetIsStoredIndependently()
    {
        var border = new Border();

        Typography.SetStylisticSet1(border, true);

        await Assert.That(Typography.GetStylisticSet1(border)).IsTrue();
        await Assert.That(Typography.GetStylisticSet20(border)).IsFalse();
    }
}
