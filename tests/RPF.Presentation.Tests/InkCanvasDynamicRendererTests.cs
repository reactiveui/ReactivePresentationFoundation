// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;
using System.Windows.Media;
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

    /// <summary>The horizontal scale applied while the pen is down.</summary>
    private const double ScaledFactor = 2;

    /// <summary>The host position of the next pen report after scaling.</summary>
    private const double ScaledHostX = 80;

    /// <summary>The allowed difference in stylus point coordinates.</summary>
    private const double Tolerance = 0.5;

    /// <summary>The number of parts that are drawn for a down and two moves, and then for a down and a move.</summary>
    private const int FiveParts = 5;

    /// <summary>The number of parts that are drawn for a down and two moves.</summary>
    private const int ThreeParts = 3;

    /// <summary>The number of visual children of the presenter once ink was attached: the child and the root visual of the ink, which stays as in WPF.</summary>
    private const int AttachedChildren = 2;

    /// <summary>The canvas keeps its dynamic renderer among its stylus plug-ins, enabled while it collects ink, and shows its root visual above the strokes only then.</summary>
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
            var shown = VisualTreeHelper.GetParent(renderer.RootVisual) is not null;
            var shared = ReferenceEquals(renderer.DrawingAttributes, host.Canvas.DefaultDrawingAttributes);
            host.Canvas.EditingMode = InkCanvasEditingMode.Select;
            var enabledInSelect = renderer.Enabled;
            var attachedInSelect = VisualTreeHelper.GetChildrenCount(host.Canvas.Presenter);
            var shownInSelect = VisualTreeHelper.GetParent(renderer.RootVisual) is not null;
            host.Canvas.EditingMode = InkCanvasEditingMode.GestureOnly;
            return (inPlugIns, enabled, attached, shown, shared, enabledInSelect, attachedInSelect, shownInSelect, enabledInGesture: renderer.Enabled);
        });
        await Assert.That(result.inPlugIns).IsTrue();
        await Assert.That(result.enabled).IsTrue();
        await Assert.That(result.attached).IsEqualTo(AttachedChildren);
        await Assert.That(result.shown).IsTrue();
        await Assert.That(result.shared).IsTrue();
        await Assert.That(result.enabledInSelect).IsFalse();
        await Assert.That(result.attachedInSelect).IsEqualTo(AttachedChildren);
        await Assert.That(result.shownInSelect).IsFalse();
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

    /// <summary>Verifies that an in-place render transform change reaches the wet ink on the next pen report.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangingRenderTransformDuringStrokeMapsTheNextWetInkPoint()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var renderer = new RecordingRenderer();
            var scale = new ScaleTransform(1, 1);
            host.Canvas.Renderer = renderer;
            host.Canvas.RenderTransform = scale;
            host.Pen(HostPointerAction.ProximityIn, StartX, Level);
            host.Pen(HostPointerAction.Down, StartX, Level);
            var start = renderer.LastDrawnX;
            scale.ScaleX = ScaledFactor;
            host.Pen(HostPointerAction.Move, ScaledHostX, Level);
            var move = renderer.LastDrawnX;
            var geometry = renderer.LastDrawnGeometry;
            var coversScaledPoint = geometry?.FillContains(new Point(ScaledHostX / ScaledFactor, Level)) == true;
            var coversUnscaledPoint = geometry?.FillContains(new Point(ScaledHostX, Level)) == true;
            host.Pen(HostPointerAction.Up, ScaledHostX, Level);
            var committed = host.Strokes[0].StylusPoints[^1].X;
            return (start, move, coversScaledPoint, coversUnscaledPoint, committed);
        });
        await Assert.That(result.start).IsEqualTo(StartX).Within(Tolerance);
        await Assert.That(result.move).IsEqualTo(ScaledHostX / ScaledFactor).Within(Tolerance);
        await Assert.That(result.coversScaledPoint).IsTrue();
        await Assert.That(result.coversUnscaledPoint).IsFalse();
        await Assert.That(result.committed).IsEqualTo(result.move).Within(Tolerance);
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

    /// <summary>A change inside the render transform of the canvas, which is not replaced, reaches the next report of the pen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangeInsideTheRenderTransformReachesTheNextPenReport()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var scale = new ScaleTransform(1, 1);
            host.Canvas.RenderTransform = scale;
            host.Pen(HostPointerAction.ProximityIn, StartX, Level);
            host.Pen(HostPointerAction.Down, StartX, Level);
            scale.ScaleX = ScaledFactor;
            host.Pen(HostPointerAction.Move, ScaledHostX, Level);
            host.Pen(HostPointerAction.Up, ScaledHostX, Level);
            var points = host.Strokes[0].StylusPoints;
            return (first: points[0].X, last: points[points.Count - 1].X);
        });
        await Assert.That(result.first).IsEqualTo(StartX).Within(Tolerance);
        await Assert.That(result.last).IsEqualTo(ScaledHostX / ScaledFactor).Within(Tolerance);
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

    /// <summary>The stroke is in the collection while the wet ink is still there, so that one of the two is always drawn and the hand-over does not flicker.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheStrokeIsCollectedBeforeTheWetInkGoes()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var raw = (ContainerVisual)((ContainerVisual)host.Canvas.Renderer!.RootVisual).Children[0];
            var wetAtCollected = -1;
            var strokesAtCollected = -1;
            host.Canvas.StrokeCollected += (_, _) =>
            {
                wetAtCollected = raw.Children.Count;
                strokesAtCollected = host.Strokes.Count;
            };
            host.Stroke(HostPenState.None, new(StartX, Level), new(StartX + Step, Level));
            return (wetAtCollected, strokesAtCollected, wetAfter: raw.Children.Count);
        });
        await Assert.That(result.wetAtCollected).IsEqualTo(1);
        await Assert.That(result.strokesAtCollected).IsEqualTo(1);
        await Assert.That(result.wetAfter).IsEqualTo(0);
    }

    /// <summary>Changing the default drawing attributes in the middle of a stroke changes neither the wet ink nor the stroke, only the next stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttributesChangedInTheMiddleOfAStrokeApplyToTheNextStroke()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var renderer = new RecordingRenderer();
            host.Canvas.Renderer = renderer;
            host.Pen(HostPointerAction.ProximityIn, StartX, Level);
            host.Pen(HostPointerAction.Down, StartX, Level);
            host.Pen(HostPointerAction.Move, StartX + Step, Level);
            host.Canvas.DefaultDrawingAttributes.Color = Colors.Red;
            host.Pen(HostPointerAction.Move, StartX + Step + Step, Level);
            host.Pen(HostPointerAction.Up, StartX + Step + Step, Level);
            host.Stroke(HostPenState.None, new(StartX, Level + Step), new(StartX + Step, Level + Step));
            return (colors: renderer.DrawnColors.ToArray(), first: host.Strokes[0].DrawingAttributes.Color, second: host.Strokes[1].DrawingAttributes.Color);
        });
        await Assert.That(result.colors.Length).IsEqualTo(FiveParts);
        await Assert.That(result.colors[0]).IsEqualTo(Colors.Black);
        await Assert.That(result.colors[ThreeParts - 1]).IsEqualTo(Colors.Black);
        await Assert.That(result.colors[ThreeParts]).IsEqualTo(Colors.Red);
        await Assert.That(result.first).IsEqualTo(Colors.Black);
        await Assert.That(result.second).IsEqualTo(Colors.Red);
    }

    /// <summary>The plug-in sees the stylus down, the moves and the up before the application raises the events, and is told afterwards that the down and the up were processed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCallbacksComeInTheOrderOfWpf()
    {
        var log = InkCanvasPenHarness.Run(static host =>
        {
            var renderer = new RecordingRenderer();
            host.Canvas.Renderer = renderer;
            host.Canvas.PreviewStylusDown += (_, _) => renderer.Log.Add("event:down");
            host.Canvas.StylusUp += (_, _) => renderer.Log.Add("event:up");
            host.Stroke(HostPenState.None, new(StartX, Level), new(StartX + Step, Level));
            return string.Join(",", renderer.Log);
        });
        await Assert.That(log).IsEqualTo("down,event:down,downProcessed,move,up,event:up,upProcessed");
    }

    /// <summary>A renderer that records the colours it draws with and the callbacks it gets.</summary>
    private sealed class RecordingRenderer : DynamicRenderer
    {
        /// <summary>Gets the colours of the drawn parts.</summary>
        internal List<Color> DrawnColors { get; } = [];

        /// <summary>Gets the most recent point's horizontal coordinate in a drawn part.</summary>
        internal double LastDrawnX { get; private set; }

        /// <summary>Gets the geometry of the most recently drawn part.</summary>
        internal Geometry? LastDrawnGeometry { get; private set; }

        /// <summary>Gets the callbacks that were seen.</summary>
        internal List<string> Log { get; } = [];

        /// <inheritdoc />
        protected override void OnStylusDown(RawStylusInput rawStylusInput)
        {
            Log.Add("down");
            base.OnStylusDown(rawStylusInput);
        }

        /// <inheritdoc />
        protected override void OnStylusMove(RawStylusInput rawStylusInput)
        {
            Log.Add("move");
            base.OnStylusMove(rawStylusInput);
        }

        /// <inheritdoc />
        protected override void OnStylusUp(RawStylusInput rawStylusInput)
        {
            Log.Add("up");
            base.OnStylusUp(rawStylusInput);
        }

        /// <inheritdoc />
        protected override void OnStylusDownProcessed(object callbackData, bool targetVerified)
        {
            Log.Add("downProcessed");
            base.OnStylusDownProcessed(callbackData, targetVerified);
        }

        /// <inheritdoc />
        protected override void OnStylusUpProcessed(object callbackData, bool targetVerified)
        {
            Log.Add("upProcessed");
            base.OnStylusUpProcessed(callbackData, targetVerified);
        }

        /// <inheritdoc />
        protected override void OnDraw(DrawingContext drawingContext, StylusPointCollection stylusPoints, Geometry geometry, Brush fillBrush)
        {
            DrawnColors.Add(((SolidColorBrush)fillBrush).Color);
            LastDrawnX = stylusPoints[^1].X;
            LastDrawnGeometry = geometry;
            base.OnDraw(drawingContext, stylusPoints, geometry, fillBrush);
        }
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
