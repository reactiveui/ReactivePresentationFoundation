// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the public contract and the style lifecycle of <see cref="EventTrigger"/>.</summary>
[NotInParallel]
public sealed class EventTriggerTests
{
    /// <summary>The name of the element field that holds route observers.</summary>
    private const string RouteObserversField = "_routeObservers";

    /// <summary>The element-local position used by the pointer press.</summary>
    private static readonly Point PressPosition = new(1, 1);

    /// <summary>A new trigger has no event, source name or actions.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewTriggerHasNoEventSourceOrActions()
    {
        var trigger = new EventTrigger();

        await Assert.That(trigger.RoutedEvent).IsNull();
        await Assert.That(trigger.SourceName).IsNull();
        await Assert.That(trigger.Actions.Count).IsEqualTo(0);
        await Assert.That(trigger.ShouldSerializeActions()).IsFalse();
    }

    /// <summary>The routed event constructor stores the event.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorStoresTheRoutedEvent()
    {
        var trigger = new EventTrigger(Mouse.MouseDownEvent);

        await Assert.That(trigger.RoutedEvent).IsSameReferenceAs(Mouse.MouseDownEvent);
    }

    /// <summary>The source name is stored for named sources.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SourceNameIsStored()
    {
        var trigger = new EventTrigger { SourceName = "source" };

        await Assert.That(trigger.SourceName).IsEqualTo("source");
    }

    /// <summary>A style whose event trigger has no routed event is rejected when it is applied.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TriggerWithoutRoutedEventIsRejected()
    {
        var style = new Style(typeof(Border));
        style.Triggers.Add(new EventTrigger());
        var element = new Border();

        await Assert.That(() => element.Style = style).Throws<InvalidOperationException>();
    }

    /// <summary>Applying a style observes the routed event on the element, and removing the style releases it.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AppliedStyleObservesTheRoutedEventUntilRemoved()
    {
        var style = new Style(typeof(Border));
        style.Triggers.Add(new EventTrigger(Mouse.MouseDownEvent));
        var element = new Border { Style = style };

        await Assert.That(ObserverCount(element)).IsEqualTo(1);

        element.Style = null;
        await Assert.That(ObserverCount(element)).IsEqualTo(0);
    }

    /// <summary>Raising the observed event on the element runs the (empty) action list without failing.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ObservedEventRunsWithoutActions()
    {
        var style = new Style(typeof(Border));
        style.Triggers.Add(new EventTrigger(Mouse.MouseDownEvent));
        var element = new Border { Style = style };

        element.DispatchPointerPressed(PressPosition);

        await Assert.That(ObserverCount(element)).IsEqualTo(1);
    }

    /// <summary>Counts the route observers registered on an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The number of observers, or zero when none are registered.</returns>
    private static int ObserverCount(UIElement element)
    {
        var field = typeof(UIElement).GetField(RouteObserversField, BindingFlags.NonPublic | BindingFlags.Instance)!;
        return field.GetValue(element) is ICollection observers ? observers.Count : 0;
    }
}
