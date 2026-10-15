// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies wheel packet validation and preview ordering.</summary>
[NotInParallel]
public sealed class WindowWheelDispatcherTests
{
    /// <summary>The square test viewport extent.</summary>
    private const int ViewportExtent = 100;

    /// <summary>The pointer coordinate within the arranged child.</summary>
    private const int PointerCoordinate = 10;

    /// <summary>The supported wheel ABI version.</summary>
    private const uint WheelVersion = 1;

    /// <summary>The incompatible wheel ABI version.</summary>
    private const uint InvalidVersion = 2;

    /// <summary>The first unsupported modifier bit.</summary>
    private const uint UnsupportedModifier = 16;

    /// <summary>The downward wheel detent.</summary>
    private const int DownwardDelta = -120;

    /// <summary>The number of independently routed wheel axes.</summary>
    private const int AxisCount = 2;

    /// <summary>Restores global keyboard modifiers.</summary>
    [After(Test)]
    public void AfterTest() => new UIElement().RaiseEvent(new KeyEventArgs(Key.Left) { RoutedEvent = UIElement.KeyUpEvent });

    /// <summary>Preview visits ancestors before the source, then bubbling reverses the order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreviewAndBubbleVisitExpectedOrder()
    {
        var root = new Grid();
        var child = new Border();
        _ = root.Children.Add(child);
        root.Measure(new(ViewportExtent, ViewportExtent));
        root.Arrange(new(0, 0, ViewportExtent, ViewportExtent));
        var order = new List<string>();
        root.PreviewMouseWheel += (_, _) => order.Add("root-preview");
        child.PreviewMouseWheel += (_, _) => order.Add("child-preview");
        child.MouseWheel += (_, _) => order.Add("child-bubble");
        root.MouseWheel += (_, _) => order.Add("root-bubble");
        new WindowInputDispatcher(root).DispatchWheel(new NativeWheelEvent { Version = WheelVersion, X = PointerCoordinate, Y = PointerCoordinate, Vertical = DownwardDelta });
        await Assert.That(string.Join(",", order)).IsEqualTo("root-preview,child-preview,child-bubble,root-bubble");
    }

    /// <summary>Handled preview input prevents source and bubbling callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledPreviewStopsRemainingRoutes()
    {
        var root = new Grid();
        var child = new Border();
        _ = root.Children.Add(child);
        root.Measure(new(ViewportExtent, ViewportExtent));
        root.Arrange(new(0, 0, ViewportExtent, ViewportExtent));
        var count = 0;
        root.PreviewMouseWheel += static (_, args) => args.Handled = true;
        child.MouseWheel += (_, _) => count++;
        new WindowInputDispatcher(root).DispatchWheel(new NativeWheelEvent { Version = WheelVersion, X = PointerCoordinate, Y = PointerCoordinate, Vertical = DownwardDelta });
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Malformed wheel packets are rejected before routing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidWheelPacketsAreRejected()
    {
        var input = new WindowInputDispatcher(new UIElement());
        await Assert.That(() => input.DispatchWheel(new NativeWheelEvent { Version = InvalidVersion })).Throws<InvalidOperationException>();
        await Assert.That(() => input.DispatchWheel(new NativeWheelEvent { Version = WheelVersion, X = float.NaN })).Throws<InvalidOperationException>();
        await Assert.That(() => input.DispatchWheel(new NativeWheelEvent { Version = WheelVersion, Modifiers = UnsupportedModifier })).Throws<InvalidOperationException>();
    }

    /// <summary>Routes both axes independently with their original directions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BothAxesRetainDirection()
    {
        var root = new Border();
        root.Measure(new(ViewportExtent, ViewportExtent));
        root.Arrange(new(0, 0, ViewportExtent, ViewportExtent));
        var axes = new List<bool>();
        var deltas = new List<int>();
        root.MouseWheel += (_, args) =>
        {
            axes.Add(args.IsHorizontal);
            deltas.Add(args.Delta);
        };
        new WindowInputDispatcher(root).DispatchWheel(new NativeWheelEvent
        {
            Version = WheelVersion,
            X = PointerCoordinate,
            Y = PointerCoordinate,
            Horizontal = -DownwardDelta,
            Vertical = DownwardDelta,
        });
        await Assert.That(axes.Count).IsEqualTo(AxisCount);
        await Assert.That(axes[0]).IsFalse();
        await Assert.That(axes[1]).IsTrue();
        await Assert.That(deltas[0]).IsEqualTo(DownwardDelta);
        await Assert.That(deltas[1]).IsEqualTo(-DownwardDelta);
    }

    /// <summary>Ignores packets outside the viewport or over disabled controls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingOrDisabledTargetDoesNotRoute()
    {
        var root = new Border { IsEnabled = false };
        root.Measure(new(ViewportExtent, ViewportExtent));
        root.Arrange(new(0, 0, ViewportExtent, ViewportExtent));
        var routed = 0;
        root.MouseWheel += (_, _) => routed++;
        var dispatcher = new WindowInputDispatcher(root);
        dispatcher.DispatchWheel(new NativeWheelEvent { Version = WheelVersion, X = PointerCoordinate, Y = PointerCoordinate, Vertical = DownwardDelta });
        root.IsEnabled = true;
        dispatcher.DispatchWheel(new NativeWheelEvent { Version = WheelVersion, X = -PointerCoordinate, Y = -PointerCoordinate, Vertical = DownwardDelta });
        await Assert.That(routed).IsEqualTo(0);
    }
}
