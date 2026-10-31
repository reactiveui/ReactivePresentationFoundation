// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies event setter construction, sealing and style-driven handler attachment.</summary>
public sealed class EventSetterTests
{
    /// <summary>The routed event handled by the probes.</summary>
    private static readonly RoutedEvent ProbeEvent = EventManager.RegisterRoutedEvent(
        "EventSetterProbe",
        RoutingStrategy.Direct,
        typeof(RoutedEventHandler),
        typeof(EventSetterTests));

    /// <summary>A routed event with a different handler type for mismatch checks.</summary>
    private static readonly RoutedEvent MismatchEvent = EventManager.RegisterRoutedEvent(
        "EventSetterMismatchProbe",
        RoutingStrategy.Direct,
        typeof(EventHandler),
        typeof(EventSetterTests));

    /// <summary>Default and constructed values match the WPF event setter contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndConstructorValuesMatchWpf()
    {
        var empty = new EventSetter();
        await Assert.That(empty.Event).IsNull();
        await Assert.That(empty.Handler).IsNull();
        await Assert.That(empty.HandledEventsToo).IsFalse();
        await Assert.That(empty.IsSealed).IsFalse();
        RoutedEventHandler handler = static (_, _) => { };
        var setter = new EventSetter(ProbeEvent, handler);
        await Assert.That(setter.Event).IsSameReferenceAs(ProbeEvent);
        await Assert.That(setter.Handler).IsSameReferenceAs(handler);
        await Assert.That(setter.HandledEventsToo).IsFalse();
    }

    /// <summary>Constructor arguments are rejected when null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorRejectsNullArguments()
    {
        RoutedEventHandler handler = static (_, _) => { };
        await Assert.That(() => new EventSetter(null!, handler)).Throws<ArgumentNullException>();
        await Assert.That(static () => new EventSetter(ProbeEvent, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Sealing rejects a handler whose type does not match the routed event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealRejectsHandlerForAnotherEventType()
    {
        var style = new Style(typeof(Border));
        style.Setters.Add(new EventSetter(MismatchEvent, new RoutedEventHandler(static (_, _) => { })));
        await Assert.That(() => style.Seal()).Throws<ArgumentException>();
    }

    /// <summary>Sealing rejects a setter that has no routed event or handler.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealRejectsMissingEventOrHandler()
    {
        var missingEvent = new Style(typeof(Border));
        missingEvent.Setters.Add(new EventSetter());
        await Assert.That(() => missingEvent.Seal()).Throws<ArgumentException>();
        var missingHandler = new Style(typeof(Border));
        missingHandler.Setters.Add(new EventSetter { Event = ProbeEvent });
        await Assert.That(() => missingHandler.Seal()).Throws<ArgumentException>();
    }

    /// <summary>A sealed event setter rejects further changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealedSetterRejectsChanges()
    {
        RoutedEventHandler handler = static (_, _) => { };
        RoutedEventHandler replacement = static (_, _) => { };
        var setter = new EventSetter(ProbeEvent, handler);
        var style = new Style(typeof(Border));
        style.Setters.Add(setter);
        style.Seal();
        await Assert.That(setter.IsSealed).IsTrue();
        await Assert.That(() => setter.HandledEventsToo = true).Throws<InvalidOperationException>();
        await Assert.That(() => setter.Event = ProbeEvent).Throws<InvalidOperationException>();
        await Assert.That(() => setter.Handler = replacement).Throws<InvalidOperationException>();
    }

    /// <summary>An applied style attaches its handler and detaches it when the style is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AppliedStyleAttachesAndDetachesHandler()
    {
        var calls = new List<object>();
        var style = new Style(typeof(Border));
        style.Setters.Add(new EventSetter(ProbeEvent, new RoutedEventHandler((sender, _) => calls.Add(sender))));
        var border = new Border { Style = style };
        border.RaiseEvent(new(ProbeEvent));
        await Assert.That(calls.Count).IsEqualTo(1);
        await Assert.That(calls[0]).IsSameReferenceAs(border);
        border.Style = null;
        border.RaiseEvent(new(ProbeEvent));
        await Assert.That(calls.Count).IsEqualTo(1);
    }

    /// <summary>Handlers from a base style are attached to an element using a derived style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BasedOnStyleAttachesInheritedHandler()
    {
        var calls = new List<object>();
        var baseStyle = new Style(typeof(Border));
        baseStyle.Setters.Add(new EventSetter(ProbeEvent, new RoutedEventHandler((sender, _) => calls.Add(sender))));
        var derived = new Style(typeof(Border)) { BasedOn = baseStyle };
        var border = new Border { Style = derived };
        border.RaiseEvent(new(ProbeEvent));
        await Assert.That(calls.Count).IsEqualTo(1);
        await Assert.That(calls[0]).IsSameReferenceAs(border);
    }

    /// <summary>Handled events reach the handler only when the setter requests them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledEventsTooDeliversHandledEvents()
    {
        var ordinary = new List<object>();
        var handledToo = new List<object>();
        var style = new Style(typeof(Border));
        style.Setters.Add(new EventSetter(ProbeEvent, new RoutedEventHandler((sender, _) => ordinary.Add(sender))));
        style.Setters.Add(new EventSetter(ProbeEvent, new RoutedEventHandler((sender, _) => handledToo.Add(sender)))
        {
            HandledEventsToo = true,
        });
        var border = new Border { Style = style };
        border.RaiseEvent(new(ProbeEvent) { Handled = true });
        await Assert.That(ordinary.Count).IsEqualTo(0);
        await Assert.That(handledToo.Count).IsEqualTo(1);
    }
}
