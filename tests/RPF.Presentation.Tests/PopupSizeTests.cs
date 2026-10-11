// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the size properties of a popup constrain how its child is measured and arranged, as in WPF.</summary>
[NotInParallel]
public sealed class PopupSizeTests
{
    /// <summary>The target extent.</summary>
    private const double TargetExtent = 20;

    /// <summary>The requested popup width.</summary>
    private const double RequestedWidth = 200;

    /// <summary>The requested popup height.</summary>
    private const double RequestedHeight = 120;

    /// <summary>The size of the plain child.</summary>
    private const double ChildExtent = 40;

    /// <summary>The upper bound used for the maximum size checks.</summary>
    private const double MaximumExtent = 90;

    /// <summary>The lower bound used for the minimum size checks.</summary>
    private const double MinimumExtent = 70;

    /// <summary>Verifies Width and Height of the popup size a stretching child and the surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WidthAndHeightSizeTheChildAndTheSurface()
    {
        var result = await Present(static () => new Popup { Width = RequestedWidth, Height = RequestedHeight });
        await Assert.That(result.Child).IsEqualTo(Extent(RequestedWidth, RequestedHeight));
        await Assert.That(result.Surface).IsEqualTo(Extent(RequestedWidth, RequestedHeight));
    }

    /// <summary>Verifies MaxWidth and MaxHeight restrict a larger child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaximumSizeRestrictsTheChild()
    {
        var result = await Present(static () => new Popup { MaxWidth = MaximumExtent, MaxHeight = MaximumExtent }, RequestedWidth);
        await Assert.That(result.Child).IsEqualTo(Extent(MaximumExtent, MaximumExtent));
        await Assert.That(result.Surface).IsEqualTo(Extent(MaximumExtent, MaximumExtent));
    }

    /// <summary>Verifies MinWidth and MinHeight enlarge a smaller child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinimumSizeEnlargesTheChild()
    {
        var result = await Present(static () => new Popup { MinWidth = MinimumExtent, MinHeight = MinimumExtent }, ChildExtent);
        await Assert.That(result.Surface).IsEqualTo(Extent(MinimumExtent, MinimumExtent));
        await Assert.That(result.Child).IsEqualTo(Extent(MinimumExtent, MinimumExtent));
    }

    /// <summary>Verifies a size change of an open popup reaches the child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WidthChangeOfAnOpenPopupResizesTheChild()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Content = target };
            owner.Show();
            var child = new Border { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
            var popup = new Popup { PlacementTarget = target, Child = child, Width = RequestedWidth, Height = RequestedHeight, IsOpen = true };
            popup.Width = MaximumExtent;
            return (child.RenderSize, factory.Hosts[1].PopupBounds.Width);
        });
        await Assert.That(result.RenderSize.Width).IsEqualTo(MaximumExtent);
        await Assert.That(result.Width).IsEqualTo(MaximumExtent);
    }

    /// <summary>Creates a size.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The size.</returns>
    private static Size Extent(double width, double height) => new(width, height);

    /// <summary>Opens a popup around a stretching child and reports the sizes.</summary>
    /// <param name="create">Creates the popup with its size properties.</param>
    /// <param name="childExtent">The extent of the content inside the stretching child, or NaN for an empty child.</param>
    /// <returns>The child's render size and the surface size.</returns>
    private static async Task<(Size Child, Size Surface)> Present(Func<Popup> create, double childExtent = double.NaN) =>
        await PopupTests.OnUiThread(factory =>
        {
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var owner = new Window { Content = target };
            owner.Show();
            var child = new Border { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
            if (!double.IsNaN(childExtent))
            {
                child.Child = new Border { Width = childExtent, Height = childExtent };
            }

            var popup = create();
            popup.PlacementTarget = target;
            popup.Child = child;
            popup.IsOpen = true;
            var bounds = factory.Hosts[1].PopupBounds;
            return (child.RenderSize, new Size(bounds.Width, bounds.Height));
        });
}
