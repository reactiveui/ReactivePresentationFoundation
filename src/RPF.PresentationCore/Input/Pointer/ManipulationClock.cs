// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Input;

namespace RPF.Presentation.Input;

/// <summary>
/// The clock and the frame source of the manipulation system. WPF drives a manipulation from the rendering notification and its inertia from a
/// timer, both read the time of the system. This type is an RPF addition without a WPF counterpart: it lets a host or a test replace the clock
/// and report a frame by hand, which runs what one rendering notification and one inertia timer tick run.
/// </summary>
public static class ManipulationClock
{
    /// <summary>Stores the replacement of the clock of the calling thread.</summary>
    [ThreadStatic]
    private static Func<long>? _source;

    /// <summary>Replaces the clock of the calling thread, or restores the system clock.</summary>
    /// <param name="source">The function that reads the time in units of 100 nanoseconds, or null to read the system clock.</param>
    public static void SetSource(Func<long>? source) => _source = source;

    /// <summary>
    /// Reports one frame to the manipulations of the calling thread: the manipulation devices that follow the frame rate process their manipulators,
    /// and the running inertia advances. This is what a rendering notification and the inertia timer do when the application runs.
    /// </summary>
    public static void ReportFrame() => ManipulationDevice.ReportFrameToAll();

    /// <summary>Reads the clock of the manipulation processors.</summary>
    /// <returns>The time in units of 100 nanoseconds.</returns>
    internal static long GetCurrentTimestamp() =>
        _source is null ? (long)(Stopwatch.GetTimestamp() * (TimeSpan.TicksPerSecond / (double)Stopwatch.Frequency)) : _source();
}
