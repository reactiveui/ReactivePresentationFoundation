// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the routed events of the controls are registered with their owner, handler type and strategy, as in WPF.</summary>
public sealed class RoutedEventRegistrationTests
{
    /// <summary>Verifies the events of a menu item are registered for it and take another owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuItemEventsAreRegistered()
    {
        var click = MenuItem.ClickEvent;
        var shared = click.AddOwner(typeof(RoutedEventRegistrationTests));
        var owned = EventManager.GetRoutedEventsForOwner(typeof(MenuItem));

        await Assert.That(click.OwnerType).IsEqualTo(typeof(MenuItem));
        await Assert.That(click.HandlerType).IsEqualTo(typeof(RoutedEventHandler));
        await Assert.That(click.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
        await Assert.That(shared).IsSameReferenceAs(click);
        await Assert.That(owned).Contains(click);
        await Assert.That(owned).Contains(MenuItem.SubmenuOpenedEvent);
        await Assert.That(owned).Contains(MenuItem.SubmenuClosedEvent);
        await Assert.That(owned).Contains(MenuItem.CheckedEvent);
        await Assert.That(owned).Contains(MenuItem.UncheckedEvent);
    }

    /// <summary>Verifies the events with handler types of their own report them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventsReportTheirHandlerTypes()
    {
        await Assert.That(Thumb.DragStartedEvent.HandlerType).IsEqualTo(typeof(DragStartedEventHandler));
        await Assert.That(Thumb.DragDeltaEvent.HandlerType).IsEqualTo(typeof(DragDeltaEventHandler));
        await Assert.That(Thumb.DragCompletedEvent.HandlerType).IsEqualTo(typeof(DragCompletedEventHandler));
        await Assert.That(TextBoxBase.TextChangedEvent.HandlerType).IsEqualTo(typeof(TextChangedEventHandler));
        await Assert.That(TextBoxBase.SelectionChangedEvent.HandlerType).IsEqualTo(typeof(RoutedEventHandler));
        await Assert.That(MediaElement.MediaFailedEvent.HandlerType).IsEqualTo(typeof(EventHandler<ExceptionRoutedEventArgs>));
        await Assert.That(MediaElement.ScriptCommandEvent.HandlerType).IsEqualTo(typeof(EventHandler<MediaScriptCommandRoutedEventArgs>));
    }

    /// <summary>Verifies the events are owned by the type that declares them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventsReportTheirOwners()
    {
        await Assert.That(ToggleButton.CheckedEvent.OwnerType).IsEqualTo(typeof(ToggleButton));
        await Assert.That(ToggleButton.UncheckedEvent.OwnerType).IsEqualTo(typeof(ToggleButton));
        await Assert.That(ToggleButton.IndeterminateEvent.OwnerType).IsEqualTo(typeof(ToggleButton));
        await Assert.That(Expander.ExpandedEvent.OwnerType).IsEqualTo(typeof(Expander));
        await Assert.That(Expander.CollapsedEvent.OwnerType).IsEqualTo(typeof(Expander));
        await Assert.That(PasswordBox.PasswordChangedEvent.OwnerType).IsEqualTo(typeof(PasswordBox));
        await Assert.That(ToolTip.OpenedEvent.OwnerType).IsEqualTo(typeof(ToolTip));
        await Assert.That(ContextMenu.ClosedEvent.OwnerType).IsEqualTo(typeof(ContextMenu));
        await Assert.That(MediaElement.MediaOpenedEvent.OwnerType).IsEqualTo(typeof(MediaElement));
    }
}
