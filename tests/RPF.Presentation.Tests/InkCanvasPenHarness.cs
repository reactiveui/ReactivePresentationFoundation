// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input.StylusPlugIns;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Hosts an ink canvas under a pen and touch processor whose promoted mouse input is dispatched as real mouse input, and records what the canvas raises.</summary>
internal sealed class InkCanvasPenHarness : IDisposable
{
    /// <summary>The extent of the root element and of the canvas.</summary>
    internal const double Size = 200;

    /// <summary>The number of milliseconds between two reports.</summary>
    internal const int ReportInterval = 10;

    /// <summary>The pressure of a report that does not set one.</summary>
    internal const float DefaultPressure = 0.5F;

    /// <summary>The time of the next report.</summary>
    private int _time = ReportInterval;

    /// <summary>Initializes a new instance of the <see cref="InkCanvasPenHarness"/> class.</summary>
    internal InkCanvasPenHarness()
    {
        Canvas = new();
        Root = new() { Child = Canvas, Width = Size, Height = Size };
        Root.Measure(new(Size, Size));
        Root.Arrange(new(0, 0, Size, Size));
        Promotion = new() { Forward = ForwardMouse };
        Processor = new(Root, Promotion);
        Canvas.StrokeCollected += (_, e) => Log.Add($"collected:{e.Stroke.StylusPoints.Count}");
        Canvas.StrokeErasing += (_, _) => Log.Add("erasing");
        Canvas.StrokeErased += (_, _) => Log.Add("erased");
        Canvas.ActiveEditingModeChanged += (_, _) => Log.Add($"active:{Canvas.ActiveEditingMode}");
        Canvas.EditingModeChanged += (_, _) => Log.Add("mode");
        Canvas.EditingModeInvertedChanged += (_, _) => Log.Add("inverted");
    }

    /// <summary>Gets the root element.</summary>
    internal Border Root { get; }

    /// <summary>Gets the canvas under test.</summary>
    internal ExposedInkCanvas Canvas { get; }

    /// <summary>Gets the processor under test.</summary>
    internal HostPointerProcessor Processor { get; }

    /// <summary>Gets the sink that dispatches the mouse input the processor promotes.</summary>
    internal PenTouchHarness.RecordingPromotion Promotion { get; }

    /// <summary>Gets the log of the canvas events, as short names.</summary>
    internal List<string> Log { get; } = [];

    /// <summary>Gets the strokes of the canvas.</summary>
    internal StrokeCollection Strokes => Canvas.Strokes;

    /// <summary>Releases the processor and the capture the canvas may hold.</summary>
    public void Dispose()
    {
        Processor.Dispose();
        Root.ReleaseMouseCapture();
        Canvas.ReleaseMouseCapture();
    }

    /// <summary>Creates a harness, runs a body on it and disposes it, so the body can return plain values to assert on after the dispatcher thread is left.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="body">The body.</param>
    /// <returns>The result of the body.</returns>
    internal static T Run<T>(Func<InkCanvasPenHarness, T> body)
    {
        var harness = new InkCanvasPenHarness();
        try
        {
            return body(harness);
        }
        finally
        {
            harness.Dispose();
        }
    }

    /// <summary>Sends a pen report.</summary>
    /// <param name="action">What happened to the pen.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="pressure">The pressure.</param>
    /// <param name="state">The pen state.</param>
    internal void Pen(HostPointerAction action, double x, double y, float pressure = DefaultPressure, HostPenState state = HostPenState.None)
    {
        Processor.Process(new(HostPointerDevice.Pen, action, 1, new(x, y), pressure, 0, 0, state, NextTime()));
    }

    /// <summary>Sends a touch report.</summary>
    /// <param name="id">The contact identifier.</param>
    /// <param name="action">What happened to the contact.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    internal void Touch(int id, HostPointerAction action, double x, double y)
    {
        Processor.Process(new(HostPointerDevice.Touch, action, id, new(x, y), 1, 0, 0, HostPenState.None, NextTime()));
    }

    /// <summary>Draws one stroke with the pen through the given points, with a pressure that grows along the way.</summary>
    /// <param name="state">The pen state.</param>
    /// <param name="points">The positions, of which the first is where the pen goes down.</param>
    internal void Stroke(HostPenState state, params Point[] points)
    {
        Pen(HostPointerAction.ProximityIn, points[0].X, points[0].Y, DefaultPressure, state);
        Pen(HostPointerAction.Down, points[0].X, points[0].Y, DefaultPressure, state);
        for (var index = 1; index < points.Length; index++)
        {
            Pen(HostPointerAction.Move, points[index].X, points[index].Y, DefaultPressure, state);
        }

        Pen(HostPointerAction.Up, points[^1].X, points[^1].Y, DefaultPressure, state);
        Pen(HostPointerAction.ProximityOut, points[^1].X, points[^1].Y, DefaultPressure, state);
    }

    /// <summary>Joins the log into one string.</summary>
    /// <returns>The entries separated by commas.</returns>
    internal string Joined() => string.Join(",", Log);

    /// <summary>Counts the entries of the log that equal a name.</summary>
    /// <param name="name">The entry.</param>
    /// <returns>The number of entries.</returns>
    internal int Count(string name)
    {
        var count = 0;
        foreach (var entry in Log)
        {
            if (entry == name)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Dispatches the mouse input that the processor promotes to the root element, as the host window does.</summary>
    /// <param name="name">The kind of input.</param>
    /// <param name="position">The position relative to the root element.</param>
    private void ForwardMouse(string name, Point position)
    {
        if (name == "down")
        {
            Canvas.DispatchPointerPressed(position);
        }
        else if (name == "move")
        {
            Canvas.DispatchPointerMoved(position);
        }
        else if (name == "up")
        {
            Canvas.DispatchPointerReleased(position);
        }
        else if (name == "cancel")
        {
            Canvas.DispatchPointerCanceled();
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

    /// <summary>An ink canvas that exposes its protected dynamic renderer and stylus plug-ins.</summary>
    internal sealed class ExposedInkCanvas : InkCanvas
    {
        /// <summary>Gets or sets the dynamic renderer of the canvas.</summary>
        internal DynamicRenderer? Renderer
        {
            get => DynamicRenderer;
            set => DynamicRenderer = value;
        }

        /// <summary>Gets the stylus plug-ins of the canvas.</summary>
        internal StylusPlugInCollection PlugIns => StylusPlugIns;

        /// <summary>Gets the presenter of the canvas.</summary>
        internal InkPresenter Presenter => InkPresenter;
    }
}
