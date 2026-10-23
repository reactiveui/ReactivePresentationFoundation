// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks canonical routed-event metadata for framework lifetime notifications.</summary>
public sealed class FrameworkElementLifecycleRoutedEventTests
{
    /// <summary>The canonical Loaded event name.</summary>
    private const string LoadedName = "Loaded";

    /// <summary>The canonical Unloaded event name.</summary>
    private const string UnloadedName = "Unloaded";

    /// <summary>Registers stable, typed identifiers under the framework element owner.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LifetimeEventsExposeRegisteredFrameworkElementMetadata()
    {
        var loadedEvent = FrameworkElement.LoadedEvent;
        var unloadedEvent = FrameworkElement.UnloadedEvent;
        var registeredEvents = EventManager.GetRoutedEventsForOwner(typeof(FrameworkElement));
        var loadedFound = false;
        var unloadedFound = false;
        foreach (var routedEvent in registeredEvents)
        {
            if (ReferenceEquals(routedEvent, loadedEvent))
            {
                loadedFound = true;
            }

            if (ReferenceEquals(routedEvent, unloadedEvent))
            {
                unloadedFound = true;
            }
        }

        await Assert.That(loadedFound).IsTrue();
        await Assert.That(unloadedFound).IsTrue();
        await Assert.That(FrameworkElement.LoadedEvent.Name).IsEqualTo(LoadedName);
        await Assert.That(FrameworkElement.LoadedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Direct);
        await Assert.That(FrameworkElement.LoadedEvent.HandlerType).IsEqualTo(typeof(RoutedEventHandler));
        await Assert.That(FrameworkElement.LoadedEvent.OwnerType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(FrameworkElement.UnloadedEvent.Name).IsEqualTo(UnloadedName);
        await Assert.That(FrameworkElement.UnloadedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Direct);
        await Assert.That(FrameworkElement.UnloadedEvent.HandlerType).IsEqualTo(typeof(RoutedEventHandler));
        await Assert.That(FrameworkElement.UnloadedEvent.OwnerType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(typeof(FrameworkElement).GetEvent(LoadedName)?.EventHandlerType).IsEqualTo(typeof(RoutedEventHandler));
        await Assert.That(typeof(FrameworkElement).GetEvent(UnloadedName)?.EventHandlerType).IsEqualTo(typeof(RoutedEventHandler));
        await Assert.That(EventManager.GetRoutedEventsForOwner(typeof(FrameworkElement))).IsNotNull();
    }

    /// <summary>Keeps static registration stable and preserves direct handler delivery.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LifetimeEventsRemainStableAndHonorHandledEventsToo()
    {
        var loadedEvent = FrameworkElement.LoadedEvent;
        var unloadedEvent = FrameworkElement.UnloadedEvent;
        var element = new FrameworkElement();
        var normalCount = 0;
        var handledCount = 0;
        List<RoutedEventArgs> observed = [];
        RoutedEventHandler normal = (_, args) =>
        {
            normalCount++;
            args.Handled = true;
        };
        RoutedEventHandler handled = (_, args) =>
        {
            handledCount++;
            observed.Add(args);
        };
        element.AddHandler(loadedEvent, normal);
        element.AddHandler(loadedEvent, handled, true);
        element.RaiseEvent(new(loadedEvent, element));

        await Assert.That(ReferenceEquals(loadedEvent, FrameworkElement.LoadedEvent)).IsTrue();
        await Assert.That(ReferenceEquals(unloadedEvent, FrameworkElement.UnloadedEvent)).IsTrue();
        await Assert.That(normalCount).IsEqualTo(1);
        await Assert.That(handledCount).IsEqualTo(1);
        await Assert.That(observed[0].RoutedEvent).IsEqualTo(loadedEvent);
        await Assert.That(observed[0].Source).IsEqualTo(element);
        await Assert.That(observed[0].Handled).IsTrue();
    }

    /// <summary>Preserves the reference assembly's oblivious field annotations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LifetimeEventFieldsRetainObliviousMetadata()
    {
        var context = new NullabilityInfoContext();
        var loaded = typeof(FrameworkElement).GetField(nameof(FrameworkElement.LoadedEvent))!;
        var unloaded = typeof(FrameworkElement).GetField(nameof(FrameworkElement.UnloadedEvent))!;
        await Assert.That(context.Create(loaded).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(unloaded).ReadState).IsEqualTo(NullabilityState.Unknown);
    }
}
