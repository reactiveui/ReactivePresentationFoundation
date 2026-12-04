// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the strokes, modes, selection and hosting behaviour of <see cref="InkCanvas"/>.</summary>
[NotInParallel]
public sealed class InkCanvasTests
{
    /// <summary>A coordinate used for stroke points.</summary>
    private const double Near = 10;

    /// <summary>A coordinate used for stroke points.</summary>
    private const double Far = 50;

    /// <summary>The size used to lay out the canvas.</summary>
    private const double Extent = 200;

    /// <summary>An offset applied when moving a selection.</summary>
    private const double Shift = 5;

    /// <summary>Verifies the defaults.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var canvas = new InkCanvas();

        await Assert.That(canvas.Strokes.Count).IsEqualTo(0);
        await Assert.That(canvas.EditingMode).IsEqualTo(InkCanvasEditingMode.Ink);
        await Assert.That(canvas.ActiveEditingMode).IsEqualTo(InkCanvasEditingMode.Ink);
        await Assert.That(canvas.EditingModeInverted).IsEqualTo(InkCanvasEditingMode.EraseByStroke);
        await Assert.That(canvas.DefaultDrawingAttributes).IsNotNull();
        await Assert.That(canvas.Children.Count).IsEqualTo(0);
        await Assert.That(canvas.MoveEnabled).IsTrue();
        await Assert.That(canvas.ResizeEnabled).IsTrue();
        await Assert.That(canvas.UseCustomCursor).IsFalse();
        await Assert.That(canvas.EraserShape).IsNotNull();
    }

    /// <summary>Verifies each canvas owns its stroke collection.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task StrokesAreIndependentPerInstance()
    {
        var first = new InkCanvas();
        var second = new InkCanvas();

        first.Strokes.Add(CreateStroke());

        await Assert.That(first.Strokes.Count).IsEqualTo(1);
        await Assert.That(second.Strokes.Count).IsEqualTo(0);
    }

    /// <summary>Verifies replacing the strokes raises the event and null is rejected.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ReplacingStrokesRaisesEventAndRejectsNull()
    {
        var canvas = new InkCanvas();
        var original = canvas.Strokes;
        StrokeCollection? previous = null;
        canvas.StrokesReplaced += (_, e) => previous = e.PreviousStrokes;
        StrokeCollection replacement = [CreateStroke()];

        canvas.Strokes = replacement;

        await Assert.That(ReferenceEquals(previous, original)).IsTrue();
        await Assert.That(ReferenceEquals(canvas.Strokes, replacement)).IsTrue();
        await Assert.That(() => canvas.Strokes = null!).Throws<ArgumentException>();
    }

    /// <summary>Verifies replacing the default drawing attributes raises the event.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ReplacingDefaultDrawingAttributesRaisesEvent()
    {
        var canvas = new InkCanvas();
        var original = canvas.DefaultDrawingAttributes;
        DrawingAttributes? previous = null;
        canvas.DefaultDrawingAttributesReplaced += (_, e) => previous = e.PreviousDrawingAttributes;
        DrawingAttributes replacement = new();

        canvas.DefaultDrawingAttributes = replacement;

        await Assert.That(ReferenceEquals(previous, original)).IsTrue();
        await Assert.That(ReferenceEquals(canvas.DefaultDrawingAttributes, replacement)).IsTrue();
    }

    /// <summary>Verifies editing mode changes are validated and reported.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EditingModeChangesRaiseEventsAndAreValidated()
    {
        var canvas = new InkCanvas();
        var changed = 0;
        var activeChanged = 0;
        var invertedChanged = 0;
        canvas.EditingModeChanged += (_, _) => changed++;
        canvas.ActiveEditingModeChanged += (_, _) => activeChanged++;
        canvas.EditingModeInvertedChanged += (_, _) => invertedChanged++;

        canvas.EditingMode = InkCanvasEditingMode.Select;
        canvas.EditingModeInverted = InkCanvasEditingMode.EraseByPoint;

        await Assert.That(canvas.ActiveEditingMode).IsEqualTo(InkCanvasEditingMode.Select);
        await Assert.That(changed).IsEqualTo(1);
        await Assert.That(activeChanged).IsEqualTo(1);
        await Assert.That(invertedChanged).IsEqualTo(1);
        await Assert.That(() => canvas.EditingMode = (InkCanvasEditingMode)int.MaxValue).Throws<ArgumentException>();
    }

    /// <summary>Verifies the attached offsets round trip and are reflected by hosted children.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AttachedOffsetsRoundTripAndLayoutChildren()
    {
        var canvas = new InkCanvas();
        var child = new Border { Width = Far, Height = Far };
        _ = canvas.Children.Add(child);
        InkCanvas.SetLeft(child, Near);
        InkCanvas.SetTop(child, Shift);

        canvas.Measure(new(Extent, Extent));
        canvas.Arrange(new(0, 0, Extent, Extent));

        await Assert.That(InkCanvas.GetLeft(child)).IsEqualTo(Near);
        await Assert.That(InkCanvas.GetTop(child)).IsEqualTo(Shift);
        await Assert.That(double.IsNaN(InkCanvas.GetRight(child))).IsTrue();
        await Assert.That(child.RenderSize.Width).IsEqualTo(Far);
        await Assert.That(() => InkCanvas.SetLeft(child, double.PositiveInfinity)).Throws<ArgumentException>();
    }

    /// <summary>Verifies selecting strokes reports bounds and the selection events.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SelectReportsSelectionAndCanBeCancelled()
    {
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);
        var cancel = true;
        var changed = 0;
        canvas.SelectionChanging += (_, e) => e.Cancel = cancel;
        canvas.SelectionChanged += (_, _) => changed++;

        canvas.Select([stroke]);
        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(0);

        cancel = false;
        canvas.Select([stroke]);

        await Assert.That(canvas.EditingMode).IsEqualTo(InkCanvasEditingMode.Select);
        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(1);
        await Assert.That(canvas.GetSelectionBounds().IsEmpty).IsFalse();
        await Assert.That(changed).IsEqualTo(1);
        await Assert.That(canvas.HitTestSelection(new(Near + Shift, Near + Shift))).IsNotEqualTo(InkCanvasSelectionHitResult.None);
    }

    /// <summary>Verifies copy, cut and paste move strokes through the clipboard buffer.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CutAndPasteRoundTripStrokes()
    {
        _ = InMemoryClipboardBackend.Install();
        var canvas = new InkCanvas();
        var stroke = CreateStroke();
        canvas.Strokes.Add(stroke);
        canvas.Select([stroke]);

        canvas.CutSelection();
        await Assert.That(canvas.Strokes.Count).IsEqualTo(0);
        await Assert.That(canvas.CanPaste()).IsTrue();

        canvas.Paste();

        await Assert.That(canvas.Strokes.Count).IsEqualTo(1);
        await Assert.That(canvas.GetSelectedStrokes().Count).IsEqualTo(1);
        await Assert.That(() => canvas.Paste(new(double.NaN, 0))).Throws<ArgumentException>();
    }

    /// <summary>Verifies null values are rejected by the settable members.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task NullArgumentsAreRejected()
    {
        var canvas = new InkCanvas();

        await Assert.That(() => canvas.EraserShape = null!).Throws<ArgumentNullException>();
        await Assert.That(() => canvas.PreferredPasteFormats = null!).Throws<ArgumentNullException>();
        await Assert.That(() => canvas.DefaultDrawingAttributes = null!).Throws<ArgumentException>();
    }

    /// <summary>Verifies that without a gesture recognizer, as on every platform of RPF, the canvas reports it and the gesture members throw as WPF does.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EnabledGesturesNeedARecognizer()
    {
        using var scope = GestureEngineOverride.WithoutRecognizer();
        var canvas = new InkCanvas();

        await Assert.That(canvas.IsGestureRecognizerAvailable).IsFalse();
        await Assert.That(() => canvas.SetEnabledGestures([ApplicationGesture.Tap])).Throws<InvalidOperationException>();
        await Assert.That(() => canvas.GetEnabledGestures()).Throws<InvalidOperationException>();
    }

    /// <summary>Creates a diagonal stroke.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateStroke() =>
        new(new StylusPointCollection([new Point(Near, Near), new Point(Far, Far)]));
}
