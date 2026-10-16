// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using RPF.Samples.LayoutControlLab;
using G = RPF.Samples.LayoutControlLab.LayoutSceneGeometry;

namespace RPF.ControlLayoutDispatch.Measure;

/// <summary>Measures synchronous layout requests and allocation controls on their actual owner thread.</summary>
internal static class Program
{
    /// <summary>The repeated steady-state operation count.</summary>
    private const int Iterations = 4096;

    /// <summary>The first-layout request count and warm-up count.</summary>
    private const int ColdIterations = 256;

    /// <summary>The positive allocation control's payload length.</summary>
    private const int PositivePayload = 64;

    /// <summary>The default value for the ordinary property-read control.</summary>
    private const int DefaultValue = 7;

    /// <summary>The independent property used by the ordinary read control.</summary>
    private static readonly DependencyProperty SampleProperty =
        DependencyProperty.Register("ControlLayoutAllocation", typeof(int), typeof(Control), new(DefaultValue));

    /// <summary>Runs bounded allocation and CPU diagnostics without asynchronous thread changes.</summary>
    /// <param name="args">Optional host arguments, unused by these fixed measurement scenes.</param>
    /// <returns>Zero after all actual observations have been emitted.</returns>
    [SuppressMessage("Style", "SST1449", Justification = "JSON on standard output is the measurement tool's result contract.")]
    private static int Main(string[] args)
    {
        _ = args;
        var ordinary = new DependencyObject();
        var control = new Control();
        var custom = new LayoutProbeControl();
        var template = new Control();
        var templateChild = new Border { Width = G.SmallWidth, Height = G.SmallHeight };
        var factoryCalls = 0;
        template.Template = new()
        {
            Factory = _ =>
            {
                factoryCalls++;
                return templateChild;
            },
        };
        _ = Stopwatch.GetTimestamp();
        var rows = new[]
        {
            Measure("DO.ctor", Iterations, static () => GC.KeepAlive(new DependencyObject())),
            Measure("DO.GetValue", Iterations, () => GC.KeepAlive(ordinary.GetValue(SampleProperty))),
            Measure("Control.ctor", Iterations, static () => GC.KeepAlive(new Control())),
            Measure("Control.cold-layout-including-ctor", ColdIterations, static () => Layout(new())),
            Measure("Control.cached", Iterations, () => Layout(control)),
            Measure("Control.invalidated", Iterations, () => InvalidateAndLayout(control)),
            Measure("Canonical.cached", Iterations, () => Layout(custom)),
            Measure("Canonical.invalidated", Iterations, () => InvalidateAndLayout(custom)),
            Measure("Template.cached", Iterations, () => Layout(template)),
            Measure("Template.invalidated", Iterations, () => InvalidateAndLayout(template)),
            Measure("Positive.byte-array", Iterations, static () => GC.KeepAlive(new byte[PositivePayload])),
        };
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            ownerThread = Environment.CurrentManagedThreadId,
            stopwatchFrequency = Stopwatch.Frequency,
            rows,
            custom.MeasureCalls,
            custom.ArrangeCalls,
            template = new { factoryCalls, childDesired = templateChild.DesiredSize, childRendered = templateChild.RenderSize },
            scope = "Per-run synchronous owner-thread allocations; CPU timing is diagnostic and canonical callbacks perform different work before repair.",
        }));
        return 0;
    }

    /// <summary>Measures after warming the same operation, with delegate creation outside the measured interval.</summary>
    /// <param name="name">The actual operation's name.</param>
    /// <param name="iterations">The bounded operation count.</param>
    /// <param name="operation">The operation performed on its owner thread.</param>
    /// <returns>Actual allocation, timing and thread observations.</returns>
    private static object Measure(string name, int iterations, Action operation)
    {
        for (var index = 0; index < ColdIterations; index++)
        {
            operation();
        }

        var ownerThread = Environment.CurrentManagedThreadId;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++)
        {
            operation();
        }

        var elapsedTicks = Stopwatch.GetTimestamp() - started;
        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, iterations, allocatedBytes, bytesPerOperation = (double)allocatedBytes / iterations, elapsedTicks, ownerThread, completedThread = Environment.CurrentManagedThreadId };
    }

    /// <summary>Invalidates one actual measurement request before doing normal layout.</summary>
    /// <param name="control">The owner-thread control.</param>
    private static void InvalidateAndLayout(Control control)
    {
        control.InvalidateMeasure();
        Layout(control);
    }

    /// <summary>Runs the same normal public layout allocation used by the rendering scene.</summary>
    /// <param name="control">The owner-thread control.</param>
    private static void Layout(Control control)
    {
        control.Measure(new(G.SlotWidth, G.SlotHeight));
        control.Arrange(new(G.SlotX, G.SlotY, G.SlotWidth, G.SlotHeight));
    }
}
