// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Input;
using RPF.Presentation;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a window moves by the translation that nothing inside it used, and returns when the manipulation ends.</summary>
[NotInParallel]
public sealed class WindowPanningFeedbackTests
{
    /// <summary>The extent of the manipulated element.</summary>
    private const double ElementSize = 100;

    /// <summary>The horizontal part of the translation that the handler reports as unused.</summary>
    private const double Unused = 12;

    /// <summary>The time a scenario may take, in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>The bounds the fake operating system reports for the window.</summary>
    private static readonly Rect InitialBounds = new(120, 40, 400, 300);

    /// <summary>An unhandled boundary feedback moves the window by the unused translation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheWindowMovesByTheUnusedTranslation()
    {
        var moves = await Run(static (_, element, frames) => frames.Drive(element, handle: false, complete: false));

        await Assert.That(moves.Count).IsGreaterThan(0);
        await Assert.That(moves[^1]).IsEqualTo(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{InitialBounds.X + Unused},{InitialBounds.Y}"));
    }

    /// <summary>The window returns to its position when the manipulation completes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheWindowReturnsWhenTheManipulationCompletes()
    {
        var moves = await Run(static (_, element, frames) => frames.Drive(element, handle: false, complete: true));

        await Assert.That(moves[^1]).IsEqualTo(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{InitialBounds.X},{InitialBounds.Y}"));
    }

    /// <summary>A handler that handles the boundary feedback keeps the window where it is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledFeedbackDoesNotMoveTheWindow()
    {
        var moves = await Run(static (_, element, frames) => frames.Drive(element, handle: true, complete: true));

        await Assert.That(moves.Count).IsEqualTo(0);
    }

    /// <summary>Runs a scenario on a thread of its own with a window on a host that records moves.</summary>
    /// <param name="scenario">The scenario, which returns the moves the host recorded.</param>
    /// <returns>The moves, as left and top.</returns>
    private static async Task<List<string>> Run(Func<Window, Border, FrameSource, List<string>> scenario)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var applicationField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application publication field is missing.");
        var previousApplication = applicationField.GetValue(null);
        var completion = new TaskCompletionSource<List<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                applicationField.SetValue(null, null);
                using var host = new MovingHost();
                PresentationRuntime.HostFactory = new MovingHostFactory(host);
                var element = new Border { Width = ElementSize, Height = ElementSize, IsManipulationEnabled = true };
                var window = new Window { Content = element };
                window.Show();
                var frames = new FrameSource(host);
                ManipulationClock.SetSource(frames.Clock);
                try
                {
                    completion.SetResult(scenario(window, element, frames));
                }
                finally
                {
                    ManipulationClock.SetSource(null);
                    window.Close();
                }
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(ScenarioTimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            applicationField.SetValue(null, previousApplication);
        }
    }

    /// <summary>Creates the one host of a scenario.</summary>
    /// <param name="host">The host every window of the scenario uses.</param>
    private sealed class MovingHostFactory(MovingHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Drives manipulations with a clock that the test advances.</summary>
    /// <param name="host">The host that records the moves of the window.</param>
    private sealed class FrameSource(MovingHost host)
    {
        /// <summary>The time the manipulation clock starts at, in units of 100 nanoseconds.</summary>
        private const long StartTicks = 10_000_000;

        /// <summary>The length of a frame in units of 100 nanoseconds.</summary>
        private const long FrameTicks = 160_000;

        /// <summary>The position the manipulator starts at.</summary>
        private const double Start = 20;

        /// <summary>The distance the manipulator moves.</summary>
        private const double Distance = 40;

        /// <summary>The identifier of the manipulator.</summary>
        private const int ManipulatorId = 1;

        /// <summary>Stores the time of the clock.</summary>
        private long _ticks = StartTicks;

        /// <summary>Reads the clock.</summary>
        /// <returns>The time in units of 100 nanoseconds.</returns>
        internal long Clock() => _ticks;

        /// <summary>Moves a manipulator on the element, which reports boundary feedback, and optionally ends the manipulation.</summary>
        /// <param name="element">The element that is manipulated.</param>
        /// <param name="handle">Whether a handler of the boundary feedback event handles it.</param>
        /// <param name="complete">Whether the manipulation is completed afterwards.</param>
        /// <returns>The moves of the window.</returns>
        internal List<string> Drive(UIElement element, bool handle, bool complete)
        {
            element.ManipulationDelta += static (_, e) => e.ReportBoundaryFeedback(new(new(Unused, 0), 0, new(1, 1), default));
            if (handle)
            {
                element.ManipulationBoundaryFeedback += static (_, e) => e.Handled = true;
            }

            var manipulator = ManipulationHarness.Manipulator(ManipulatorId, Start, Start);
            Manipulation.AddManipulator(element, manipulator);
            Frames(1);
            manipulator.MoveTo(Start + Distance, Start);
            Frames(1);
            if (complete)
            {
                Manipulation.CompleteManipulation(element);
            }
            else
            {
                Frames(1);
            }

            return [.. host.Moves];
        }

        /// <summary>Advances the clock by some frames and reports a frame after each.</summary>
        /// <param name="count">The number of frames.</param>
        private void Frames(int count)
        {
            for (var index = 0; index < count; index++)
            {
                _ticks += FrameTicks;
                ManipulationClock.ReportFrame();
            }
        }
    }

    /// <summary>Records the moves of the native window and reports a movable native window.</summary>
    private sealed class MovingHost : IWindowHost, IWindowPlacementHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <summary>Gets the moves the framework asked for, as left and top.</summary>
        internal List<string> Moves { get; } = [];

        /// <summary>Gets or sets the bounds the fake operating system reports.</summary>
        private Rect Bounds { get; set; } = InitialBounds;

        /// <inheritdoc />
        public bool TryGetNativeBounds(out Rect bounds)
        {
            bounds = Bounds;
            return true;
        }

        /// <inheritdoc />
        public void SetNativePosition(double left, double top)
        {
            Moves.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{left},{top}"));
            Bounds = new(left, top, Bounds.Width, Bounds.Height);
        }

        /// <inheritdoc />
        public bool TryGetWorkArea(out Rect workArea)
        {
            workArea = Rect.Empty;
            return false;
        }

        /// <inheritdoc />
        public bool TryGetPointerWorkArea(out Rect workArea) => TryGetWorkArea(out workArea);

        /// <inheritdoc />
        public void RequestNativeClientSize(double width, double height)
        {
        }

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Pump()
        {
        }

        /// <inheritdoc />
        public void Invalidate()
        {
        }

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;
    }
}
