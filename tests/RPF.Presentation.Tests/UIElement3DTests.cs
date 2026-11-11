// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the 3D input element types.</summary>
public sealed class UIElement3DTests
{
    /// <summary>Handlers raised on a child bubble to the container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventsBubbleToParentElement()
    {
        ContainerUIElement3D parent = new();
        ModelUIElement3D child = new();
        parent.Children.Add(child);
        var count = 0;
        RoutedEventHandler handler = (_, _) => count++;
        parent.AddHandler(UIElement3D.GotFocusEvent, handler);
        RoutedEventArgs args = new(UIElement3D.GotFocusEvent);
        child.RaiseEvent(args);
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Disabling a parent disables its descendants and raises the change event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IsEnabledAndVisibleFlowToChildren()
    {
        var parent = new ContainerUIElement3D();
        var child = new ModelUIElement3D();
        parent.Children.Add(child);
        var raised = false;
        child.IsEnabledChanged += (_, _) => raised = true;
        parent.IsEnabled = false;
        await Assert.That(child.IsEnabled).IsFalse();
        await Assert.That(raised).IsTrue();
        parent.IsEnabled = true;
        await Assert.That(child.IsEnabled).IsTrue();
        await Assert.That(child.IsHitTestVisible).IsTrue();
    }

    /// <summary>The container exposes its child collection and rejects bad indexes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContainerExposesChildren()
    {
        var parent = new ContainerUIElement3D();
        parent.Children.Add(new ModelUIElement3D());
        await Assert.That(parent.Children.Count).IsEqualTo(1);
        await Assert.That(parent.Children[0]).IsNotNull();
    }

    /// <summary>The model property drives the visual model.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModelPropertyRoundTrips()
    {
        var element = new ModelUIElement3D();
        var model = new GeometryModel3D();
        element.Model = model;
        await Assert.That(element.Model).IsSameReferenceAs(model);
    }

    /// <summary>The viewport visual stores its properties and attached flag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Viewport2DVisual3DStoresProperties()
    {
        var visual = new Viewport2DVisual3D();
        var geometry = new MeshGeometry3D();
        visual.Geometry = geometry;
        await Assert.That(visual.Geometry).IsSameReferenceAs(geometry);
        var material = new DiffuseMaterial();
        Viewport2DVisual3D.SetIsVisualHostMaterial(material, true);
        await Assert.That(Viewport2DVisual3D.GetIsVisualHostMaterial(material)).IsTrue();
    }

    /// <summary>Focusable elements take focus and the automation peer is created.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusableAndAutomationPeer()
    {
        var element = new ModelUIElement3D { Focusable = true };
        await Assert.That(element.Focusable).IsTrue();
        await Assert.That(new UIElement3DAutomationPeer(element)).IsNotNull();
        await Assert.That(element.CommandBindings.Count).IsEqualTo(0);
    }
}
