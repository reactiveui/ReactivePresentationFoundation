// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;
using System.Windows.Input.StylusWisp;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the static stylus surface and the stylus plug-in types.</summary>
[NotInParallel]
public sealed class StylusPlugInTests
{
    /// <summary>The default attached property values are enabled and can be changed per element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedPropertiesDefaultToEnabledAndAcceptChanges()
    {
        var border = new Border();
        await Assert.That(Stylus.GetIsPressAndHoldEnabled(border)).IsTrue();
        await Assert.That(Stylus.GetIsFlicksEnabled(border)).IsTrue();
        await Assert.That(Stylus.GetIsTapFeedbackEnabled(border)).IsTrue();
        await Assert.That(Stylus.GetIsTouchFeedbackEnabled(border)).IsTrue();
        Stylus.SetIsFlicksEnabled(border, false);
        Stylus.SetIsPressAndHoldEnabled(border, false);
        Stylus.SetIsTapFeedbackEnabled(border, false);
        Stylus.SetIsTouchFeedbackEnabled(border, false);
        await Assert.That(Stylus.GetIsFlicksEnabled(border)).IsFalse();
        await Assert.That(Stylus.GetIsPressAndHoldEnabled(border)).IsFalse();
        await Assert.That(Stylus.GetIsTapFeedbackEnabled(border)).IsFalse();
        await Assert.That(Stylus.GetIsTouchFeedbackEnabled(border)).IsFalse();
    }

    /// <summary>Null elements are rejected by the attached property accessors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedPropertyAccessorsRejectNullElements()
    {
        await Assert.That(static () => Stylus.GetIsFlicksEnabled(null)).Throws<ArgumentNullException>();
        await Assert.That(static () => Stylus.SetIsFlicksEnabled(null, true)).Throws<ArgumentNullException>();
    }

    /// <summary>Stylus events use the WPF routing strategies and names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventsUseTheWpfNamesAndRouting()
    {
        await Assert.That(Stylus.PreviewStylusDownEvent.Name).IsEqualTo("PreviewStylusDown");
        await Assert.That(Stylus.PreviewStylusDownEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Tunnel);
        await Assert.That(Stylus.StylusDownEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
        await Assert.That(Stylus.StylusEnterEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Direct);
        await Assert.That(Stylus.StylusSystemGestureEvent.HandlerType).IsEqualTo(typeof(StylusSystemGestureEventHandler));
    }

    /// <summary>Handlers added through the static helpers are removed by the matching helper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlerHelpersAddAndRemoveHandlers()
    {
        var border = new Border();
        StylusEventHandler handler = static (_, _) => { };
        Stylus.AddStylusMoveHandler(border, handler);
        Stylus.RemoveStylusMoveHandler(border, handler);
        await Assert.That(() => Stylus.AddStylusMoveHandler(border, null)).Throws<ArgumentNullException>();
        await Assert.That(() => Stylus.AddStylusMoveHandler(null, handler)).Throws<ArgumentNullException>();
    }

    /// <summary>No stylus device is current and capture follows the mouse.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoStylusDeviceIsCurrent()
    {
        await Assert.That(Stylus.CurrentStylusDevice).IsNull();
        await Assert.That(Stylus.DirectlyOver).IsNull();
        Stylus.Synchronize();
        await Assert.That(Stylus.Captured).IsEqualTo(Mouse.Captured);
    }

    /// <summary>The collection notifies plug-ins when they are added and removed and rejects invalid items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionNotifiesPlugInsAndValidatesItems()
    {
        var element = new PlugInHost();
        var first = new RecordingPlugIn();
        var second = new RecordingPlugIn();
        element.PlugIns.Add(first);
        element.PlugIns.Add(second);
        await Assert.That(first.Element).IsSameReferenceAs(element);
        await Assert.That(first.Added).IsEqualTo(1);
        await Assert.That(first.IsActiveForInput).IsFalse();
        await Assert.That(() => element.PlugIns.Add(first)).Throws<ArgumentException>();
        await Assert.That(() => element.PlugIns.Add(null)).Throws<ArgumentNullException>();
        element.PlugIns.RemoveAt(0);
        await Assert.That(first.Removed).IsEqualTo(1);
        await Assert.That(first.Element).IsNull();
        element.PlugIns.Clear();
        await Assert.That(second.Removed).IsEqualTo(1);
        await Assert.That(element.PlugIns.Count).IsEqualTo(0);
    }

    /// <summary>Replacing a plug-in detaches the original and attaches the replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingAPlugInSwapsOwnership()
    {
        var element = new PlugInHost();
        var original = new RecordingPlugIn();
        var replacement = new RecordingPlugIn();
        element.PlugIns.Add(original);
        element.PlugIns[0] = replacement;
        await Assert.That(original.Removed).IsEqualTo(1);
        await Assert.That(replacement.Added).IsEqualTo(1);
        await Assert.That(replacement.Element).IsSameReferenceAs(element);
    }

    /// <summary>Changing Enabled raises the change notification once and a detached plug-in has no element bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnabledChangesRaiseNotification()
    {
        var plugIn = new RecordingPlugIn();
        await Assert.That(plugIn.Enabled).IsTrue();
        await Assert.That(plugIn.ElementBounds).IsEqualTo(default(Rect));
        plugIn.Enabled = false;
        plugIn.Enabled = false;
        await Assert.That(plugIn.EnabledChanges).IsEqualTo(1);
    }

    /// <summary>The dynamic renderer exposes a stable root visual and validates its attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicRendererExposesRootVisualAndAttributes()
    {
        var renderer = new DynamicRenderer();
        await Assert.That(renderer.RootVisual).IsSameReferenceAs(renderer.RootVisual);
        await Assert.That(renderer.DrawingAttributes).IsNotNull();
        await Assert.That(() => renderer.DrawingAttributes = null).Throws<ArgumentNullException>();
        var replacement = new System.Windows.Ink.DrawingAttributes();
        renderer.DrawingAttributes = replacement;
        await Assert.That(renderer.DrawingAttributes).IsSameReferenceAs(replacement);
        renderer.Reset(null, null);
    }

    /// <summary>The Wisp tablet collection is a tablet collection type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WispCollectionDerivesFromTabletDeviceCollection() =>
        await Assert.That(typeof(WispTabletDeviceCollection).BaseType).IsEqualTo(typeof(TabletDeviceCollection));

    /// <summary>Hosts a plug-in collection for tests.</summary>
    private sealed class PlugInHost : UIElement
    {
        /// <summary>Gets the plug-in collection.</summary>
        public StylusPlugInCollection PlugIns => StylusPlugIns;
    }

    /// <summary>Records plug-in lifecycle callbacks.</summary>
    private sealed class RecordingPlugIn : StylusPlugIn
    {
        /// <summary>Gets the number of additions.</summary>
        public int Added { get; private set; }

        /// <summary>Gets the number of removals.</summary>
        public int Removed { get; private set; }

        /// <summary>Gets the number of enabled changes.</summary>
        public int EnabledChanges { get; private set; }

        /// <inheritdoc />
        protected override void OnAdded() => Added++;

        /// <inheritdoc />
        protected override void OnRemoved() => Removed++;

        /// <inheritdoc />
        protected override void OnEnabledChanged() => EnabledChanges++;
    }
}
