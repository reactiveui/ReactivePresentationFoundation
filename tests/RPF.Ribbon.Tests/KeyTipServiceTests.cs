// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the attached properties and the routed events of the key tip service.</summary>
[NotInParallel]
public sealed class KeyTipServiceTests
{
    /// <summary>The key tip of the tests.</summary>
    private const string KeyTip = "F";

    /// <summary>The number of times each event is raised while its handler is attached.</summary>
    private const int RaisedWhileAttached = 1;

    /// <summary>Verifies the attached properties are registered as WPF registers them and keep what is set.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AttachedPropertiesKeepTheirValues()
    {
        var element = new Button();
        var style = new Style(typeof(KeyTipControl));
        var defaultKeyTip = KeyTipService.GetKeyTip(element);
        var defaultIsScope = KeyTipService.GetIsKeyTipScope(element);
        var defaultStyle = KeyTipService.GetKeyTipStyle(element);

        KeyTipService.SetKeyTip(element, KeyTip);
        KeyTipService.SetIsKeyTipScope(element, true);
        KeyTipService.SetKeyTipStyle(element, style);

        await Assert.That(defaultKeyTip).IsNull();
        await Assert.That(defaultIsScope).IsFalse();
        await Assert.That(defaultStyle).IsNull();
        await Assert.That(KeyTipService.GetKeyTip(element)).IsEqualTo(KeyTip);
        await Assert.That(KeyTipService.GetIsKeyTipScope(element)).IsTrue();
        await Assert.That(KeyTipService.GetKeyTipStyle(element)).IsSameReferenceAs(style);
        await Assert.That(KeyTipService.KeyTipProperty.Name).IsEqualTo(nameof(KeyTip));
        await Assert.That(KeyTipService.KeyTipProperty.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(KeyTipService.IsKeyTipScopeProperty.Name).IsEqualTo("IsKeyTipScope");
        await Assert.That(KeyTipService.IsKeyTipScopeProperty.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(KeyTipService.KeyTipStyleProperty.Name).IsEqualTo("KeyTipStyle");
        await Assert.That(KeyTipService.KeyTipStyleProperty.PropertyType).IsEqualTo(typeof(Style));
        await Assert.That(KeyTipService.KeyTipProperty.OwnerType).IsEqualTo(typeof(KeyTipService));
    }

    /// <summary>Verifies the accessors refuse a missing element.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AccessorsRefuseAMissingElement()
    {
        await Assert.That(static () => KeyTipService.GetKeyTip(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyTipService.SetKeyTip(null!, KeyTip)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyTipService.GetIsKeyTipScope(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyTipService.SetIsKeyTipScope(null!, true)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyTipService.GetKeyTipStyle(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyTipService.SetKeyTipStyle(null!, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the routed events have the names, strategies and handler types of WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RoutedEventsAreRegisteredAsInWpf()
    {
        await Assert.That(KeyTipService.ActivatingKeyTipEvent.Name).IsEqualTo("ActivatingKeyTip");
        await Assert.That(KeyTipService.ActivatingKeyTipEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
        await Assert.That(KeyTipService.ActivatingKeyTipEvent.HandlerType).IsEqualTo(typeof(ActivatingKeyTipEventHandler));
        await Assert.That(KeyTipService.PreviewKeyTipAccessedEvent.Name).IsEqualTo("PreviewKeyTipAccessed");
        await Assert.That(KeyTipService.PreviewKeyTipAccessedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Tunnel);
        await Assert.That(KeyTipService.PreviewKeyTipAccessedEvent.HandlerType).IsEqualTo(typeof(KeyTipAccessedEventHandler));
        await Assert.That(KeyTipService.KeyTipAccessedEvent.Name).IsEqualTo("KeyTipAccessed");
        await Assert.That(KeyTipService.KeyTipAccessedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
        await Assert.That(KeyTipService.KeyTipAccessedEvent.HandlerType).IsEqualTo(typeof(KeyTipAccessedEventHandler));
        await Assert.That(KeyTipService.KeyTipAccessedEvent.OwnerType).IsEqualTo(typeof(KeyTipService));
    }

    /// <summary>Verifies the handlers the service adds are called for their events, and no longer once it removed them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HandlersAreAddedAndRemoved()
    {
        var element = new Button();
        var activating = 0;
        var preview = 0;
        var accessed = 0;
        ActivatingKeyTipEventHandler onActivating = (_, _) => activating++;
        KeyTipAccessedEventHandler onPreview = (_, _) => preview++;
        KeyTipAccessedEventHandler onAccessed = (_, _) => accessed++;

        KeyTipService.AddActivatingKeyTipHandler(element, onActivating);
        KeyTipService.AddPreviewKeyTipAccessedHandler(element, onPreview);
        KeyTipService.AddKeyTipAccessedHandler(element, onAccessed);
        RaiseAll(element);
        KeyTipService.RemoveActivatingKeyTipHandler(element, onActivating);
        KeyTipService.RemovePreviewKeyTipAccessedHandler(element, onPreview);
        KeyTipService.RemoveKeyTipAccessedHandler(element, onAccessed);
        RaiseAll(element);

        await Assert.That(activating).IsEqualTo(RaisedWhileAttached);
        await Assert.That(preview).IsEqualTo(RaisedWhileAttached);
        await Assert.That(accessed).IsEqualTo(RaisedWhileAttached);
    }

    /// <summary>Raises the three events of the service on an element.</summary>
    /// <param name="element">The element.</param>
    private static void RaiseAll(Button element)
    {
        element.RaiseEvent(new ActivatingKeyTipEventArgs());
        element.RaiseEvent(new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.PreviewKeyTipAccessedEvent });
        element.RaiseEvent(new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent });
    }
}
