// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks line-height properties through the public XAML reader.</summary>
public sealed class TextBlockLineHeightXamlTests
{
    /// <summary>The standard presentation namespace declaration.</summary>
    private const string NamespaceDeclaration = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>The expected device-independent height of 18 typographic points.</summary>
    private const double ConvertedHeight = 24;

    /// <summary>Converts both automatic and unit-bearing instance properties on all three owners.</summary>
    /// <param name="element">The owner element name.</param>
    /// <param name="height">The source height.</param>
    /// <param name="automatic">Whether the parsed value is automatic.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("TextBlock", "Auto", true)]
    [Arguments("TextBlock", "18pt", false)]
    [Arguments("Paragraph", "Auto", true)]
    [Arguments("Paragraph", "18pt", false)]
    [Arguments("FlowDocument", "Auto", true)]
    [Arguments("FlowDocument", "18pt", false)]
    public async Task InstanceLineHeightUsesLengthConversion(string element, string height, bool automatic)
    {
        var loaded = (DependencyObject)XamlReader.Parse($"<{element} {NamespaceDeclaration} LineHeight='{height}' LineStackingStrategy='BlockLineHeight'/>");
        var actual = Block.GetLineHeight(loaded);
        if (automatic)
        {
            await Assert.That(double.IsNaN(actual)).IsTrue();
        }
        else
        {
            await Assert.That(actual).IsEqualTo(ConvertedHeight);
        }

        await Assert.That(Block.GetLineStackingStrategy(loaded)).IsEqualTo(LineStackingStrategy.BlockLineHeight);
    }

    /// <summary>Resolves attached owners and inherits their converted values into the child TextBlock.</summary>
    /// <param name="owner">The attached owner name.</param>
    /// <param name="height">The source height.</param>
    /// <param name="automatic">Whether the value is automatic.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("Block", "Auto", true)]
    [Arguments("Block", "18pt", false)]
    [Arguments("TextBlock", "Auto", true)]
    [Arguments("TextBlock", "18pt", false)]
    public async Task AttachedLineHeightConvertsAndInherits(string owner, string height, bool automatic)
    {
        var loaded = (Border)XamlReader.Parse($"<Border {NamespaceDeclaration} {owner}.LineHeight='{height}' {owner}.LineStackingStrategy='MaxHeight'><TextBlock Text='child'/></Border>");
        var child = (TextBlock)loaded.Child!;
        if (automatic)
        {
            await Assert.That(double.IsNaN(child.LineHeight)).IsTrue();
        }
        else
        {
            await Assert.That(child.LineHeight).IsEqualTo(ConvertedHeight);
        }

        await Assert.That(child.LineStackingStrategy).IsEqualTo(LineStackingStrategy.MaxHeight);
        await Assert.That(child.ReadLocalValue(TextBlock.LineHeightProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }
}
