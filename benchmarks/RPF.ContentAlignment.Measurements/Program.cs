// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace RPF.ContentAlignment.Measurements;

/// <summary>Measures bounded warmed public alignment and layout calls without a native host.</summary>
internal static class Program
{
    /// <summary>The number of alternating warmup layouts.</summary>
    private const int WarmupIterations = 256;

    /// <summary>The bounded number of layouts in each measured sample.</summary>
    private const int MeasuredIterations = 4096;

    /// <summary>The allocated control extent.</summary>
    private const double HostExtent = 100;

    /// <summary>The natural child extent.</summary>
    private const double ChildExtent = 20;

    /// <summary>Runs the current implementation and writes its actual allocation and timer receipt.</summary>
    private static void Main()
    {
        var child = new Border { Width = ChildExtent, Height = ChildExtent };
        var control = new UserControl { Content = child, HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Top };
        var available = new Size(HostExtent, HostExtent);
        var rectangle = new Rect(0, 0, HostExtent, HostExtent);
        RunLayout(control, available, in rectangle, WarmupIterations, true);
        var unchanged = Measure(control, available, in rectangle, MeasuredIterations, false);
        var changing = Measure(control, available, in rectangle, MeasuredIterations, true);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "measurement.json"), JsonSerializer.Serialize(new
        {
            runtime = Environment.Version.ToString(),
            iterations = MeasuredIterations,
            unchanged,
            changing,
            finalChildBounds = child.Bounds.ToString(),
            limits = "Actual managed public property and layout calls on one thread. Warmed current runtime only; "
                + "includes dependency-property, invalidation and layout costs. "
                + "No baseline speedup, physical desktop FPS, native host or Microsoft WPF comparison.",
        }));
    }

    /// <summary>Records thread allocations and monotonic elapsed ticks around the complete bounded operation.</summary>
    /// <param name="control">The current reusable content host.</param>
    /// <param name="available">The measured available size.</param>
    /// <param name="rectangle">The actual public arrange rectangle.</param>
    /// <param name="iterations">The bounded operation count.</param>
    /// <param name="change">Whether each operation changes both owner alignment values.</param>
    /// <returns>The observed bytes and elapsed ticks.</returns>
    private static Sample Measure(UserControl control, Size available, in Rect rectangle, int iterations, bool change)
    {
        var startBytes = GC.GetAllocatedBytesForCurrentThread();
        var startTicks = Stopwatch.GetTimestamp();
        RunLayout(control, available, in rectangle, iterations, change);
        var ticks = Stopwatch.GetTimestamp() - startTicks;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - startBytes;
        return new(bytes, ticks, Stopwatch.Frequency);
    }

    /// <summary>Exercises ordinary public setters, measurement and arrangement on the owner thread.</summary>
    /// <param name="control">The content control under observation.</param>
    /// <param name="available">The complete layout constraint.</param>
    /// <param name="rectangle">The client slot used for every iteration.</param>
    /// <param name="iterations">The finite number of layout operations.</param>
    /// <param name="change">Whether the operation alternates leading and trailing alignment.</param>
    private static void RunLayout(UserControl control, Size available, in Rect rectangle, int iterations, bool change)
    {
        for (var index = 0; index < iterations; index++)
        {
            if (change)
            {
                var trailing = (index & 1) != 0;
                control.HorizontalContentAlignment = trailing ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                control.VerticalContentAlignment = trailing ? VerticalAlignment.Bottom : VerticalAlignment.Top;
            }

            control.Measure(available);
            control.Arrange(rectangle);
        }
    }
}
