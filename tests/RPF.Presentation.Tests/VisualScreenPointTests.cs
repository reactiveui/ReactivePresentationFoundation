// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="Visual.PointToScreen"/> and <see cref="Visual.PointFromScreen"/> include the position of the window that shows the visual.</summary>
[NotInParallel]
public sealed class VisualScreenPointTests
{
    /// <summary>The horizontal screen position of the client area of the window.</summary>
    private const double WindowX = 100;

    /// <summary>The vertical screen position of the client area of the window.</summary>
    private const double WindowY = 50;

    /// <summary>The horizontal offset of the element in the window.</summary>
    private const double ElementX = 7;

    /// <summary>The vertical offset of the element in the window.</summary>
    private const double ElementY = 9;

    /// <summary>The extent of the element.</summary>
    private const double Extent = 20;

    /// <summary>The horizontal coordinate of the probe point.</summary>
    private const double ProbeX = 1;

    /// <summary>The vertical coordinate of the probe point.</summary>
    private const double ProbeY = 2;

    /// <summary>Verifies a point of an element in a window is moved by the position of the window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointToScreenIncludesThePositionOfTheWindow()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var element = new Border { Width = Extent, Height = Extent };
            var canvas = new Canvas();
            Canvas.SetLeft(element, ElementX);
            Canvas.SetTop(element, ElementY);
            _ = canvas.Children.Add(element);
            var window = new Window { Width = Extent * Extent, Height = Extent * Extent, Content = canvas };
            window.Show();
            factory.Hosts[0].ClientOrigin = new(WindowX, WindowY);
            var probe = new Point(ProbeX, ProbeY);
            var screen = element.PointToScreen(probe);
            var back = element.PointFromScreen(screen);
            window.Close();
            return (screen, back);
        });

        await Assert.That(result.screen).IsEqualTo(new(WindowX + ElementX + ProbeX, WindowY + ElementY + ProbeY));
        await Assert.That(result.back).IsEqualTo(new(ProbeX, ProbeY));
    }

    /// <summary>Verifies a point of an element in an open popup is moved by the position of the popup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointToScreenIncludesThePositionOfThePopup()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var target = new Border { Width = Extent, Height = Extent };
            var window = new Window { Width = Extent * Extent, Height = Extent * Extent, Content = target };
            window.Show();
            factory.Hosts[0].ClientOrigin = new(WindowX, WindowY);
            var child = new Border { Width = Extent, Height = Extent };
            var popup = new Popup { PlacementTarget = target, Child = child, IsOpen = true };
            var bounds = factory.Hosts[1].PopupBounds;
            var screen = child.PointToScreen(new(ProbeX, ProbeY));
            var back = child.PointFromScreen(screen);
            popup.IsOpen = false;
            window.Close();
            return (bounds, screen, back);
        });

        await Assert.That(result.bounds.IsEmpty).IsFalse();
        await Assert.That(result.screen).IsEqualTo(new(result.bounds.X + ProbeX, result.bounds.Y + ProbeY));
        await Assert.That(result.back).IsEqualTo(new(ProbeX, ProbeY));
    }

    /// <summary>Verifies a visual that no window shows keeps coordinates relative to its root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointToScreenWithoutAWindowIsRelativeToTheRoot()
    {
        var element = new Border { Width = Extent, Height = Extent };

        await Assert.That(element.PointToScreen(new(ProbeX, ProbeY))).IsEqualTo(new(ProbeX, ProbeY));
    }
}
