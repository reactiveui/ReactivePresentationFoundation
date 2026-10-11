// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the <c>Opened</c> and <c>Closed</c> events of <see cref="ToolTip"/> and <see cref="ContextMenu"/> bubble but do not reach the element that owns them, as in WPF.</summary>
[NotInParallel]
public sealed class PopupControlOpenedClosedRoutingTests
{
    /// <summary>The extent of the placement target.</summary>
    private const double TargetExtent = 20;

    /// <summary>The extent of the window.</summary>
    private const double OwnerExtent = 100;

    /// <summary>The number of events a popup control sees when it opens and closes.</summary>
    private const int OpenedAndClosed = 2;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions for popup layout.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies the events are registered as bubbling events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventsAreRegisteredAsBubbling()
    {
        await Assert.That(ToolTip.OpenedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
        await Assert.That(ToolTip.ClosedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
        await Assert.That(ContextMenu.OpenedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
        await Assert.That(ContextMenu.ClosedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
    }

    /// <summary>Verifies the tooltip and its content see the events, and the target and the window do not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToolTipEventsStayInTheToolTip()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var counts = new Counts();
            var content = new Border();
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var window = new Window { Width = OwnerExtent, Height = OwnerExtent, Content = target };
            window.Show();
            var tip = new ToolTip { PlacementTarget = target, Placement = PlacementMode.Bottom, Content = content };
            counts.Watch(tip, content, target, window, ToolTip.OpenedEvent, ToolTip.ClosedEvent);
            tip.IsOpen = true;
            tip.IsOpen = false;
            window.Close();
            return counts;
        });

        await Assert.That(result.Own).IsEqualTo(OpenedAndClosed);
        await Assert.That(result.Child).IsEqualTo(0);
        await Assert.That(result.Target).IsEqualTo(0);
        await Assert.That(result.Window).IsEqualTo(0);
    }

    /// <summary>Verifies the context menu sees the events, and the target and the window do not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextMenuEventsStayInTheContextMenu()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var counts = new Counts();
            var content = new MenuItem();
            var target = new Border { Width = TargetExtent, Height = TargetExtent };
            var window = new Window { Width = OwnerExtent, Height = OwnerExtent, Content = target };
            window.Show();
            var menu = new ContextMenu { PlacementTarget = target, Placement = PlacementMode.Bottom };
            menu.ItemsSource = new[] { content };
            target.ContextMenu = menu;
            counts.Watch(menu, content, target, window, ContextMenu.OpenedEvent, ContextMenu.ClosedEvent);
            menu.IsOpen = true;
            menu.IsOpen = false;
            window.Close();
            return counts;
        });

        await Assert.That(result.Own).IsEqualTo(OpenedAndClosed);
        await Assert.That(result.Target).IsEqualTo(0);
        await Assert.That(result.Window).IsEqualTo(0);
    }

    /// <summary>Counts the events seen at the levels of a route.</summary>
    private sealed class Counts
    {
        /// <summary>Gets the events the popup control itself saw.</summary>
        internal int Own { get; private set; }

        /// <summary>Gets the events its content saw.</summary>
        internal int Child { get; private set; }

        /// <summary>Gets the events the owner saw.</summary>
        internal int Target { get; private set; }

        /// <summary>Gets the events the window saw.</summary>
        internal int Window { get; private set; }

        /// <summary>Counts the opened and closed events at each level.</summary>
        /// <param name="own">The popup control.</param>
        /// <param name="child">The content of the popup control.</param>
        /// <param name="target">The owner.</param>
        /// <param name="window">The window.</param>
        /// <param name="opened">The opened event.</param>
        /// <param name="closed">The closed event.</param>
        internal void Watch(UIElement own, UIElement child, UIElement target, UIElement window, RoutedEvent opened, RoutedEvent closed)
        {
            foreach (var routed in new[] { opened, closed })
            {
                own.AddHandler(routed, new RoutedEventHandler((_, _) => Own++));
                child.AddHandler(routed, new RoutedEventHandler((_, _) => Child++));
                target.AddHandler(routed, new RoutedEventHandler((_, _) => Target++));
                window.AddHandler(routed, new RoutedEventHandler((_, _) => Window++));
            }
        }
    }
}
