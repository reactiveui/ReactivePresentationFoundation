// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Pins SnapsToDevicePixels to dotnet/wpf v11.0.0 UIElement.cs: an element that snaps and draws publishes x and y guidelines at its edges
/// (updatePixelSnappingGuidelines), and changing the property arranges a measured element again (SnapsToDevicePixels_Changed).
/// </summary>
public sealed class SnapsToDevicePixelsTests
{
    /// <summary>The width of the probe.</summary>
    private const double ProbeWidth = 30;

    /// <summary>The height of the probe.</summary>
    private const double ProbeHeight = 20;

    /// <summary>The width of the probe after it grows.</summary>
    private const double GrownWidth = 45;

    /// <summary>The number of guidelines along an axis.</summary>
    private const int GuidelineCount = 2;

    /// <summary>Framework elements inherit snapping, while a local value takes precedence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkElementsInheritSnappingAndHonorLocalValues()
    {
        var child = new Probe();
        var parent = new StackPanel { SnapsToDevicePixels = true };
        _ = parent.Children.Add(child);
        var metadata = (FrameworkPropertyMetadata)UIElement.SnapsToDevicePixelsProperty.GetMetadata(typeof(FrameworkElement));

        await Assert.That(metadata.Inherits).IsTrue();
        await Assert.That(metadata.AffectsArrange).IsTrue();
        await Assert.That(child.SnapsToDevicePixels).IsTrue();
        child.SnapsToDevicePixels = false;
        await Assert.That(child.SnapsToDevicePixels).IsFalse();
        child.ClearValue(UIElement.SnapsToDevicePixelsProperty);
        await Assert.That(child.SnapsToDevicePixels).IsTrue();
        parent.SnapsToDevicePixels = false;
        await Assert.That(child.SnapsToDevicePixels).IsFalse();
        parent.Children.Remove(child);
        var other = new StackPanel { SnapsToDevicePixels = true };
        _ = other.Children.Add(child);
        await Assert.That(child.SnapsToDevicePixels).IsTrue();
    }

    /// <summary>An element that snaps and draws publishes guidelines at zero and at its extent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SnappingElementPublishesGuidelinesAtItsEdges()
    {
        var probe = new Probe { Width = ProbeWidth, Height = ProbeHeight, SnapsToDevicePixels = true };
        Render(probe);

        await Assert.That(probe.XGuidelines).IsNotNull();
        await Assert.That(probe.XGuidelines!.Count).IsEqualTo(GuidelineCount);
        await Assert.That(probe.XGuidelines[0]).IsEqualTo(0);
        await Assert.That(probe.XGuidelines[1]).IsEqualTo(ProbeWidth);
        await Assert.That(probe.YGuidelines![1]).IsEqualTo(ProbeHeight);
    }

    /// <summary>An element that does not snap publishes no guidelines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementWithoutSnappingPublishesNone()
    {
        var probe = new Probe { Width = ProbeWidth, Height = ProbeHeight };
        Render(probe);

        await Assert.That(probe.XGuidelines).IsNull();
        await Assert.That(probe.YGuidelines).IsNull();
    }

    /// <summary>An element that draws nothing publishes no guidelines even when it snaps.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementThatDrawsNothingPublishesNone()
    {
        var probe = new Probe { Width = ProbeWidth, Height = ProbeHeight, SnapsToDevicePixels = true, DrawsContent = false };
        Render(probe);

        await Assert.That(probe.XGuidelines).IsNull();
    }

    /// <summary>The guidelines follow the size of the element and disappear when snapping is turned off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GuidelinesFollowTheSizeAndThePropertyValue()
    {
        var probe = new Probe { Width = ProbeWidth, Height = ProbeHeight, SnapsToDevicePixels = true };
        Render(probe);
        probe.Width = GrownWidth;
        Render(probe);
        await Assert.That(probe.XGuidelines![1]).IsEqualTo(GrownWidth);

        probe.SnapsToDevicePixels = false;
        await Assert.That(probe.XGuidelines).IsNull();
        await Assert.That(probe.YGuidelines).IsNull();

        probe.SnapsToDevicePixels = true;
        await Assert.That(probe.XGuidelines).IsNotNull();
    }

    /// <summary>Changing the property invalidates the arrangement of a measured element (SnapsToDevicePixels_Changed).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingThePropertyInvalidatesTheArrange()
    {
        var probe = new Probe { Width = ProbeWidth, Height = ProbeHeight };
        Render(probe);
        await Assert.That(probe.IsArrangeValid).IsTrue();

        probe.SnapsToDevicePixels = true;

        await Assert.That(probe.IsArrangeValid).IsFalse();
        await Assert.That(probe.IsMeasureValid).IsTrue();
    }

    /// <summary>Lays the probe out and records its drawing.</summary>
    /// <param name="probe">The probe.</param>
    private static void Render(Probe probe)
    {
        probe.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        probe.Arrange(new(probe.DesiredSize));
        using var drawing = new DrawingRecorder();
        probe.RenderDrawing(drawing);
    }

    /// <summary>An element that draws a rectangle and exposes the guidelines it published.</summary>
    private sealed class Probe : FrameworkElement
    {
        /// <summary>Gets or sets whether the element draws anything.</summary>
        public bool DrawsContent { get; set; } = true;

        /// <summary>Gets the horizontal guidelines.</summary>
        public DoubleCollection? XGuidelines => VisualXSnappingGuidelines;

        /// <summary>Gets the vertical guidelines.</summary>
        public DoubleCollection? YGuidelines => VisualYSnappingGuidelines;

        /// <summary>Draws the rectangle of the element.</summary>
        /// <param name="drawingContext">The target.</param>
        protected override void OnRender(DrawingContext drawingContext)
        {
            if (!DrawsContent)
            {
                return;
            }

            drawingContext.DrawRectangle(Brushes.Red, null, new(default, RenderSize));
        }
    }
}
