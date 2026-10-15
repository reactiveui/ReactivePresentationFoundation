// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks geometry values copied through real dependency-property wrappers.</summary>
public sealed class MutableGeometryValueTests
{
    /// <summary>The initial component value.</summary>
    private const double Initial = 2;

    /// <summary>The edited component value.</summary>
    private const double Changed = 7;

    /// <summary>Editing a copied padding value changes the owner only after explicit assignment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaddingCopyDoesNotMutateStoredDependencyValue()
    {
        var border = new Border { Padding = new(Initial) };
        var stored = border.GetValue(Border.PaddingProperty);
        var padding = border.Padding;
        padding.Left = Changed;
        await Assert.That(border.Padding).IsEqualTo(new(Initial));
        await Assert.That((Thickness)stored!).IsEqualTo(new(Initial));
        border.Padding = padding;
        padding.Right = Changed;
        await Assert.That(border.Padding).IsEqualTo(new(Changed, Initial, Initial, Initial));
        await Assert.That((Thickness)stored!).IsEqualTo(new(Initial));
    }

    /// <summary>Editing a copied radius never mutates a previously boxed dependency value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CornerRadiusCopyDoesNotMutateStoredDependencyValue()
    {
        var border = new Border { CornerRadius = new(Initial) };
        var stored = border.GetValue(Border.CornerRadiusProperty);
        var radius = border.CornerRadius;
        radius.TopLeft = Changed;
        await Assert.That(border.CornerRadius).IsEqualTo(new(Initial));
        await Assert.That((CornerRadius)stored!).IsEqualTo(new(Initial));
        border.CornerRadius = radius;
        radius.BottomRight = Changed;
        await Assert.That(border.CornerRadius).IsEqualTo(new(Changed, Initial, Initial, Initial));
        await Assert.That((CornerRadius)stored!).IsEqualTo(new(Initial));
    }
}
