// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the native attached flow-direction contract.</summary>
public sealed class FrameworkElementFlowDirectionPropertyTests
{
    /// <summary>Checks metadata and the ordinary framework-element wrapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesNativeMetadataAndWrapper()
    {
        var property = FrameworkElement.FlowDirectionProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(FrameworkElement));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(FlowDirection));
        await Assert.That(metadata.DefaultValue).IsEqualTo((object)FlowDirection.LeftToRight);
        await Assert.That(metadata.Inherits).IsTrue();
        await Assert.That(metadata.AffectsParentArrange).IsTrue();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(metadata.AffectsParentMeasure).IsFalse();
        await Assert.That(metadata.PropertyChangedCallback).IsNotNull();
        await Assert.That(metadata.CoerceValueCallback).IsNotNull();
        FrameworkElement element = new() { FlowDirection = FlowDirection.RightToLeft };
        await Assert.That(element.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        element.ClearValue(property);
        await Assert.That(element.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
    }

    /// <summary>Checks arbitrary dependency objects and native null argument names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedAccessorsValidateAndRoundTrip()
    {
        DependencyObject target = new();
        FrameworkElement.SetFlowDirection(target, FlowDirection.RightToLeft);
        await Assert.That(FrameworkElement.GetFlowDirection(target)).IsEqualTo(FlowDirection.RightToLeft);
        var getFailure = await Assert.That(static () => FrameworkElement.GetFlowDirection(null!)).Throws<ArgumentNullException>();
        var setFailure = await Assert.That(static () => FrameworkElement.SetFlowDirection(null!, FlowDirection.LeftToRight)).Throws<ArgumentNullException>();
        await Assert.That(getFailure!.ParamName).IsEqualTo("element");
        await Assert.That(setFailure!.ParamName).IsEqualTo("element");
    }
}
