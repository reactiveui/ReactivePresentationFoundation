// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF opacity dependency-property metadata on its owner.</summary>
public sealed class UIElementIsVisibleParityOpacityMetadataTests
{
    /// <summary>The registered owner metadata has WPF's type, default and callback contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpacityHasWpfOwnerMetadata()
    {
        var metadata = UIElement.OpacityProperty.GetMetadata(typeof(UIElement));
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(UIPropertyMetadata));
        var uiMetadata = (UIPropertyMetadata)metadata;
        await Assert.That(uiMetadata.DefaultValue).IsEqualTo(1.0);
        await Assert.That(uiMetadata.PropertyChangedCallback).IsNotNull();
        await Assert.That(uiMetadata.CoerceValueCallback).IsNull();
        await Assert.That(uiMetadata.IsAnimationProhibited).IsFalse();
        await Assert.That(() => uiMetadata.IsAnimationProhibited = true).Throws<InvalidOperationException>();
    }

    /// <summary>Setting and clearing the property retains its default and change notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OpacitySetAndClearRestoreDefaultAndInvalidate()
    {
        const double changedOpacity = 0.4;
        const int expectedInvalidations = 2;
        var element = new UIElement();
        var invalidations = 0;
        element.Invalidated += (_, _) => invalidations++;
        var initial = element.Opacity;
        element.Opacity = changedOpacity;
        var changed = element.Opacity;
        var local = element.ReadLocalValue(UIElement.OpacityProperty);
        element.ClearValue(UIElement.OpacityProperty);
        var restored = element.Opacity;
        var clearedLocal = element.ReadLocalValue(UIElement.OpacityProperty);

        await Assert.That(initial).IsEqualTo(1.0);
        await Assert.That(changed).IsEqualTo(changedOpacity);
        await Assert.That(local).IsEqualTo(changedOpacity);
        await Assert.That(restored).IsEqualTo(1.0);
        await Assert.That(clearedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(invalidations).IsEqualTo(expectedInvalidations);
    }
}
