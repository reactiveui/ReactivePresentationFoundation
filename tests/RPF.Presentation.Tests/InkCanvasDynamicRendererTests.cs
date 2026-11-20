// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input.StylusPlugIns;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that an ink canvas hosts its dynamic renderer: it draws the wet ink of a stylus above the strokes and hands it over when the stroke is added.</summary>
[NotInParallel]
public sealed class InkCanvasDynamicRendererTests
{
    /// <summary>The horizontal position of the start of a stroke.</summary>
    private const double StartX = 20;

    /// <summary>The vertical position of a stroke.</summary>
    private const double Level = 30;

    /// <summary>The distance between two reports.</summary>
    private const double Step = 20;

    /// <summary>The number of visual children of the presenter while the renderer is attached: the child and the ink of the renderer.</summary>
    private const int AttachedChildren = 2;

    /// <summary>The canvas keeps its dynamic renderer among its stylus plug-ins, enabled while it collects ink, and shows its root visual above the strokes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheRendererIsAPlugInThatIsAttachedWhileInkIsCollected()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var renderer = host.Canvas.Renderer!;
            var inPlugIns = host.Canvas.PlugIns.Contains(renderer);
            var enabled = renderer.Enabled;
            var attached = VisualTreeHelper.GetChildrenCount(host.Canvas.Presenter);
            var shared = ReferenceEquals(renderer.DrawingAttributes, host.Canvas.DefaultDrawingAttributes);
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            var enabledInSelect = renderer.Enabled;
            var attachedInSelect = VisualTreeHelper.GetChildrenCount(host.Canvas.Presenter);
            host.Canvas.EditingMode = InkCanvasEditingMode.GestureOnly;
            return (inPlugIns, enabled, attached, shared, enabledInSelect, attachedInSelect, enabledInGesture: renderer.Enabled);
        });
        await Assert.That(result.inPlugIns).IsTrue();
        await Assert.That(result.enabled).IsTrue();
        await Assert.That(result.attached).IsEqualTo(AttachedChildren);
        await Assert.That(result.shared).IsTrue();
        await Assert.That(result.enabledInSelect).IsFalse();
        await Assert.That(result.attachedInSelect).IsEqualTo(1);
        await Assert.That(result.enabledInGesture).IsTrue();
    }

    /// <summary>The wet ink appears while the pen is down and is gone when the stroke is in the collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WetInkIsReplacedByTheStrokeWhenThePenLifts()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var renderer = host.Canvas.Renderer!;
            var raw = (ContainerVisual)((ContainerVisual)renderer.RootVisual).Children[0];
            host.Pen(HostPointerAction.ProximityIn, StartX, Level);
            host.Pen(HostPointerAction.Down, StartX, Level);
            host.Pen(HostPointerAction.Move, StartX + Step, Level);
            var wetWhileDown = raw.Children.Count;
            var strokesWhileDown = host.Strokes.Count;
            host.Pen(HostPointerAction.Up, StartX + Step, Level);
            return (wetWhileDown, strokesWhileDown, wetAfter: raw.Children.Count, strokesAfter: host.Strokes.Count);
        });
        await Assert.That(result.wetWhileDown).IsEqualTo(1);
        await Assert.That(result.strokesWhileDown).IsEqualTo(0);
        await Assert.That(result.wetAfter).IsEqualTo(0);
        await Assert.That(result.strokesAfter).IsEqualTo(1);
    }

    /// <summary>The eraser end of the pen leaves the renderer switched off, so it draws no ink.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheInvertedPenDrawsNoWetInk()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var renderer = host.Canvas.Renderer!;
            var raw = (ContainerVisual)((ContainerVisual)renderer.RootVisual).Children[0];
            host.Pen(HostPointerAction.ProximityIn, StartX, Level, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            var enabledInverted = renderer.Enabled;
            host.Pen(HostPointerAction.Down, StartX, Level, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            host.Pen(HostPointerAction.Move, StartX + Step, Level, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            var wet = raw.Children.Count;
            host.Pen(HostPointerAction.Up, StartX + Step, Level, InkCanvasPenHarness.DefaultPressure, HostPenState.Inverted);
            host.Pen(HostPointerAction.ProximityOut, StartX + Step, Level);
            return (enabledInverted, wet, enabledAfter: renderer.Enabled);
        });
        await Assert.That(result.enabledInverted).IsFalse();
        await Assert.That(result.wet).IsEqualTo(0);
        await Assert.That(result.enabledAfter).IsTrue();
    }

    /// <summary>Replacing the renderer takes the old one out of the plug-ins, puts the new one in its place and shares the drawing attributes; null removes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingTheRendererKeepsItsPlace()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var original = host.Canvas.Renderer!;
            var other = new Probe();
            host.Canvas.PlugIns.Add(other);
            var probeAdded = other.WasAdded;
            var replacement = new DynamicRenderer();
            host.Canvas.Renderer = replacement;
            var index = host.Canvas.PlugIns.IndexOf(replacement);
            var originalLeft = !host.Canvas.PlugIns.Contains(original);
            var shared = ReferenceEquals(replacement.DrawingAttributes, host.Canvas.DefaultDrawingAttributes);
            var attached = VisualTreeHelper.GetChildrenCount(host.Canvas.Presenter);
            host.Canvas.Renderer = null;
            return (probeAdded, index, originalLeft, shared, attached, plugIns: host.Canvas.PlugIns.Count, renderer: host.Canvas.Renderer);
        });
        await Assert.That(result.probeAdded).IsTrue();
        await Assert.That(result.index).IsEqualTo(0);
        await Assert.That(result.originalLeft).IsTrue();
        await Assert.That(result.shared).IsTrue();
        await Assert.That(result.attached).IsEqualTo(AttachedChildren);
        await Assert.That(result.plugIns).IsEqualTo(1);
        await Assert.That(result.renderer).IsNull();
    }

    /// <summary>Replacing the default drawing attributes gives the renderer the new attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingTheDefaultDrawingAttributesReachesTheRenderer()
    {
        var shared = InkCanvasPenHarness.Run(static host =>
        {
            var replacement = new DrawingAttributes();
            host.Canvas.DefaultDrawingAttributes = replacement;
            return ReferenceEquals(host.Canvas.Renderer!.DrawingAttributes, replacement);
        });
        await Assert.That(shared).IsTrue();
    }

    /// <summary>A plug-in that only occupies a place in the plug-ins.</summary>
    private sealed class Probe : StylusPlugIn
    {
        /// <summary>Gets a value indicating whether the plug-in was added to a collection.</summary>
        internal bool WasAdded { get; private set; }

        /// <inheritdoc />
        protected override void OnAdded() => WasAdded = true;
    }
}
