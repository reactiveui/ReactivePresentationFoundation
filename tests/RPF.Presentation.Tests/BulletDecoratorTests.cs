// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the bullet placement, combined measurement and child layout of the bullet decorator.</summary>
public sealed class BulletDecoratorTests
{
    /// <summary>The width of the bullet probe.</summary>
    private const double BulletWidth = 20;

    /// <summary>The height of the bullet probe.</summary>
    private const double BulletHeight = 10;

    /// <summary>The height of the child probe.</summary>
    private const double ChildHeight = 40;

    /// <summary>The finite width offered during measurement.</summary>
    private const double AvailableWidth = 100;

    /// <summary>The finite height offered during measurement.</summary>
    private const double AvailableHeight = 60;

    /// <summary>The number of visual children when a bullet and a child are present.</summary>
    private const int ExpectedVisualChildCount = 2;

    /// <summary>The bullet decorator is a decorator with no bullet or background by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsDecoratorWithoutBulletByDefault()
    {
        var decorator = new BulletDecorator();
        await Assert.That(decorator is Decorator).IsTrue();
        await Assert.That(decorator.Bullet).IsNull();
        await Assert.That(decorator.Background).IsNull();
    }

    /// <summary>The desired height is the taller of the bullet and child, and the width includes the bullet.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MeasuresBulletBesideChild()
    {
        var decorator = new BulletDecorator
        {
            Bullet = new Border { Width = BulletWidth, Height = BulletHeight },
            Child = new Border { Height = ChildHeight },
        };
        decorator.Measure(new(AvailableWidth, AvailableHeight));
        await Assert.That(decorator.DesiredSize.Height).IsEqualTo(ChildHeight);
        await Assert.That(decorator.DesiredSize.Width).IsGreaterThanOrEqualTo(BulletWidth);
    }

    /// <summary>The bullet keeps its size and the child fills the remaining width.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ArrangesChildInRemainingWidth()
    {
        var bullet = new Border { Width = BulletWidth, Height = BulletHeight };
        var child = new Border { Height = ChildHeight };
        var decorator = new BulletDecorator { Bullet = bullet, Child = child };
        decorator.Measure(new(AvailableWidth, AvailableHeight));
        decorator.Arrange(new(0, 0, AvailableWidth, ChildHeight));
        await Assert.That(bullet.RenderSize.Width).IsEqualTo(BulletWidth);
        await Assert.That(child.RenderSize.Width).IsEqualTo(AvailableWidth - BulletWidth);
    }

    /// <summary>The bullet is exposed as a visual child ahead of the child content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExposesBulletAsFirstVisualChild()
    {
        var bullet = new Border { Width = BulletWidth, Height = BulletHeight };
        var decorator = new BulletDecorator { Bullet = bullet, Child = new Border() };
        await Assert.That(decorator.VisualChildren.Count).IsEqualTo(ExpectedVisualChildCount);
        await Assert.That(decorator.VisualChildren[0]).IsSameReferenceAs(bullet);
    }
}
