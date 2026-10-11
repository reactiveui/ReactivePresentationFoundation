// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF trigger collection's published sealed state.</summary>
public sealed class TriggerCollectionIsSealedParityTests
{
    /// <summary>The getter is a public, nonvirtual, get-only Boolean instance property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IsSealedHasWpfPropertyShape()
    {
        var property = typeof(TriggerCollection).GetProperty(
            nameof(TriggerCollection.IsSealed),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var getter = property.GetMethod!;
        await Assert.That(property.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(getter.IsPublic).IsTrue();
        await Assert.That(getter.IsStatic).IsFalse();
        await Assert.That(getter.IsVirtual).IsFalse();
        await Assert.That(property.SetMethod).IsNull();
    }

    /// <summary>Style sealing changes an existing collection and seals a lazily created one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleSealingPublishesCollectionState()
    {
        var style = new Style(typeof(FrameworkElement));
        var triggers = style.Triggers;
        var before = triggers.IsSealed;
        style.Seal();
        var after = triggers.IsSealed;
        var failure = CaptureFailure(() => triggers.Add(new Trigger()));
        var lazy = new Style(typeof(FrameworkElement));
        lazy.Seal();
        var lazyState = lazy.Triggers.IsSealed;

        await Assert.That(before).IsFalse();
        await Assert.That(after).IsTrue();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(lazyState).IsTrue();
    }

    /// <summary>Template trigger collections follow the same state including late creation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateSealingPublishesCollectionState()
    {
        var template = new ControlTemplate(typeof(Control));
        var triggers = template.Triggers;
        var before = triggers.IsSealed;
        template.Seal();
        var after = triggers.IsSealed;
        var failure = CaptureFailure(triggers.Clear);
        var lazy = new ControlTemplate(typeof(Control));
        lazy.Seal();
        var lazyState = lazy.Triggers.IsSealed;

        await Assert.That(before).IsFalse();
        await Assert.That(after).IsTrue();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(lazyState).IsTrue();
    }

    /// <summary>The collection remains sealed when later style validation fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedStyleValidationRetainsSealedCollectionState()
    {
        const double width = 42;
        var setter = new Setter(FrameworkElement.WidthProperty, width, "templatePart");
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = width };
        trigger.Setters.Add(setter);
        var style = new Style(typeof(FrameworkElement));
        var triggers = style.Triggers;
        triggers.Add(trigger);
        var failure = CaptureFailure(style.Seal);
        var styleSealed = style.IsSealed;
        var collectionSealed = triggers.IsSealed;
        var mutationFailure = CaptureFailure(triggers.Clear);

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(styleSealed).IsFalse();
        await Assert.That(collectionSealed).IsTrue();
        await Assert.That(mutationFailure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Sequential foreign-thread reads have no owner dispatcher verification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadCanReadBeforeAndAfterSealing()
    {
        var style = new Style(typeof(FrameworkElement));
        var triggers = style.Triggers;
        var before = ReadOnForeignThread(triggers);
        style.Seal();
        var after = ReadOnForeignThread(triggers);

        await Assert.That(before.Failure).IsNull();
        await Assert.That(before.Value).IsFalse();
        await Assert.That(after.Failure).IsNull();
        await Assert.That(after.Value).IsTrue();
    }

    /// <summary>Captures an action failure without changing thread between operations.</summary>
    /// <param name="action">The action under test.</param>
    /// <returns>The thrown exception, if any.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Reads the collection on a separate thread and waits for it to finish.</summary>
    /// <param name="collection">The collection under test.</param>
    /// <returns>The value or exception observed by that thread.</returns>
    private static (bool Value, Exception? Failure) ReadOnForeignThread(TriggerCollection collection)
    {
        var value = false;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                value = collection.IsSealed;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        return (value, failure);
    }
}
