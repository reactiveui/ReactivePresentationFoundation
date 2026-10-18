// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible metadata for dependency-property owner aliases.</summary>
public sealed class AddedOwnerMetadataTests
{
    /// <summary>Preserves text inheritance and layout invalidation for every text owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextOwnersPreserveInheritedLayoutMetadata()
    {
        DependencyProperty[] measuredProperties =
        [
            TextElement.FontFamilyProperty,
            TextElement.FontSizeProperty,
            TextElement.FontWeightProperty,
            TextElement.FontStyleProperty,
            TextElement.FontStretchProperty,
        ];

        foreach (var property in measuredProperties)
        {
            await AssertTextMetadata(property.DefaultMetadata, affectsMeasure: true);
            await AssertTextMetadata(property.GetMetadata(typeof(Control)), affectsMeasure: true);
            await AssertTextMetadata(property.GetMetadata(typeof(TextBlock)), affectsMeasure: true);
        }

        await AssertTextMetadata(TextElement.ForegroundProperty.DefaultMetadata, affectsMeasure: false);
        await AssertTextMetadata(Control.ForegroundProperty.GetMetadata(typeof(Control)), affectsMeasure: false);
        await AssertTextMetadata(TextBlock.ForegroundProperty.GetMetadata(typeof(TextBlock)), affectsMeasure: false);
    }

    /// <summary>Preserves inheritance and binding defaults on non-text owner aliases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkOwnersPreserveDataContextAndPopupMetadata()
    {
        var dataContext = (FrameworkPropertyMetadata)FrameworkContentElement.DataContextProperty.GetMetadata(typeof(FrameworkContentElement));
        var name = (UIPropertyMetadata)FrameworkContentElement.NameProperty.GetMetadata(typeof(FrameworkContentElement));
        var isOpen = (FrameworkPropertyMetadata)ToolTip.IsOpenProperty.GetMetadata(typeof(ToolTip));
        await Assert.That(dataContext.Inherits).IsTrue();
        await Assert.That(name.IsAnimationProhibited).IsFalse();
        await Assert.That(isOpen.BindsTwoWayByDefault).IsTrue();
    }

    /// <summary>Checks the common text metadata contract.</summary>
    /// <param name="metadata">The owner metadata.</param>
    /// <param name="affectsMeasure">Whether the property changes text measurement.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertTextMetadata(System.Windows.PropertyMetadata metadata, bool affectsMeasure)
    {
        var frameworkMetadata = (FrameworkPropertyMetadata)metadata;
        await Assert.That(frameworkMetadata.Inherits).IsTrue();
        await Assert.That(frameworkMetadata.AffectsMeasure).IsEqualTo(affectsMeasure);
        await Assert.That(frameworkMetadata.AffectsRender).IsTrue();
    }
}
