// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace DesktopControlLab;

/// <summary>Measures bounded commands and observes actual frozen versus mutable worker reads.</summary>
public sealed partial class MediaViewportLabWindow
{
    /// <summary>The exact bounded mutation/layout observation template.</summary>
    private static readonly CompositeFormat ScenarioFormat = CompositeFormat.Parse(
        "Completed {0} updates in {1:F1} ms wall time. Mutation + UpdateLayout mean {2:F3} ms; " +
        "p95 {3:F3} ms; max {4:F3} ms. Scoped UI allocations {5:N1} KiB; approximate process managed allocations " +
        "over the same sample intervals {6:N1} KiB. Rendering and GPU completion are outside these timings.");

    /// <summary>The exact frozen/mutable worker observation template.</summary>
    private static readonly CompositeFormat WorkerFormat = CompositeFormat.Parse(
        "Worker {0}: frozen mesh read succeeded ({1} vertices, width {2:F1}); mutable rotation read {3}. " +
        "Report returned to owner thread.");

    /// <summary>Starts 120 owner-thread mutation/layout samples; scene replacement is optional.</summary>
    /// <param name="replaceResources">Whether to replace 48 or 96-instance scene resources every twelve updates.</param>
    public void StartScenario(bool replaceResources)
    {
        VerifySessionOpen();
        StopScenario();
        SetAnimation(false);
        VerifySessionOpen();
        _replaceResources = replaceResources;
        _step = 0;
        _scenarioThreadBytes = 0;
        _scenarioProcessBytes = 0;
        _runClock.Restart();
        _runStatus.Text = "Running 120 scheduled scene/layout updates…";
        VerifySessionOpen();
        _runTimer.Start();
    }

    /// <summary>Stops scheduled mutation and invalidates any pending background report.</summary>
    public void StopScenario()
    {
        VerifyAccess();
        _runTimer.Stop();
        _runClock.Stop();
        _ = Interlocked.Increment(ref _generation);
    }

    /// <summary>Reads a frozen mesh on a worker and observes rejection of a mutable cross-thread read.</summary>
    public void StartThreadScenario()
    {
        VerifySessionOpen();
        StopScenario();
        var generation = Volatile.Read(ref _generation);
        var mesh = _sharedMesh ?? throw new InvalidOperationException("Create a scene first.");
        var rotation = _rotation;
        var dispatcher = Dispatcher;
        var weakWindow = new WeakReference<MediaViewportLabWindow>(this);
        _runStatus.Text = "Reading a frozen shared mesh on a worker…";
        _ = Task.Run(() => ObserveWorker(mesh, rotation, dispatcher, weakWindow, generation));
    }

    /// <summary>Checks a real mutable owner-bound read and reports whether it is rejected.</summary>
    /// <param name="rotation">The owner-thread mutable rotation.</param>
    /// <returns>Whether its foreign-thread read throws the expected exception.</returns>
    private static bool MutableReadRejected(AxisAngleRotation3D rotation)
    {
        try
        {
            _ = rotation.Angle;
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Reads actual frozen geometry and preserves the original foreign-thread observation.</summary>
    /// <param name="mesh">The frozen shared mesh.</param>
    /// <param name="rotation">The mutable owner-bound rotation.</param>
    /// <returns>The measured worker observation or actual failure text.</returns>
    private static string ReadWorkerObservation(MeshGeometry3D mesh, AxisAngleRotation3D rotation)
    {
        try
        {
            var bounds = mesh.Bounds;
            var rejected = MutableReadRejected(rotation);
            return string.Format(
                CultureInfo.InvariantCulture,
                WorkerFormat,
                Environment.CurrentManagedThreadId,
                mesh.Positions.Count,
                bounds.SizeX,
                rejected ? "rejected" : "unexpectedly allowed");
        }
        catch (Exception error)
        {
            return $"Worker observation failed: {error.GetType().Name}: {error.Message}";
        }
    }

    /// <summary>Posts a real worker result only while its weak owner and scenario generation remain current.</summary>
    /// <param name="mesh">The frozen shared mesh.</param>
    /// <param name="rotation">The owner-bound rotation.</param>
    /// <param name="dispatcher">The original owner dispatcher.</param>
    /// <param name="weakWindow">The nonretaining report recipient.</param>
    /// <param name="generation">The captured scenario generation.</param>
    private static void ObserveWorker(
        MeshGeometry3D mesh,
        AxisAngleRotation3D rotation,
        Dispatcher dispatcher,
        WeakReference<MediaViewportLabWindow> weakWindow,
        int generation)
    {
        var result = ReadWorkerObservation(mesh, rotation);
        if (!weakWindow.TryGetTarget(out var window) || Volatile.Read(ref window._closed) != 0 || generation != Volatile.Read(ref window._generation))
        {
            return;
        }

        try
        {
            _ = dispatcher.BeginInvoke((Action)(() =>
            {
                if (!weakWindow.TryGetTarget(out var owner) || Volatile.Read(ref owner._closed) != 0 || generation != Volatile.Read(ref owner._generation))
                {
                    return;
                }

                owner.VerifyAccess();
                owner._runStatus.Text = result;
            }));
        }
        catch (InvalidOperationException)
        {
            // The owner dispatcher has shut down.
        }
    }

    /// <summary>Measures one scheduled mutation/layout interval and accumulates its actual counters.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The actual event arguments.</param>
    private void AdvanceScenario(object? sender, EventArgs args)
    {
        if (Volatile.Read(ref _closed) != 0)
        {
            StopScenario();
            return;
        }

        var threadBefore = GC.GetAllocatedBytesForCurrentThread();
        var processBefore = GC.GetTotalAllocatedBytes(false);
        var start = Stopwatch.GetTimestamp();
        try
        {
            MutateScenario();
        }
        catch (Exception error)
        {
            StopScenario();
            _runStatus.Text = $"Scenario stopped: {error.GetType().Name}: {error.Message}";
            return;
        }

        _workMilliseconds[_step] = (Stopwatch.GetTimestamp() - start) * (double)MillisecondsPerSecond / Stopwatch.Frequency;
        _scenarioThreadBytes += GC.GetAllocatedBytesForCurrentThread() - threadBefore;
        _scenarioProcessBytes += GC.GetTotalAllocatedBytes(false) - processBefore;
        _step++;
        if (_step != _workMilliseconds.Length)
        {
            return;
        }

        CompleteScenario();
    }

    /// <summary>Applies the configured geometry, camera and layout mutations within the measured command interval.</summary>
    private void MutateScenario()
    {
        _rotation.Angle = (_step * DegreesPerStep) % FullRotationDegrees;
        if (_replaceResources && _step % ResourceReplacementInterval == 0)
        {
            ReplaceScene(_step % ResourceReplacementCycle == 0 ? AlternateSceneCount : DefaultSceneCount);
        }

        if (_step % CameraUpdateInterval == 0)
        {
            ToggleProjection();
        }

        if (_step % LayoutUpdateInterval == 0)
        {
            ToggleViewportLayout();
        }

        UpdateLayout();
    }

    /// <summary>Completes bounded interval statistics without treating scheduled work as rendered frames.</summary>
    private void CompleteScenario()
    {
        const double Percentile = 0.95;
        _runTimer.Stop();
        _runClock.Stop();
        Array.Sort(_workMilliseconds);
        var total = 0D;
        foreach (var milliseconds in _workMilliseconds)
        {
            total += milliseconds;
        }

        var mean = total / _workMilliseconds.Length;
        var percentileIndex = (int)Math.Ceiling(Percentile * _workMilliseconds.Length) - 1;
        _runStatus.Text = string.Format(
            CultureInfo.InvariantCulture,
            ScenarioFormat,
            _step,
            _runClock.Elapsed.TotalMilliseconds,
            mean,
            _workMilliseconds[percentileIndex],
            _workMilliseconds[^1],
            _scenarioThreadBytes / (double)BytesPerKibibyte,
            _scenarioProcessBytes / (double)BytesPerKibibyte);
    }
}
