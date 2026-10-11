// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.Tracing;

namespace RPF.Dashboard.Benchmarks;

/// <summary>Marks UI allocation windows when an external trace enables this provider.</summary>
[EventSource(Name = "RPF-Dashboard-Workloads")]
public sealed class DashboardWorkloadEvents : EventSource
{
    /// <summary>The completed operation event identifier.</summary>
    private const int StopEvent = 2;

    /// <summary>Gets the process-wide marker provider.</summary>
    internal static DashboardWorkloadEvents Log { get; } = new();

    /// <summary>Marks the start of UI work.</summary>
    /// <param name="operation">The workload identifier.</param>
    /// <param name="sensorCount">The fleet size.</param>
    [Event(1, Level = EventLevel.Informational)]
    public void OperationStart(int operation, int sensorCount) => WriteEvent(1, operation, sensorCount);

    /// <summary>Marks the end of UI work.</summary>
    /// <param name="operation">The workload identifier.</param>
    /// <param name="sensorCount">The fleet size.</param>
    [Event(StopEvent, Level = EventLevel.Informational)]
    public void OperationStop(int operation, int sensorCount) => WriteEvent(StopEvent, operation, sensorCount);
}
