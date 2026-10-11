// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that an ink canvas collects ink from touch as WPF does: a touch contact is a stylus device of the touch tablet, and the touch events are not used.</summary>
[NotInParallel]
public sealed class InkCanvasTouchInputTests
{
    /// <summary>The horizontal position of the start of a stroke.</summary>
    private const double StartX = 20;

    /// <summary>The vertical position of a stroke.</summary>
    private const double Level = 30;

    /// <summary>The distance between two reports.</summary>
    private const double Step = 30;

    /// <summary>The identifier of the first contact.</summary>
    private const int First = 1;

    /// <summary>The identifier of the second contact.</summary>
    private const int Second = 2;

    /// <summary>The number of points of a stroke with a down and a move.</summary>
    private const int TwoPoints = 2;

    /// <summary>The number of points of a stroke with a down and two moves.</summary>
    private const int ThreePoints = 3;

    /// <summary>The vertical position of the second contact.</summary>
    private const double OtherLevel = 120;

    /// <summary>Dragging a finger over the canvas collects one stroke from the touch stylus device, with full pressure, and the promoted mouse input adds nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TouchCollectsOneStrokeThroughTheStylusPipeline()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var types = new List<TabletDeviceType>();
            host.Canvas.AddHandler(Stylus.StylusDownEvent, new StylusDownEventHandler((_, e) => types.Add(e.StylusDevice.TabletDevice.Type)));
            host.Touch(First, HostPointerAction.Down, StartX, Level);
            var captured = host.Canvas.IsStylusCaptured;
            host.Touch(First, HostPointerAction.Move, StartX + Step, Level);
            host.Touch(First, HostPointerAction.Move, StartX + Step + Step, Level);
            host.Touch(First, HostPointerAction.Up, StartX + Step + Step, Level);
            var points = host.Strokes.Count == 1 ? host.Strokes[0].StylusPoints : [];
            return (
                host.Strokes.Count,
                Collected: host.Count("collected:3"),
                captured,
                Types: string.Join(",", types),
                Points: points.Count,
                Pressure: points.Count > 0 ? points[0].PressureFactor : -1F,
                CapturedAfter: host.Canvas.IsStylusCaptured);
        });
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Collected).IsEqualTo(1);
        await Assert.That(result.captured).IsTrue();
        await Assert.That(result.Types).IsEqualTo("Touch");
        await Assert.That(result.Points).IsEqualTo(ThreePoints);
        await Assert.That(result.Pressure).IsEqualTo(1F);
        await Assert.That(result.CapturedAfter).IsFalse();
    }

    /// <summary>The canvas does not handle the touch events, so a handler of the touch events still sees them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheTouchEventsAreLeftAlone()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            var handledBefore = new List<bool>();
            host.Root.AddHandler(UIElement.TouchDownEvent, new EventHandler<TouchEventArgs>((_, e) => handledBefore.Add(e.Handled)));
            host.Touch(First, HostPointerAction.Down, StartX, Level);
            host.Touch(First, HostPointerAction.Up, StartX, Level);
            return (handledBefore.Count, AnyHandled: handledBefore.Contains(true));
        });
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.AnyHandled).IsFalse();
    }

    /// <summary>A second finger that goes down while the first one draws neither adds points nor ends the stroke.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASecondFingerDoesNotDisturbTheStroke()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Touch(First, HostPointerAction.Down, StartX, Level);
            host.Touch(Second, HostPointerAction.Down, StartX, OtherLevel);
            host.Touch(Second, HostPointerAction.Move, StartX + Step, OtherLevel);
            host.Touch(First, HostPointerAction.Move, StartX + Step, Level);
            host.Touch(Second, HostPointerAction.Up, StartX + Step, OtherLevel);
            var midStroke = host.Strokes.Count;
            host.Touch(First, HostPointerAction.Up, StartX + Step, Level);
            return (midStroke, host.Strokes.Count, Points: host.Strokes.Count == 1 ? host.Strokes[0].StylusPoints.Count : 0);
        });
        await Assert.That(result.midStroke).IsEqualTo(0);
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Points).IsEqualTo(TwoPoints);
    }

    /// <summary>A cancelled contact loses the capture of the canvas, which commits the stroke collected so far and leaves neither the stylus nor the mouse captured.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACancelledContactLosesTheCaptureAndCommitsTheStroke()
    {
        var result = InkCanvasPenHarness.Run(static host =>
        {
            host.Touch(First, HostPointerAction.Down, StartX, Level);
            host.Touch(First, HostPointerAction.Move, StartX + Step, Level);
            host.Touch(First, HostPointerAction.Cancel, StartX + Step, Level);
            return (host.Strokes.Count, Captured: host.Canvas.IsStylusCaptured, MouseCaptured: host.Canvas.IsMouseCaptured);
        });
        await Assert.That(result.Captured).IsFalse();
        await Assert.That(result.MouseCaptured).IsFalse();
        await Assert.That(result.Count).IsEqualTo(1);
    }
}
