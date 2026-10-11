// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the panning of a scroll viewer by manipulation: scrolling, direction rules, inertia and boundary feedback.</summary>
[NotInParallel]
public sealed class ScrollViewerPanningTests
{
    /// <summary>The extent of the scroll viewer.</summary>
    private const double ViewerSize = 100;

    /// <summary>The width of the content.</summary>
    private const double ContentWidth = 400;

    /// <summary>The height of the content.</summary>
    private const double ContentHeight = 1000;

    /// <summary>The position of the manipulator in the viewer.</summary>
    private const double Center = 50;

    /// <summary>The distance the manipulator moves up in the pan test.</summary>
    private const double Drag = 30;

    /// <summary>A position outside of the viewer.</summary>
    private const double Outside = 200;

    /// <summary>The distance the manipulator moves in one step of the quick drag.</summary>
    private const double Quick = 12;

    /// <summary>The distance that is too small to start a pan.</summary>
    private const double Tremor = 2;

    /// <summary>The number of frames that is more than inertia needs to stop.</summary>
    private const int MaximumInertiaFrames = 3000;

    /// <summary>The tolerance of the comparisons of computed values.</summary>
    private const double Tolerance = 0.5;

    /// <summary>The number of steps a drag is made of.</summary>
    private const int DragSteps = 5;

    /// <summary>A drag upwards scrolls the content down by the distance of the drag, and a drag that is too small does not scroll.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AVerticalDragScrollsTheContent()
    {
        var result = await Run(static (viewer, clock) =>
        {
            var tremorOffset = DragUp(viewer, clock, Tremor);
            var offset = DragUp(viewer, clock, Tremor + Drag);
            return (tremorOffset, offset);
        });
        await Assert.That(result.tremorOffset).IsEqualTo(0).Within(Tolerance);
        await Assert.That(result.offset).IsEqualTo(Tremor + Drag).Within(Tolerance);
    }

    /// <summary>A viewer that pans horizontally only does not scroll vertically, and the manipulation mode is limited to horizontal translation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HorizontalOnlyPanningIgnoresTheVerticalMovement()
    {
        var result = await Run(static (viewer, clock) =>
        {
            viewer.PanningMode = PanningMode.HorizontalOnly;
            var stub = ManipulationHarness.Manipulator(1, Center, Center + Drag);
            Manipulation.AddManipulator(viewer, stub);
            clock.Frame();
            var mode = Manipulation.GetManipulationMode(viewer);
            stub.MoveTo(Center - Drag, Center);
            clock.Frame();
            viewer.UpdateLayout();
            Manipulation.RemoveManipulator(viewer, stub);
            return (mode, viewer.HorizontalOffset, viewer.VerticalOffset);
        });
        await Assert.That(result.mode).IsEqualTo(ManipulationModes.TranslateX);
        await Assert.That(result.HorizontalOffset).IsEqualTo(Drag).Within(Tolerance);
        await Assert.That(result.VerticalOffset).IsEqualTo(0).Within(Tolerance);
    }

    /// <summary>A viewer that does not pan does not enable manipulation, and panning enables it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PanningModeEnablesManipulation()
    {
        var result = await Run(static (viewer, _) =>
        {
            viewer.PanningMode = PanningMode.None;
            var without = viewer.IsManipulationEnabled;
            viewer.PanningMode = PanningMode.VerticalOnly;
            return (without, with: viewer.IsManipulationEnabled);
        });
        await Assert.That(result.without).IsFalse();
        await Assert.That(result.with).IsTrue();
    }

    /// <summary>A manipulator outside of the viewport does not start a pan: the starting event is cancelled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AManipulatorOutsideTheViewportCancelsTheManipulation()
    {
        var result = await Run(static (viewer, clock) =>
        {
            var stub = ManipulationHarness.Manipulator(1, Outside, Center);
            Manipulation.AddManipulator(viewer, stub);
            clock.Frame();
            return (stub.EndedCount, stub.LastCancel, Manipulation.IsManipulationActive(viewer));
        });
        await Assert.That(result.EndedCount).IsEqualTo(1);
        await Assert.That(result.LastCancel).IsTrue();
        await Assert.That(result.Item3).IsFalse();
    }

    /// <summary>A pan past the start of the content reports boundary feedback with the unused translation, and the content stays at the start.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APanPastTheBoundaryReportsFeedback()
    {
        var result = await Run(static (viewer, clock) =>
        {
            var feedback = new List<double>();
            viewer.ManipulationBoundaryFeedback += (_, e) => feedback.Add(e.BoundaryFeedback.Translation.Y);
            var stub = ManipulationHarness.Manipulator(1, Center, Center - Drag);
            Manipulation.AddManipulator(viewer, stub);
            clock.Frame();
            for (var step = 1; step <= DragSteps; step++)
            {
                stub.MoveTo(Center, (Center - Drag) + (step * Quick));
                clock.Frame();
            }

            Manipulation.RemoveManipulator(viewer, stub);
            return (feedback, viewer.VerticalOffset);
        });
        await Assert.That(result.feedback.Count).IsGreaterThan(0);
        await Assert.That(result.feedback[0]).IsGreaterThan(0);
        await Assert.That(result.VerticalOffset).IsEqualTo(0).Within(Tolerance);
    }

    /// <summary>Releasing a fast drag continues the pan with inertia that decelerates until it stops, scrolling further than the drag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InertiaContinuesThePanAfterTheRelease()
    {
        var result = await Run(static (viewer, clock) =>
        {
            var stub = ManipulationHarness.Manipulator(1, Center, Center + Drag);
            Manipulation.AddManipulator(viewer, stub);
            clock.Frame();
            for (var step = 1; step <= DragSteps; step++)
            {
                stub.MoveTo(Center, (Center + Drag) - (step * (Drag / DragSteps)));
                clock.Frame();
            }

            viewer.UpdateLayout();
            var atRelease = viewer.VerticalOffset;
            var inertial = 0;
            viewer.AddHandler(UIElement.ManipulationDeltaEvent, new EventHandler<ManipulationDeltaEventArgs>((_, e) => inertial += e.IsInertial ? 1 : 0), true);
            var completed = false;
            viewer.AddHandler(UIElement.ManipulationCompletedEvent, new EventHandler<ManipulationCompletedEventArgs>((_, e) => completed = e.IsInertial), true);
            Manipulation.RemoveManipulator(viewer, stub);
            for (var frames = 0; frames < MaximumInertiaFrames && !completed; frames++)
            {
                clock.Frame();
            }

            viewer.UpdateLayout();
            return (atRelease, viewer.VerticalOffset, inertial, completed);
        });
        await Assert.That(result.completed).IsTrue();
        await Assert.That(result.inertial).IsGreaterThan(0);
        await Assert.That(result.VerticalOffset).IsGreaterThan(result.atRelease);
    }

    /// <summary>Drags the content up by a distance with a new manipulator and releases it.</summary>
    /// <param name="viewer">The scroll viewer.</param>
    /// <param name="clock">The frame clock.</param>
    /// <param name="distance">The distance of the drag.</param>
    /// <returns>The vertical offset after the drag.</returns>
    private static double DragUp(ScrollViewer viewer, FrameClock clock, double distance)
    {
        var stub = ManipulationHarness.Manipulator(1, Center, Center + distance);
        Manipulation.AddManipulator(viewer, stub);
        clock.Frame();
        stub.MoveTo(Center, Center);
        clock.Frame();
        viewer.UpdateLayout();
        var offset = viewer.VerticalOffset;
        Manipulation.RemoveManipulator(viewer, stub);
        return offset;
    }

    /// <summary>Runs a body on a thread of its own with a shown scroll viewer that pans and a clock for the manipulation frames.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="body">The body.</param>
    /// <returns>The result of the body.</returns>
    private static Task<T> Run<T>(Func<ScrollViewer, FrameClock, T> body) =>
        PopupTests.OnUiThread(_ =>
        {
            var viewer = new ScrollViewer
            {
                Width = ViewerSize,
                Height = ViewerSize,
                PanningMode = PanningMode.Both,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                Content = new Border { Width = ContentWidth, Height = ContentHeight },
            };
            var window = new Window { Content = viewer };
            window.Show();
            viewer.UpdateLayout();
            var clock = new FrameClock();
            ManipulationClock.SetSource(clock.Read);
            try
            {
                return body(viewer, clock);
            }
            finally
            {
                ManipulationClock.SetSource(null);
                window.Close();
            }
        });

    /// <summary>A clock that advances one frame at a time and reports the frame to the manipulations.</summary>
    private sealed class FrameClock
    {
            /// <summary>The length of a frame in units of 100 nanoseconds.</summary>
        private const long FrameTicks = 160_000;

        /// <summary>The time the clock starts at.</summary>
        private const long StartTicks = 10_000_000;

        /// <summary>Stores the time.</summary>
        private long _ticks = StartTicks;

        /// <summary>Advances the clock by one frame and reports the frame.</summary>
        internal void Frame()
        {
            _ticks += FrameTicks;
            ManipulationClock.ReportFrame();
        }

        /// <summary>Reads the time.</summary>
        /// <returns>The time in units of 100 nanoseconds.</returns>
        internal long Read() => _ticks;
    }
}
