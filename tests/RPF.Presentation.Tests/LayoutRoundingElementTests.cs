// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Pins the layout rounding of FrameworkElement to dotnet/wpf v11.0.0: UIElement.Arrange (RoundLayoutRect of the slot),
/// FrameworkElement.MeasureCore and ArrangeCore (margins, minimum and maximum, available, desired, arrange and render sizes, offset).
/// </summary>
public sealed class LayoutRoundingElementTests
{
    /// <summary>The tolerance of the expected values, which are computed by dividing a rounded pixel count by the DPI scale.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The explicit width of the probe element.</summary>
    private const double ProbeWidth = 10.4;

    /// <summary>The explicit height of the probe element.</summary>
    private const double ProbeHeight = 20.6;

    /// <summary>The left margin of the probe element.</summary>
    private const double MarginLeft = 1.3;

    /// <summary>The top margin of the probe element.</summary>
    private const double MarginTop = 2.4;

    /// <summary>The right margin of the probe element.</summary>
    private const double MarginRight = 0.2;

    /// <summary>The bottom margin of the probe element.</summary>
    private const double MarginBottom = 0.3;

    /// <summary>The canvas left offset of the probe element.</summary>
    private const double CanvasLeft = 3.3;

    /// <summary>The canvas top offset of the probe element.</summary>
    private const double CanvasTop = 4.6;

    /// <summary>The scale of a 96 DPI screen.</summary>
    private const double Scale100 = 1.0;

    /// <summary>The scale of a 120 DPI screen.</summary>
    private const double Scale125 = 1.25;

    /// <summary>The scale of a 144 DPI screen.</summary>
    private const double Scale150 = 1.5;

    /// <summary>The width of the host that centers a child.</summary>
    private const double HostWidth = 100;

    /// <summary>The width of the centered child, which leaves a half pixel on each side.</summary>
    private const double CenteredWidth = 11;

    /// <summary>The height of the centered child.</summary>
    private const double CenteredHeight = 7;

    /// <summary>The pixel offset of the centered child (Math.Round takes the half pixel to the even pixel).</summary>
    private const double CenteredOffset = 44;

    /// <summary>The offset of the centered child without rounding.</summary>
    private const double CenteredOffsetUnrounded = 44.5;

    /// <summary>The minimum height that rounds down.</summary>
    private const double FractionalMinimum = 10.4;

    /// <summary>The minimum height after rounding.</summary>
    private const double RoundedMinimum = 10;

    /// <summary>The desired width at scale 1: the width 10.4 rounds to 10 and the margins 1.5 round to 2.</summary>
    private const double DesiredWidth100 = 12;

    /// <summary>The desired height at scale 1: the height 20.6 rounds to 21 and the margins 2.7 round to 3.</summary>
    private const double DesiredHeight100 = 24;

    /// <summary>The render width at scale 1.</summary>
    private const double RenderWidth100 = 10;

    /// <summary>The render height at scale 1.</summary>
    private const double RenderHeight100 = 21;

    /// <summary>The slot x at scale 1.</summary>
    private const double SlotX100 = 3;

    /// <summary>The slot y at scale 1.</summary>
    private const double SlotY100 = 5;

    /// <summary>The offset x at scale 1: 3 + 1.3 = 4.3.</summary>
    private const double OffsetX100 = 4;

    /// <summary>The offset y at scale 1: 5 + 2.4 = 7.4.</summary>
    private const double OffsetY100 = 7;

    /// <summary>The desired width at scale 1.25: the margins 1.875 round to 2 pixels, the width 13 pixels.</summary>
    private const double DesiredWidth125 = 12.0;

    /// <summary>The desired height at scale 1.25: 20.8 and 2.4.</summary>
    private const double DesiredHeight125 = 23.2;

    /// <summary>The render width at scale 1.25: 13 pixels.</summary>
    private const double RenderWidth125 = 10.4;

    /// <summary>The render height at scale 1.25: 26 pixels.</summary>
    private const double RenderHeight125 = 20.8;

    /// <summary>The slot x at scale 1.25: 4 pixels.</summary>
    private const double SlotX125 = 3.2;

    /// <summary>The slot y at scale 1.25: 6 pixels.</summary>
    private const double SlotY125 = 4.8;

    /// <summary>The offset x at scale 1.25: 4.5 -> 6 pixels.</summary>
    private const double OffsetX125 = 4.8;

    /// <summary>The offset y at scale 1.25: 7.2 -> 9 pixels.</summary>
    private const double OffsetY125 = 7.2;

    /// <summary>The desired width at scale 1.5 in pixels.</summary>
    private const double DesiredWidthPixels150 = 18;

    /// <summary>The desired height at scale 1.5 in pixels.</summary>
    private const double DesiredHeightPixels150 = 35;

    /// <summary>The render width at scale 1.5 in pixels.</summary>
    private const double RenderWidthPixels150 = 16;

    /// <summary>The render height at scale 1.5 in pixels.</summary>
    private const double RenderHeightPixels150 = 31;

    /// <summary>The offset x at scale 1.5 in pixels.</summary>
    private const double OffsetXPixels150 = 7;

    /// <summary>The offset y at scale 1.5 in pixels.</summary>
    private const double OffsetYPixels150 = 11;

    /// <summary>At scale 1 the slot, the desired size, the render size and the offset are whole numbers (FrameworkElement.MeasureCore, ArrangeCore).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WholePixelsAtScaleOne()
    {
        var (root, probe) = CreateProbe(true, Scale100);
        Layout(root);

        // Margins 1.5 -> 2 and 2.7 -> 3, width 10.4 -> 10, height 20.6 -> 21: desired (10 + 2, 21 + 3). Slot (3.3, 4.6) -> (3, 5).
        // Offset 0 + 3 + 1.3 = 4.3 -> 4 and 0 + 5 + 2.4 = 7.4 -> 7.
        await AssertGeometry(probe, new(new(DesiredWidth100, DesiredHeight100), new(RenderWidth100, RenderHeight100), new(SlotX100, SlotY100), new(OffsetX100, OffsetY100)));
    }

    /// <summary>At scale 1.25 every value is rounded to a multiple of 0.8 (UIElement.RoundLayoutValue).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WholePixelsAtScale125()
    {
        var (root, probe) = CreateProbe(true, Scale125);
        Layout(root);

        // Margins 1.5 * 1.25 = 1.875 -> 2 px = 1.6, 2.7 * 1.25 = 3.375 -> 3 px = 2.4; width 13 px = 10.4, height 25.75 -> 26 px = 20.8.
        // Slot (3.3, 4.6) -> (4 px, 6 px); offset 3.2 + 1.3 = 4.5 -> 6 px and 4.8 + 2.4 = 7.2 -> 9 px.
        await AssertGeometry(probe, new(new(DesiredWidth125, DesiredHeight125), new(RenderWidth125, RenderHeight125), new(SlotX125, SlotY125), new(OffsetX125, OffsetY125)));
    }

    /// <summary>At scale 1.5 every value is rounded to a multiple of one third (UIElement.RoundLayoutValue).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WholePixelsAtScale150()
    {
        var (root, probe) = CreateProbe(true, Scale150);
        Layout(root);

        // Margins 2.25 -> 2 px and 4.05 -> 4 px; width 15.6 -> 16 px, height 30.9 -> 31 px: desired 18 px by 35 px.
        // Offset 5 px + 1.3 * 1.5 = 6.95 -> 7 px and 7 px + 3.6 = 10.6 -> 11 px.
        await AssertGeometry(
            probe,
            new(
                new(DesiredWidthPixels150 / Scale150, DesiredHeightPixels150 / Scale150),
                new(RenderWidthPixels150 / Scale150, RenderHeightPixels150 / Scale150),
                null,
                new(OffsetXPixels150 / Scale150, OffsetYPixels150 / Scale150)));
    }

    /// <summary>Without UseLayoutRounding nothing is rounded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NothingIsRoundedWhenThePropertyIsFalse()
    {
        var (root, probe) = CreateProbe(false, Scale125);
        Layout(root);

        await AssertGeometry(
            probe,
            new(
                new(ProbeWidth + MarginLeft + MarginRight, ProbeHeight + MarginTop + MarginBottom),
                new(ProbeWidth, ProbeHeight),
                new(CanvasLeft, CanvasTop),
                new(CanvasLeft + MarginLeft, CanvasTop + MarginTop)));
    }

    /// <summary>The property inherits down the tree and a local value wins (FrameworkElement.UseLayoutRoundingProperty, Inherits).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheInheritedPropertyCanBeOverriddenLocally()
    {
        var (root, probe) = CreateProbe(true, Scale100);
        var local = new FrameworkElement { Width = ProbeWidth, Height = ProbeHeight, UseLayoutRounding = false };
        _ = root.Children.Add(local);
        Layout(root);

        await Assert.That(probe.UseLayoutRounding).IsTrue();
        await Assert.That(local.UseLayoutRounding).IsFalse();
        await Assert.That(local.DesiredSize.Width).IsEqualTo(ProbeWidth).Within(Tolerance);
        await Assert.That(probe.DesiredSize.Width).IsEqualTo(DesiredWidth100);
    }

    /// <summary>Changing the property invalidates the measure and the next layout rounds (UseLayoutRoundingProperty, AffectsMeasure).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnablingThePropertyRoundsOnTheNextLayout()
    {
        var (root, probe) = CreateProbe(false, Scale100);
        Layout(root);
        await Assert.That(probe.RenderSize.Width).IsEqualTo(ProbeWidth).Within(Tolerance);

        root.UseLayoutRounding = true;
        Layout(root);

        await Assert.That(probe.RenderSize.Width).IsEqualTo(RenderWidth100);
    }

    /// <summary>A centered child is offset by a half pixel, which Math.Round takes to the even pixel (FrameworkElement.ArrangeCore).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenteredOffsetIsRoundedToTheEvenPixel()
    {
        var child = new FrameworkElement { Width = CenteredWidth, Height = CenteredHeight, HorizontalAlignment = HorizontalAlignment.Center };
        var host = new StackPanel { Width = HostWidth, UseLayoutRounding = true };
        _ = host.Children.Add(child);
        Layout(host);

        await Assert.That(VisualTreeHelper.GetOffset(child).X).IsEqualTo(CenteredOffset);

        host.UseLayoutRounding = false;
        Layout(host);

        await Assert.That(VisualTreeHelper.GetOffset(child).X).IsEqualTo(CenteredOffsetUnrounded);
    }

    /// <summary>A fractional minimum height is rounded before it is applied (FrameworkElement.MeasureCore, MinMax rounding).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinimumHeightIsRounded()
    {
        var element = new FrameworkElement { MinHeight = FractionalMinimum, UseLayoutRounding = true };
        element.Measure(new(HostWidth, HostWidth));

        await Assert.That(element.DesiredSize.Height).IsEqualTo(RoundedMinimum);

        element.UseLayoutRounding = false;
        element.Measure(new(HostWidth, HostWidth));

        await Assert.That(element.DesiredSize.Height).IsEqualTo(FractionalMinimum);
    }

    /// <summary>Asserts the layout results of the probe.</summary>
    /// <param name="probe">The element.</param>
    /// <param name="expected">The expected results.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertGeometry(FrameworkElement probe, Expected expected)
    {
        await Assert.That(probe.DesiredSize.Width).IsEqualTo(expected.Desired.Width).Within(Tolerance);
        await Assert.That(probe.DesiredSize.Height).IsEqualTo(expected.Desired.Height).Within(Tolerance);
        await Assert.That(probe.RenderSize.Width).IsEqualTo(expected.Render.Width).Within(Tolerance);
        await Assert.That(probe.RenderSize.Height).IsEqualTo(expected.Render.Height).Within(Tolerance);
        if (expected.Slot is { } slot)
        {
            await Assert.That(LayoutInformation.GetLayoutSlot(probe).X).IsEqualTo(slot.X).Within(Tolerance);
            await Assert.That(LayoutInformation.GetLayoutSlot(probe).Y).IsEqualTo(slot.Y).Within(Tolerance);
        }

        await Assert.That(VisualTreeHelper.GetOffset(probe).X).IsEqualTo(expected.Offset.X).Within(Tolerance);
        await Assert.That(VisualTreeHelper.GetOffset(probe).Y).IsEqualTo(expected.Offset.Y).Within(Tolerance);
    }

    /// <summary>Builds a canvas that hosts a fractional probe element.</summary>
    /// <param name="rounding">Whether the canvas turns layout rounding on.</param>
    /// <param name="scale">The DPI scale of the root.</param>
    /// <returns>The root and the probe element.</returns>
    private static (Canvas Root, FrameworkElement Probe) CreateProbe(bool rounding, double scale)
    {
        var probe = new FrameworkElement
        {
            Width = ProbeWidth,
            Height = ProbeHeight,
            Margin = new(MarginLeft, MarginTop, MarginRight, MarginBottom),
        };
        Canvas.SetLeft(probe, CanvasLeft);
        Canvas.SetTop(probe, CanvasTop);
        var root = new Canvas { UseLayoutRounding = rounding };
        _ = root.Children.Add(probe);
        VisualTreeHelper.SetRootDpi(root, new(scale, scale));
        return (root, probe);
    }

    /// <summary>Measures an element with unbounded space and arranges it at the origin.</summary>
    /// <param name="root">The root element.</param>
    private static void Layout(FrameworkElement root)
    {
        root.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        root.Arrange(new(root.DesiredSize));
    }

    /// <summary>The expected layout results of an element.</summary>
    /// <param name="Desired">The desired size.</param>
    /// <param name="Render">The render size.</param>
    /// <param name="Slot">The layout slot origin, or null to skip.</param>
    /// <param name="Offset">The visual offset.</param>
    private readonly record struct Expected(Size Desired, Size Render, Point? Slot, Point Offset);
}
