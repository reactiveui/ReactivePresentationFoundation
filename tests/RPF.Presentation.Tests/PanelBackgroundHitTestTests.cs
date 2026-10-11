// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Media;
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a panel takes a point that none of its children takes only where it draws a background, as in WPF.</summary>
public sealed class PanelBackgroundHitTestTests
{
    /// <summary>The size of the grid and of the elements in it.</summary>
    private const double Size = 100;

    /// <summary>The point that is inside every element.</summary>
    private static readonly Point Inside = new(Size / 2, Size / 2);

    /// <summary>A panel with no background that lies over an element does not take the point from it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PanelWithoutBackgroundLetsTheElementBelowTakeThePoint()
    {
        var (root, below) = CreateStack(null);
        await Assert.That(root.InputHitTest(Inside)).IsSameReferenceAs(below);
    }

    /// <summary>A panel with a background that lies over an element takes the point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PanelWithBackgroundTakesThePoint()
    {
        var (root, _) = CreateStack(Brushes.Transparent);
        await Assert.That(root.InputHitTest(Inside)).IsTypeOf<DockPanel>();
    }

    /// <summary>A panel with no background still takes the point of its children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PanelWithoutBackgroundStillHitsItsChildren()
    {
        var child = new Rectangle { Fill = Brushes.Red };
        var panel = new DockPanel { Width = Size, Height = Size };
        _ = panel.Children.Add(child);
        Layout(panel);
        await Assert.That(panel.InputHitTest(Inside)).IsSameReferenceAs(child);
    }

    /// <summary>Creates a grid with a filled rectangle and, over it, a dock panel.</summary>
    /// <param name="background">The background of the dock panel.</param>
    /// <returns>The grid and the rectangle.</returns>
    private static (Grid Root, Rectangle Below) CreateStack(Brush? background)
    {
        var below = new Rectangle { Fill = Brushes.Red };
        var over = new DockPanel { Background = background };
        var root = new Grid { Width = Size, Height = Size };
        _ = root.Children.Add(below);
        _ = root.Children.Add(over);
        Layout(root);
        return (root, below);
    }

    /// <summary>Lays out an element at the size of the test.</summary>
    /// <param name="element">The element.</param>
    private static void Layout(FrameworkElement element)
    {
        element.Measure(new(Size, Size));
        element.Arrange(new(0, 0, Size, Size));
        element.UpdateLayout();
    }
}
#endif
