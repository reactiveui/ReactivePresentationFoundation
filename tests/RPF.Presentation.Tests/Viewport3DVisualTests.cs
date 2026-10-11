// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the viewport rectangle dependency property contract.</summary>
public sealed class Viewport3DVisualTests
{
    /// <summary>Checks the default rectangle and the distinction between a default and local empty value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewportDefaultsToEmptyAndAcceptsAnExplicitEmptyValue()
    {
        var viewport = new Viewport3DVisual();
        var property = Viewport3DVisual.ViewportProperty;
        var metadataDefault = (Rect)property.GetMetadata(typeof(Viewport3DVisual)).DefaultValue!;
        var initial = viewport.Viewport;
        var initialLocal = viewport.ReadLocalValue(property);
        viewport.Viewport = default;
        viewport.Viewport = Rect.Empty;
        var assigned = viewport.Viewport;
        var assignedLocal = (Rect)viewport.ReadLocalValue(property)!;
        viewport.ClearValue(property);
        var cleared = viewport.Viewport;
        var clearedLocal = viewport.ReadLocalValue(property);

        await Assert.That(metadataDefault).IsEqualTo(Rect.Empty);
        await Assert.That(initial).IsEqualTo(Rect.Empty);
        await Assert.That(initialLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(assigned).IsEqualTo(Rect.Empty);
        await Assert.That(assignedLocal).IsEqualTo(Rect.Empty);
        await Assert.That(cleared).IsEqualTo(Rect.Empty);
        await Assert.That(clearedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Checks the dependency property preserves nonfinite rectangles.</summary>
    /// <param name="x">The horizontal origin.</param>
    /// <param name="width">The viewport width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.NaN, 1D)]
    [Arguments(0D, double.PositiveInfinity)]
    public async Task ViewportPreservesNonfiniteRectangles(double x, double width)
    {
        var rectangle = new Rect(x, 0, width, 1);
        var viewport = new Viewport3DVisual();
        viewport.SetValue(Viewport3DVisual.ViewportProperty, rectangle);
        var assigned = viewport.Viewport;
        var assignedLocal = (Rect)viewport.ReadLocalValue(Viewport3DVisual.ViewportProperty)!;

        await Assert.That(assigned).IsEqualTo(rectangle);
        await Assert.That(assignedLocal).IsEqualTo(rectangle);
    }
}
