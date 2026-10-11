// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a dynamic renderer draws the ink of a stylus into its root visual while the stylus is down and hands the ink over when the stylus lifts.</summary>
[NotInParallel]
public sealed class DynamicRendererInkTests
{
    /// <summary>The horizontal position inside the child element.</summary>
    private const double ChildX = 20;

    /// <summary>The vertical position inside the child element.</summary>
    private const double ChildY = 25;

    /// <summary>The distance between two reports.</summary>
    private const double Step = 5;

    /// <summary>The width and height of the tip in the pressure tests.</summary>
    private const double TipSize = 4;

    /// <summary>The low pressure.</summary>
    private const float LowPressure = 0.2F;

    /// <summary>The high pressure.</summary>
    private const float HighPressure = 1F;

    /// <summary>The factor that WPF gives the tip at a pressure of 0.2.</summary>
    private const double LowScale = 0.55;

    /// <summary>The factor that WPF gives the tip at a pressure of 1.</summary>
    private const double HighScale = 1.75;

    /// <summary>The number of parts that are drawn for a down and two moves.</summary>
    private const int ThreeParts = 3;

    /// <summary>The number of parts that are drawn for a down and a move.</summary>
    private const int TwoParts = 2;

    /// <summary>The distance of the last of three reports.</summary>
    private const double SecondStep = 10;

    /// <summary>The full value of a color channel.</summary>
    private const byte FullChannel = 255;

    /// <summary>The tolerance of a measured size.</summary>
    private const double Tolerance = 0.001;

    /// <summary>The factor that turns the width of a tip into its radius.</summary>
    private const double RadiusFactor = 0.5;

    /// <summary>The alpha of a half transparent color.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>The opacity of a half transparent color.</summary>
    private const double HalfOpacity = 128 / 255D;

    /// <summary>The ink appears in the root visual while the stylus is down, and it is still there when the stylus up is routed but gone once the up was processed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InkIsDrawnWhileTheStylusIsDownAndHandedOverAfterTheUp()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var renderer = new RecordingRenderer();
            host.Child.PlugIns.Add(renderer);
            _ = renderer.RootVisual;
            var wetAtUp = -1;
            host.Child.AddHandler(Stylus.StylusUpEvent, new StylusEventHandler((_, _) => wetAtUp = renderer.StrokeCount()));
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            var before = renderer.StrokeCount();
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Pen(HostPointerAction.Move, ChildX + Step, ChildY);
            host.Pen(HostPointerAction.Move, ChildX + SecondStep, ChildY);
            var during = renderer.StrokeCount();
            var parts = renderer.PartCount();
            host.Pen(HostPointerAction.Up, ChildX + SecondStep, ChildY);
            return (before, during, parts, wetAtUp, after: renderer.StrokeCount(), Draws: renderer.Bounds.Count);
        });
        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.during).IsEqualTo(1);
        await Assert.That(result.parts).IsEqualTo(ThreeParts);
        await Assert.That(result.wetAtUp).IsEqualTo(1);
        await Assert.That(result.after).IsEqualTo(0);
        await Assert.That(result.Draws).IsEqualTo(ThreeParts);
    }

    /// <summary>Nothing is drawn until the root visual was queried, because nothing could show it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NothingIsDrawnBeforeTheRootVisualIsQueried()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var renderer = new RecordingRenderer();
            host.Child.PlugIns.Add(renderer);
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Pen(HostPointerAction.Move, ChildX + Step, ChildY);
            return (renderer.Bounds.Count, Strokes: renderer.StrokeCount());
        });
        await Assert.That(result.Count).IsEqualTo(0);
        await Assert.That(result.Strokes).IsEqualTo(0);
    }

    /// <summary>
    /// The pressure of the points scales the width of the ink between a quarter and one and three quarters, and ignoring pressure keeps the width.
    /// The first part is the tip of one point, so it is 4 * 0.55 = 2.2 high.
    /// The second part is one outline that follows the common tangents of the two tips, which are tilted back by the angle whose sine is the difference of the radii over the distance.
    /// The radii are 1.1 and 3.5 and the points are 5 apart, so the sine is 2.4 / 5 = 0.48 and the outline ends at the height of 7 * sqrt(1 - 0.48 * 0.48) = 6.1409, not 7.
    /// This changed from the figure of each tip, which was the full 7 high, to the outline that WPF draws when the tips do not overlap.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressureChangesTheWidthOfTheInk()
    {
        var varying = Measure(false);
        var ignored = Measure(true);
        await Assert.That(varying.First).IsEqualTo(TipSize * LowScale).Within(Tolerance);
        const double tilt = (HighScale - LowScale) * TipSize * RadiusFactor / Step;
        await Assert.That(varying.Second).IsEqualTo(TipSize * HighScale * Math.Sqrt(1 - (tilt * tilt))).Within(Tolerance);
        await Assert.That(ignored.First).IsEqualTo(TipSize).Within(Tolerance);
        await Assert.That(ignored.Second).IsEqualTo(TipSize).Within(Tolerance);
    }

    /// <summary>The transparency of the color is the opacity of the stroke visual while the brush is opaque, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColorAlphaBecomesTheOpacityOfTheStroke()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var renderer = new RecordingRenderer { DrawingAttributes = new() { Color = Color.FromArgb(HalfAlpha, FullChannel, 0, 0) } };
            host.Child.PlugIns.Add(renderer);
            _ = renderer.RootVisual;
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            return (renderer.FirstStroke().Opacity, BrushAlpha: renderer.Brushes[0].Color.A);
        });
        await Assert.That(result.Opacity).IsEqualTo(HalfOpacity).Within(Tolerance);
        await Assert.That(result.BrushAlpha).IsEqualTo(FullChannel);
    }

    /// <summary>Resetting while the stylus is down aborts the current ink and restarts it from the supplied points; resetting a stylus in the air is refused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResetRestartsTheInkFromTheSuppliedPoints()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var renderer = new RecordingRenderer();
            host.Child.PlugIns.Add(renderer);
            _ = renderer.RootVisual;
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            var pen = Stylus.CurrentStylusDevice!;
            var refused = false;
            try
            {
                renderer.Reset(pen, [new StylusPoint(ChildX, ChildY)]);
            }
            catch (ArgumentException)
            {
                refused = true;
            }

            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Pen(HostPointerAction.Move, ChildX + Step, ChildY);
            var before = renderer.PartCount();
            renderer.Reset(pen, [new StylusPoint(ChildX, ChildY)]);
            return (refused, before, after: renderer.PartCount(), Strokes: renderer.StrokeCount());
        });
        await Assert.That(result.refused).IsTrue();
        await Assert.That(result.before).IsEqualTo(TwoParts);
        await Assert.That(result.after).IsEqualTo(1);
        await Assert.That(result.Strokes).IsEqualTo(1);
    }

    /// <summary>Replacing the drawing attributes calls the notification, and null is refused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingTheDrawingAttributesIsReported()
    {
        var renderer = new RecordingRenderer();
        var replacement = new DrawingAttributes();
        renderer.DrawingAttributes = replacement;

        await Assert.That(renderer.Replaced).IsEqualTo(1);
        await Assert.That(ReferenceEquals(renderer.DrawingAttributes, replacement)).IsTrue();
        await Assert.That(() => renderer.DrawingAttributes = null!).Throws<ArgumentNullException>();
    }

    /// <summary>The dispatcher of the inking thread is available once the renderer is attached to an element that receives input and its root visual exists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheDispatcherIsAvailableWhileTheRendererIsActive()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var renderer = new RecordingRenderer();
            var detached = renderer.ExposedDispatcher();
            host.Child.PlugIns.Add(renderer);
            var unqueried = renderer.ExposedDispatcher();
            _ = renderer.RootVisual;
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            var active = renderer.ExposedDispatcher();
            renderer.Enabled = false;
            var disabled = renderer.ExposedDispatcher();
            return (detached, unqueried, sameDispatcher: ReferenceEquals(active, host.Child.Dispatcher), disabled);
        });
        await Assert.That(result.detached).IsNull();
        await Assert.That(result.unqueried).IsNull();
        await Assert.That(result.sameDispatcher).IsTrue();
        await Assert.That(result.disabled).IsNull();
    }

    /// <summary>The ink of a stroke that the stylus carries out of the element is aborted, which the leave notification of the plug-in reports.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeavingTheElementAbortsTheInk()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var renderer = new RecordingRenderer();
            host.Child.PlugIns.Add(renderer);
            _ = renderer.RootVisual;
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            var inside = renderer.StrokeCount();
            host.Pen(HostPointerAction.Move, PenTouchHarness.RootSize - 1, 1);
            return (inside, outside: renderer.StrokeCount());
        });
        await Assert.That(result.inside).IsEqualTo(1);
        await Assert.That(result.outside).IsEqualTo(0);
    }

    /// <summary>Disabling the renderer in the middle of a stroke removes the ink, and the stroke does not continue when the renderer is enabled again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisablingTheRendererAbortsTheInk()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var renderer = new RecordingRenderer();
            host.Child.PlugIns.Add(renderer);
            _ = renderer.RootVisual;
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            renderer.Enabled = false;
            var disabled = renderer.StrokeCount();
            renderer.Enabled = true;
            host.Pen(HostPointerAction.Move, ChildX + Step, ChildY);
            return (disabled, resumed: renderer.StrokeCount());
        });
        await Assert.That(result.disabled).IsEqualTo(0);
        await Assert.That(result.resumed).IsEqualTo(0);
    }

    /// <summary>Draws a stroke with the given pressures and measures the height of the first two drawn parts.</summary>
    /// <param name="ignorePressure">Whether the attributes ignore pressure.</param>
    /// <returns>The heights of the first two parts.</returns>
    private static (double First, double Second) Measure(bool ignorePressure) => PenTouchHarness.Run(host =>
    {
        var renderer = new RecordingRenderer { DrawingAttributes = new() { Width = TipSize, Height = TipSize, IgnorePressure = ignorePressure } };
        host.Child.PlugIns.Add(renderer);
        _ = renderer.RootVisual;
        host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
        host.Pen(HostPointerAction.Down, ChildX, ChildY, LowPressure);
        host.Pen(HostPointerAction.Move, ChildX + Step, ChildY, HighPressure);
        return (renderer.Bounds[0].Height, renderer.Bounds[1].Height);
    });

    /// <summary>A renderer that records what is drawn and exposes its protected members.</summary>
    private sealed class RecordingRenderer : DynamicRenderer
    {
        /// <summary>Gets the bounds of the drawn geometries.</summary>
        internal List<Rect> Bounds { get; } = [];

        /// <summary>Gets the brushes the parts were drawn with.</summary>
        internal List<SolidColorBrush> Brushes { get; } = [];

        /// <summary>Gets the number of times the drawing attributes were replaced.</summary>
        internal int Replaced { get; private set; }

        /// <summary>Gets the dispatcher of the inking thread.</summary>
        /// <returns>The dispatcher, or none.</returns>
        internal Dispatcher? ExposedDispatcher() => GetDispatcher();

        /// <summary>Counts the strokes that are being drawn.</summary>
        /// <returns>The number of stroke visuals.</returns>
        internal int StrokeCount() => RawInk().Children.Count;

        /// <summary>Gets the visual of the first stroke that is being drawn.</summary>
        /// <returns>The visual.</returns>
        internal ContainerVisual FirstStroke() => (ContainerVisual)RawInk().Children[0];

        /// <summary>Counts the parts that were drawn for the first stroke.</summary>
        /// <returns>The number of visuals of the first stroke.</returns>
        internal int PartCount() => FirstStroke().Children.Count;

        /// <inheritdoc />
        protected override void OnDraw(DrawingContext drawingContext, StylusPointCollection stylusPoints, Geometry geometry, Brush fillBrush)
        {
            Bounds.Add(geometry.Bounds);
            Brushes.Add((SolidColorBrush)fillBrush);
            base.OnDraw(drawingContext, stylusPoints, geometry, fillBrush);
        }

        /// <inheritdoc />
        protected override void OnDrawingAttributesReplaced()
        {
            Replaced++;
            base.OnDrawingAttributesReplaced();
        }

        /// <summary>Gets the visual that holds the stroke visuals.</summary>
        /// <returns>The visual.</returns>
        private ContainerVisual RawInk() => (ContainerVisual)((ContainerVisual)RootVisual).Children[0];
    }
}
