// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Drives the manipulation of an element with stub manipulators and a clock that the test advances.</summary>
internal sealed class ManipulationHarness : IDisposable
{
    /// <summary>The length of a frame in units of 100 nanoseconds.</summary>
    internal const long FrameTicks = 160_000;

    /// <summary>The extent of the element.</summary>
    private const double Size = 100;

    /// <summary>The time the clock starts at.</summary>
    private const long StartTicks = 10_000_000;

    /// <summary>Stores the window that makes the element visible.</summary>
    private readonly Window _window;

    /// <summary>Stores the time of the clock.</summary>
    private long _ticks = StartTicks;

    /// <summary>Initializes a new instance of the <see cref="ManipulationHarness"/> class and replaces the clock of the manipulation system.</summary>
    internal ManipulationHarness()
    {
        ManipulationClock.SetSource(() => _ticks);
        Element = new Border { Width = Size, Height = Size, IsManipulationEnabled = true };
        Element.Measure(new(Size, Size));
        Element.Arrange(new(0, 0, Size, Size));
        _window = new() { Content = Element };
        _window.Show();
        Element.ManipulationStarting += (_, _) => Log.Add("starting");
        Element.ManipulationStarted += (_, _) => Log.Add("started");
        Element.ManipulationDelta += (_, e) => Log.Add(e.IsInertial ? "inertia-delta" : "delta");
        Element.ManipulationInertiaStarting += (_, _) => Log.Add("inertia-starting");
        Element.ManipulationBoundaryFeedback += (_, _) => Log.Add("boundary");
        Element.ManipulationCompleted += (_, e) => Log.Add(e.IsInertial ? "inertia-completed" : "completed");
    }

    /// <summary>Gets the element that is manipulated.</summary>
    internal Border Element { get; }

    /// <summary>Gets the names of the events in the order they were raised.</summary>
    internal List<string> Log { get; } = [];

    /// <summary>Restores the system clock and ends a manipulation that is still going on.</summary>
    public void Dispose()
    {
        if (Manipulation.IsManipulationActive(Element))
        {
            Manipulation.CompleteManipulation(Element);
        }

        ManipulationClock.SetSource(null);
        _window.Close();
    }

    /// <summary>Runs a body on a thread of its own with a manipulated element in a shown window, so that the element is visible as manipulation requires.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="body">The body.</param>
    /// <returns>The result of the body.</returns>
    internal static Task<T> Run<T>(Func<ManipulationHarness, T> body) =>
        PopupTests.OnUiThread(_ =>
        {
            using var host = new ManipulationHarness();
            return body(host);
        });

    /// <summary>Creates a stub manipulator.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <returns>The manipulator.</returns>
    internal static StubManipulator Manipulator(int id, double x, double y) => new(id, new(x, y));

    /// <summary>Gets the log as one string.</summary>
    /// <returns>The names separated by commas.</returns>
    internal string Joined() => string.Join(",", Log);

    /// <summary>Advances the clock by some frames and reports a frame after each.</summary>
    /// <param name="frames">The number of frames.</param>
    internal void Frames(int frames)
    {
        for (var index = 0; index < frames; index++)
        {
            _ticks += FrameTicks;
            ManipulationClock.ReportFrame();
        }
    }

    /// <summary>A manipulator whose position the test sets.</summary>
    internal sealed class StubManipulator : IManipulator
    {
        /// <summary>Stores the identifier.</summary>
        private readonly int _id;

        /// <summary>Stores the position.</summary>
        private Point _position;

        /// <summary>Initializes a new instance of the <see cref="StubManipulator"/> class.</summary>
        /// <param name="id">The identifier.</param>
        /// <param name="position">The position.</param>
        internal StubManipulator(int id, Point position)
        {
            _id = id;
            _position = position;
        }

        /// <inheritdoc />
        public event EventHandler? Updated;

        /// <inheritdoc />
        public int Id => _id;

        /// <summary>Gets the number of times the manipulation ended.</summary>
        internal int EndedCount { get; private set; }

        /// <summary>Gets whether the latest end was a cancellation.</summary>
        internal bool LastCancel { get; private set; }

        /// <summary>Gets the element the position was read relative to last.</summary>
        internal IInputElement? LastRelativeTo { get; private set; }

        /// <inheritdoc />
        public Point GetPosition(IInputElement relativeTo)
        {
            LastRelativeTo = relativeTo;
            return _position;
        }

        /// <inheritdoc />
        public void ManipulationEnded(bool cancel)
        {
            EndedCount++;
            LastCancel = cancel;
        }

        /// <summary>Moves the manipulator and reports it.</summary>
        /// <param name="x">The horizontal position.</param>
        /// <param name="y">The vertical position.</param>
        internal void MoveTo(double x, double y)
        {
            _position = new(x, y);
            Updated?.Invoke(this, EventArgs.Empty);
        }
    }
}
