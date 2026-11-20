// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;
using System.Windows.Media;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Builds an arranged element tree and a pen and touch processor for it, and records the events that reach the tree.</summary>
internal sealed class PenTouchHarness : IDisposable
{
    /// <summary>The extent of the root element.</summary>
    internal const double RootSize = 100;

    /// <summary>The offset of the child element in the root element.</summary>
    internal const double ChildOffset = 10;

    /// <summary>The extent of the child element.</summary>
    internal const double ChildSize = 40;

    /// <summary>The offset of the other element in the root element.</summary>
    internal const double OtherOffset = 60;

    /// <summary>The extent of the other element.</summary>
    internal const double OtherSize = 30;

    /// <summary>The number of milliseconds between two reports.</summary>
    internal const int ReportInterval = 10;

    /// <summary>The pressure of a report that does not set one.</summary>
    internal const float DefaultPressure = 0.5F;

    /// <summary>The time the clock of the manipulation system starts at, in units of 100 nanoseconds.</summary>
    private const long ManipulationStartTicks = 10_000_000;

    /// <summary>The length of a manipulation frame in units of 100 nanoseconds.</summary>
    private const long FrameTicks = 160_000;

    /// <summary>The routed events with the plain stylus handler type.</summary>
    private static readonly RoutedEvent[] PlainStylusEvents =
    [
        Stylus.PreviewStylusUpEvent, Stylus.StylusUpEvent, Stylus.PreviewStylusMoveEvent, Stylus.StylusMoveEvent,
        Stylus.PreviewStylusInAirMoveEvent, Stylus.StylusInAirMoveEvent, Stylus.StylusEnterEvent, Stylus.StylusLeaveEvent,
        Stylus.PreviewStylusInRangeEvent, Stylus.StylusInRangeEvent, Stylus.PreviewStylusOutOfRangeEvent, Stylus.StylusOutOfRangeEvent,
        Stylus.GotStylusCaptureEvent, Stylus.LostStylusCaptureEvent,
    ];

    /// <summary>The routed events with the stylus button handler type.</summary>
    private static readonly RoutedEvent[] ButtonEvents =
    [
        Stylus.PreviewStylusButtonDownEvent, Stylus.StylusButtonDownEvent, Stylus.PreviewStylusButtonUpEvent, Stylus.StylusButtonUpEvent,
    ];

    /// <summary>The routed events with the stylus down handler type.</summary>
    private static readonly RoutedEvent[] DownEvents = [Stylus.PreviewStylusDownEvent, Stylus.StylusDownEvent];

    /// <summary>The routed events with the system gesture handler type.</summary>
    private static readonly RoutedEvent[] GestureEvents = [Stylus.PreviewStylusSystemGestureEvent, Stylus.StylusSystemGestureEvent];

    /// <summary>The routed events with the touch handler type.</summary>
    private static readonly RoutedEvent[] TouchEvents =
    [
        UIElement.PreviewTouchDownEvent, UIElement.TouchDownEvent, UIElement.PreviewTouchMoveEvent, UIElement.TouchMoveEvent,
        UIElement.PreviewTouchUpEvent, UIElement.TouchUpEvent, UIElement.TouchEnterEvent, UIElement.TouchLeaveEvent,
        UIElement.GotTouchCaptureEvent, UIElement.LostTouchCaptureEvent,
    ];

    /// <summary>The time of the next report.</summary>
    private int _time = ReportInterval;

    /// <summary>The time of the clock of the manipulation system, in units of 100 nanoseconds.</summary>
    private long _manipulationTicks = ManipulationStartTicks;

    /// <summary>Initializes a new instance of the <see cref="PenTouchHarness"/> class.</summary>
    internal PenTouchHarness()
    {
        Child = new()
        {
            Background = Brushes.Red,
            Width = ChildSize,
            Height = ChildSize,
            Margin = new(ChildOffset, ChildOffset, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        Other = new()
        {
            Background = Brushes.Green,
            Width = OtherSize,
            Height = OtherSize,
            Margin = new(OtherOffset, OtherOffset, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var content = new Grid();
        _ = content.Children.Add(Child);
        _ = content.Children.Add(Other);
        Root = new() { Background = Brushes.Blue, Child = content };
        Root.Measure(new(RootSize, RootSize));
        Root.Arrange(new(0, 0, RootSize, RootSize));
        Promotion = new();
        Processor = new(Root, Promotion);
        Watch(Root, "root");
        Watch(Child, "child");
        Watch(Other, "other");
    }

    /// <summary>Gets the root element.</summary>
    internal Border Root { get; }

    /// <summary>Gets the child element, which holds stylus plug-ins on request.</summary>
    internal PlugInBorder Child { get; }

    /// <summary>Gets the other element, which does not overlap the child.</summary>
    internal Border Other { get; }

    /// <summary>Gets the processor under test.</summary>
    internal HostPointerProcessor Processor { get; }

    /// <summary>Gets the sink that records the mouse input the processor promotes.</summary>
    internal RecordingPromotion Promotion { get; }

    /// <summary>Gets the log of the events that reached the elements, as element and event name.</summary>
    internal List<string> Log { get; } = [];

    /// <summary>Releases the processor and the mouse capture the tree may hold.</summary>
    public void Dispose()
    {
        Processor.Dispose();
        Root.ReleaseMouseCapture();
        Child.ReleaseMouseCapture();
    }

    /// <summary>Creates a harness, runs a body on it and disposes it, so the body can return plain values to assert on after the dispatcher thread is left.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="body">The body.</param>
    /// <returns>The result of the body.</returns>
    internal static T Run<T>(Func<PenTouchHarness, T> body)
    {
        var harness = new PenTouchHarness();
        try
        {
            return body(harness);
        }
        finally
        {
            harness.Dispose();
        }
    }

    /// <summary>Creates a harness with its root in a shown window, so that the tree is visible as a manipulation needs, runs a body on a thread of its own and disposes the harness.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="body">The body.</param>
    /// <returns>The result of the body.</returns>
    internal static Task<T> RunInWindow<T>(Func<PenTouchHarness, T> body) =>
        PopupTests.OnUiThread(_ =>
        {
            var harness = new PenTouchHarness();
            var window = new Window { Content = harness.Root };
            window.Show();
            ManipulationClock.SetSource(() => harness._manipulationTicks);
            try
            {
                return body(harness);
            }
            finally
            {
                ManipulationClock.SetSource(null);
                harness.Dispose();
                window.Close();
            }
        });

    /// <summary>Advances the clock of the manipulation system by some frames and reports a frame after each, as the rendering does.</summary>
    /// <param name="frames">The number of frames.</param>
    internal void ManipulationFrames(int frames)
    {
        for (var index = 0; index < frames; index++)
        {
            _manipulationTicks += FrameTicks;
            ManipulationClock.ReportFrame();
        }
    }

    /// <summary>Sends a pen report.</summary>
    /// <param name="action">What happened to the pen.</param>
    /// <param name="x">The horizontal position relative to the root.</param>
    /// <param name="y">The vertical position relative to the root.</param>
    /// <param name="pressure">The pressure.</param>
    /// <param name="state">The pen state.</param>
    internal void Pen(HostPointerAction action, double x, double y, float pressure = DefaultPressure, HostPenState state = HostPenState.None)
    {
        HostPointerReport report = new(HostPointerDevice.Pen, action, 1, new(x, y), pressure, 0, 0, state, NextTime());
        Processor.Process(report);
    }

    /// <summary>Sends a touch report.</summary>
    /// <param name="id">The contact identifier.</param>
    /// <param name="action">What happened to the contact.</param>
    /// <param name="x">The horizontal position relative to the root.</param>
    /// <param name="y">The vertical position relative to the root.</param>
    internal void Touch(int id, HostPointerAction action, double x, double y)
    {
        HostPointerReport report = new(HostPointerDevice.Touch, action, id, new(x, y), 1, 0, 0, HostPenState.None, NextTime());
        Processor.Process(report);
    }

    /// <summary>Gets the time of the latest report.</summary>
    /// <returns>The time in milliseconds.</returns>
    internal int Now() => _time - ReportInterval;

    /// <summary>Joins the log into one string.</summary>
    /// <returns>The entries separated by commas.</returns>
    internal string Joined() => string.Join(",", Log);

    /// <summary>Logs the stylus and touch events that reach an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="tag">The name of the element in the log.</param>
    private void Watch(UIElement element, string tag)
    {
        foreach (var routedEvent in PlainStylusEvents)
        {
            element.AddHandler(routedEvent, new StylusEventHandler((_, e) => Log.Add($"{tag}:{e.RoutedEvent.Name}")), true);
        }

        foreach (var routedEvent in DownEvents)
        {
            element.AddHandler(routedEvent, new StylusDownEventHandler((_, e) => Log.Add($"{tag}:{e.RoutedEvent.Name}")), true);
        }

        foreach (var routedEvent in ButtonEvents)
        {
            element.AddHandler(routedEvent, new StylusButtonEventHandler((_, e) => Log.Add($"{tag}:{e.RoutedEvent.Name}")), true);
        }

        foreach (var routedEvent in GestureEvents)
        {
            element.AddHandler(routedEvent, new StylusSystemGestureEventHandler((_, e) => Log.Add($"{tag}:{e.RoutedEvent.Name}:{e.SystemGesture}")), true);
        }

        foreach (var routedEvent in TouchEvents)
        {
            element.AddHandler(routedEvent, new EventHandler<TouchEventArgs>((_, e) => Log.Add($"{tag}:{e.RoutedEvent.Name}")), true);
        }
    }

    /// <summary>Takes the time of the next report.</summary>
    /// <returns>The time in milliseconds.</returns>
    private int NextTime()
    {
        var time = _time;
        _time += ReportInterval;
        return time;
    }

    /// <summary>A border that exposes its stylus plug-ins.</summary>
    internal sealed class PlugInBorder : Border
    {
        /// <summary>Gets the stylus plug-ins of the element.</summary>
        internal StylusPlugInCollection PlugIns => StylusPlugIns;
    }

    /// <summary>Records the mouse input that the processor promotes.</summary>
    internal sealed class RecordingPromotion : IHostPointerPromotion
    {
        /// <summary>Gets the promoted inputs in order, as the name of the input.</summary>
        internal List<string> Calls { get; } = [];

        /// <summary>Gets or sets an action that runs on every call, such as a real mouse dispatch.</summary>
        internal Action<string, Point>? Forward { get; set; }

        /// <inheritdoc />
        public void MouseMove(Point position) => Record("move", position);

        /// <inheritdoc />
        public void MouseDown(Point position, MouseButton button) => Record(button == MouseButton.Left ? "down" : $"down-{button.ToString().ToLowerInvariant()}", position);

        /// <inheritdoc />
        public void MouseUp(Point position, MouseButton button) => Record(button == MouseButton.Left ? "up" : $"up-{button.ToString().ToLowerInvariant()}", position);

        /// <inheritdoc />
        public void MouseCancel() => Record("cancel", default);

        /// <inheritdoc />
        public void MouseLeave() => Record("leave", default);

        /// <summary>Records one call.</summary>
        /// <param name="name">The name of the input.</param>
        /// <param name="position">The position of the input.</param>
        private void Record(string name, Point position)
        {
            Calls.Add(name);
            Forward?.Invoke(name, position);
        }
    }
}
