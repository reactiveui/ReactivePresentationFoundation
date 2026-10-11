// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Pins FrameworkElement.LayoutTransform to dotnet/wpf v11.0.0: the measure and arrange passes lay out the untransformed content so that its transformed
/// bounding box fits the slot, the alignments work on the bounding box, and the visual transform maps the content into it.
/// </summary>
public sealed class LayoutTransformTests
{
    /// <summary>The tolerance of the comparisons of computed values.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The width of the content.</summary>
    private const double ContentWidth = 20;

    /// <summary>The height of the content.</summary>
    private const double ContentHeight = 10;

    /// <summary>The size of a large slot.</summary>
    private const double SlotSize = 200;

    /// <summary>The horizontal scale.</summary>
    private const double ScaleX = 2;

    /// <summary>The vertical scale.</summary>
    private const double ScaleY = 3;

    /// <summary>A right angle in degrees.</summary>
    private const double RightAngle = 90;

    /// <summary>A half right angle in degrees.</summary>
    private const double HalfRightAngle = 45;

    /// <summary>Thirty degrees.</summary>
    private const double ThirtyDegrees = 30;

    /// <summary>The margin on each side.</summary>
    private const double Margin = 5;

    /// <summary>The horizontal offset of the slot.</summary>
    private const double SlotX = 5;

    /// <summary>The vertical offset of the slot.</summary>
    private const double SlotY = 7;

    /// <summary>The width of the slot of a ninety degree rotated element.</summary>
    private const double RotatedSlotWidth = 10;

    /// <summary>The height of the slot of a ninety degree rotated element.</summary>
    private const double RotatedSlotHeight = 20;

    /// <summary>The width of a medium slot.</summary>
    private const double MediumSlot = 100;

    /// <summary>The maximum width used in the clipping test.</summary>
    private const double ClippingMaximum = 30;

    /// <summary>The factor of the transformed bounding box of a square rotated by forty five degrees.</summary>
    private const double Half = 0.5;

    /// <summary>The margin on both sides.</summary>
    private const double MarginExtent = 2 * Margin;

    /// <summary>Thirty degrees in radians.</summary>
    private const double ThirtyRadians = Math.PI / 6;

    /// <summary>The width of the slot used in the rotation test.</summary>
    private const double TightSlotWidth = 30;

    /// <summary>The height of the slot used in the rotation test.</summary>
    private const double TightSlotHeight = 12;

    /// <summary>A scale transform scales the desired size and the arranged element keeps its untransformed render size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScaleTransformScalesTheDesiredSizeAndKeepsTheRenderSize()
    {
        var probe = new Probe { LayoutTransform = new ScaleTransform(ScaleX, ScaleY) };
        probe.Measure(new(SlotSize, SlotSize));
        await Assert.That(probe.DesiredSize).IsEqualTo(new(ContentWidth * ScaleX, ContentHeight * ScaleY));
        await Assert.That(probe.MeasureConstraint.Width).IsEqualTo(SlotSize / ScaleX).Within(Tolerance);
        await Assert.That(probe.MeasureConstraint.Height).IsEqualTo(SlotSize / ScaleY).Within(Tolerance);

        probe.Arrange(new(0, 0, probe.DesiredSize.Width, probe.DesiredSize.Height));
        await Assert.That(probe.RenderSize).IsEqualTo(new(ContentWidth, ContentHeight));
        await Assert.That(VisualTreeHelper.GetOffset(probe)).IsEqualTo(default(Vector));
        await Assert.That(VisualTreeHelper.GetTransform(probe).Value).IsEqualTo(new(ScaleX, 0, 0, ScaleY, 0, 0));
    }

    /// <summary>A transform that is the identity changes nothing and allocates no visual transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdentityTransformIsIgnored()
    {
        var probe = new Probe { LayoutTransform = new ScaleTransform(1, 1) };
        probe.Measure(new(SlotSize, SlotSize));
        probe.Arrange(new(SlotX, SlotY, SlotSize, SlotSize));
        await Assert.That(probe.DesiredSize).IsEqualTo(new(ContentWidth, ContentHeight));
        await Assert.That(VisualTreeHelper.GetTransform(probe)).IsNull();
    }

    /// <summary>A ninety degree rotation swaps the dimensions and the transform maps the local corners into the slot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RotateNinetyDegreesSwapsTheDimensionsAndMapsTheCornersIntoTheSlot()
    {
        var parent = new Border();
        var probe = new Probe { LayoutTransform = new RotateTransform(RightAngle), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        parent.Child = probe;
        parent.Measure(new(SlotSize, SlotSize));
        await Assert.That(probe.DesiredSize.Width).IsEqualTo(ContentHeight).Within(Tolerance);
        await Assert.That(probe.DesiredSize.Height).IsEqualTo(ContentWidth).Within(Tolerance);

        probe.Arrange(new(SlotX, SlotY, RotatedSlotWidth, RotatedSlotHeight));
        await Assert.That(probe.RenderSize.Width).IsEqualTo(ContentWidth).Within(Tolerance);
        await Assert.That(probe.RenderSize.Height).IsEqualTo(ContentHeight).Within(Tolerance);
        await Assert.That(VisualTreeHelper.GetOffset(probe)).IsEqualTo(new(SlotX, SlotY));
        var matrix = VisualTreeHelper.GetTransform(probe).Value;
        var corner = matrix.Transform(new Point(ContentWidth, 0));
        await Assert.That(corner.X).IsEqualTo(RotatedSlotWidth).Within(Tolerance);
        await Assert.That(corner.Y).IsEqualTo(ContentWidth).Within(Tolerance);
        var origin = matrix.Transform(default(Point));
        await Assert.That(origin.X).IsEqualTo(RotatedSlotWidth).Within(Tolerance);
        await Assert.That(origin.Y).IsEqualTo(0).Within(Tolerance);
    }

    /// <summary>A forty five degree rotation has the bounding box of the rotated rectangle as its desired size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RotateFortyFiveDegreesUsesTheBoundingBoxAsDesiredSize()
    {
        var probe = new Probe { LayoutTransform = new RotateTransform(HalfRightAngle) };
        probe.Measure(new(SlotSize, SlotSize));
        var expected = (ContentWidth + ContentHeight) * Math.Sqrt(Half);
        await Assert.That(probe.DesiredSize.Width).IsEqualTo(expected).Within(Tolerance);
        await Assert.That(probe.DesiredSize.Height).IsEqualTo(expected).Within(Tolerance);
    }

    /// <summary>A thirty degree rotation in a tight slot measures the content at the largest local rectangle that fits after the rotation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RotateThirtyDegreesMeasuresTheContentAtTheMaximalAreaRectangle()
    {
        var probe = new Probe { LayoutTransform = new RotateTransform(ThirtyDegrees) };
        probe.Measure(new(TightSlotWidth, TightSlotHeight));
        var bounds = Rect.Transform(new(0, 0, probe.MeasureConstraint.Width, probe.MeasureConstraint.Height), new RotateTransform(ThirtyDegrees).Value);
        await Assert.That(bounds.Width).IsLessThanOrEqualTo(TightSlotWidth + Tolerance);
        await Assert.That(bounds.Height).IsLessThanOrEqualTo(TightSlotHeight + Tolerance);
        await Assert.That(probe.MeasureConstraint.Width * probe.MeasureConstraint.Height).IsGreaterThan(0);

        var unconstrained = new Probe { LayoutTransform = new RotateTransform(ThirtyDegrees) };
        unconstrained.Measure(new(SlotSize, SlotSize));
        var expectedWidth = (ContentWidth * Math.Cos(ThirtyRadians)) + (ContentHeight * Math.Sin(ThirtyRadians));
        var expectedHeight = (ContentWidth * Math.Sin(ThirtyRadians)) + (ContentHeight * Math.Cos(ThirtyRadians));
        await Assert.That(unconstrained.DesiredSize.Width).IsEqualTo(expectedWidth).Within(Tolerance);
        await Assert.That(unconstrained.DesiredSize.Height).IsEqualTo(expectedHeight).Within(Tolerance);
    }

    /// <summary>A skew transform and the equal matrix transform give the bounding box of the sheared rectangle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkewAndMatrixTransformsGiveTheBoundingBox()
    {
        var skewed = new Probe { LayoutTransform = new SkewTransform(HalfRightAngle, 0) };
        skewed.Measure(new(SlotSize, SlotSize));
        await Assert.That(skewed.DesiredSize.Width).IsEqualTo(ContentWidth + ContentHeight).Within(Tolerance);
        await Assert.That(skewed.DesiredSize.Height).IsEqualTo(ContentHeight).Within(Tolerance);

        var matrix = new Probe { LayoutTransform = new MatrixTransform(1, 0, 0, ScaleX, 0, 0) };
        matrix.Measure(new(SlotSize, SlotSize));
        await Assert.That(matrix.DesiredSize).IsEqualTo(new(ContentWidth, ContentHeight * ScaleX));
    }

    /// <summary>The margin is added outside of the transformed bounding box and the alignment works on the bounding box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarginAndAlignmentApplyToTheTransformedBoundingBox()
    {
        var probe = new Probe
        {
            LayoutTransform = new ScaleTransform(ScaleX, 1),
            Margin = new(Margin),
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        probe.Measure(new(SlotSize, SlotSize));
        await Assert.That(probe.DesiredSize).IsEqualTo(new((ContentWidth * ScaleX) + MarginExtent, ContentHeight + MarginExtent));

        probe.Arrange(new(0, 0, MediumSlot, MediumSlot));
        var offset = VisualTreeHelper.GetOffset(probe);
        await Assert.That(offset.X).IsEqualTo(MediumSlot - Margin - (ContentWidth * ScaleX)).Within(Tolerance);
        await Assert.That(offset.Y).IsEqualTo(Margin).Within(Tolerance);
        await Assert.That(probe.RenderSize.Width).IsEqualTo(ContentWidth).Within(Tolerance);
        await Assert.That(probe.RenderSize.Height).IsEqualTo(MediumSlot - MarginExtent).Within(Tolerance);
    }

    /// <summary>A stretched element arranges the content at the largest local rectangle that fits the slot after the transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StretchedElementFillsTheSlotAfterTheTransform()
    {
        var probe = new Probe { LayoutTransform = new ScaleTransform(ScaleX, ScaleY) };
        probe.Measure(new(SlotSize, SlotSize));
        probe.Arrange(new(0, 0, MediumSlot, MediumSlot));
        await Assert.That(probe.RenderSize.Width).IsEqualTo(MediumSlot / ScaleX).Within(Tolerance);
        await Assert.That(probe.RenderSize.Height).IsEqualTo(MediumSlot / ScaleY).Within(Tolerance);
        var bounds = Rect.Transform(new(probe.RenderSize), VisualTreeHelper.GetTransform(probe).Value);
        await Assert.That(bounds.Width).IsEqualTo(MediumSlot).Within(Tolerance);
        await Assert.That(bounds.Height).IsEqualTo(MediumSlot).Within(Tolerance);
    }

    /// <summary>The render transform is applied after the layout transform about its origin, and the offset is applied last.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderTransformComposesAfterTheLayoutTransform()
    {
        var probe = new Probe
        {
            LayoutTransform = new ScaleTransform(ScaleX, 1),
            RenderTransform = new TranslateTransform(Margin, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var canvas = new Canvas();
        Canvas.SetLeft(probe, SlotX);
        Canvas.SetTop(probe, SlotY);
        _ = canvas.Children.Add(probe);
        canvas.Measure(new(SlotSize, SlotSize));
        canvas.Arrange(new(0, 0, SlotSize, SlotSize));
        var point = probe.TransformToAncestor(canvas).Transform(new(1, 1));
        await Assert.That(point.X).IsEqualTo(SlotX + ScaleX + Margin).Within(Tolerance);
        await Assert.That(point.Y).IsEqualTo(SlotY + 1).Within(Tolerance);
    }

    /// <summary>Points map through a layout transformed element in both directions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformToAncestorAndTranslatePointIncludeTheLayoutTransform()
    {
        var probe = new Probe
        {
            LayoutTransform = new ScaleTransform(ScaleX, ScaleY),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var parent = new Border { Child = probe };
        parent.Measure(new(SlotSize, SlotSize));
        parent.Arrange(new(0, 0, SlotSize, SlotSize));
        var mapped = probe.TranslatePoint(new(ContentWidth, ContentHeight), parent);
        await Assert.That(mapped.X).IsEqualTo(ContentWidth * ScaleX).Within(Tolerance);
        await Assert.That(mapped.Y).IsEqualTo(ContentHeight * ScaleY).Within(Tolerance);
        var back = parent.TranslatePoint(mapped, probe);
        await Assert.That(back.X).IsEqualTo(ContentWidth).Within(Tolerance);
        await Assert.That(back.Y).IsEqualTo(ContentHeight).Within(Tolerance);
    }

    /// <summary>Changing the layout transform, or a property of it, invalidates the measure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheTransformInvalidatesMeasure()
    {
        var scale = new ScaleTransform(ScaleX, ScaleY);
        var probe = new Probe { LayoutTransform = scale };
        probe.Measure(new(SlotSize, SlotSize));
        await Assert.That(probe.IsMeasureValid).IsTrue();

        scale.ScaleX = 1;
        await Assert.That(probe.IsMeasureValid).IsFalse();
        probe.Measure(new(SlotSize, SlotSize));
        await Assert.That(probe.DesiredSize).IsEqualTo(new(ContentWidth, ContentHeight * ScaleY));

        probe.LayoutTransform = new ScaleTransform(ScaleX, 1);
        await Assert.That(probe.IsMeasureValid).IsFalse();
        probe.Measure(new(SlotSize, SlotSize));
        await Assert.That(probe.DesiredSize).IsEqualTo(new(ContentWidth * ScaleX, ContentHeight));

        probe.ClearValue(FrameworkElement.LayoutTransformProperty);
        probe.Measure(new(SlotSize, SlotSize));
        await Assert.That(probe.DesiredSize).IsEqualTo(new(ContentWidth, ContentHeight));
        probe.Arrange(new(0, 0, ContentWidth, ContentHeight));
        await Assert.That(VisualTreeHelper.GetTransform(probe)).IsNull();
    }

    /// <summary>A frozen transform lays out the same way as an unfrozen one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenTransformLaysOut()
    {
        var frozen = new ScaleTransform(ScaleX, ScaleY);
        frozen.Freeze();
        var probe = new Probe { LayoutTransform = frozen };
        probe.Measure(new(SlotSize, SlotSize));
        await Assert.That(probe.DesiredSize).IsEqualTo(new(ContentWidth * ScaleX, ContentHeight * ScaleY));
    }

    /// <summary>A maximum width clips the content in the local space before the transform, and the clip carries the inverse transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaximumWidthClipsInLocalSpace()
    {
        var probe = new Probe { LayoutTransform = new ScaleTransform(ScaleX, 1), MaxWidth = ClippingMaximum / ScaleY, HorizontalAlignment = HorizontalAlignment.Left };
        probe.Measure(new(SlotSize, SlotSize));
        await Assert.That(probe.DesiredSize.Width).IsEqualTo(ClippingMaximum / ScaleY * ScaleX).Within(Tolerance);
        probe.Arrange(new(0, 0, probe.DesiredSize.Width, ContentHeight));
        await Assert.That(VisualTreeHelper.GetClip(probe)).IsNotNull();
    }

    /// <summary>A viewbox scales its child and the scaled child is laid out in the scaled space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewboxScalesTheChildAndItsOffset()
    {
        var child = new Probe { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new(Margin, 0, 0, 0) };
        var viewbox = new Viewbox { Child = child };
        viewbox.Measure(new(ScaleX * (ContentWidth + Margin), double.PositiveInfinity));
        viewbox.Arrange(new(0, 0, viewbox.DesiredSize.Width, viewbox.DesiredSize.Height));
        var scale = viewbox.DesiredSize.Width / (ContentWidth + Margin);
        await Assert.That(scale).IsEqualTo(ScaleX).Within(Tolerance);
        await Assert.That(VisualTreeHelper.GetOffset(child).X).IsEqualTo(Margin * ScaleX).Within(Tolerance);
        await Assert.That(VisualTreeHelper.GetTransform(child).Value.M11).IsEqualTo(ScaleX).Within(Tolerance);
        await Assert.That(child.RenderSize).IsEqualTo(new(ContentWidth, ContentHeight));
    }

    /// <summary>An element with a fixed content size that records its layout constraints.</summary>
    private sealed class Probe : FrameworkElement
    {
        /// <summary>Gets the last constraint the content was measured with.</summary>
        internal Size MeasureConstraint { get; private set; }

        /// <inheritdoc />
        protected override Size MeasureOverride(Size availableSize)
        {
            MeasureConstraint = availableSize;
            return new(ContentWidth, ContentHeight);
        }
    }
}
