// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks empty startup hints without relying on available workers.</summary>
public sealed partial class GtkFolderInitialDirectoryProbeTests
{
    /// <summary>Disposing an unconsumed empty result prevents it from being observed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyHintsCanBeDisposedBeforeConsumption()
    {
        using var probe = new GtkFolderInitialDirectoryProbe(string.Empty, string.Empty, null, string.Empty);
        probe.Dispose();
        await Assert.That(probe.TryTake(out var result)).IsFalse();
        await Assert.That(result).IsEmpty();
    }

    /// <summary>Empty hints with no client complete immediately even when both workers are occupied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyHintsCompleteImmediatelyWhenWorkersAreOccupied()
    {
        const int WorkerCount = 2;
        using var started = new CountdownEvent(WorkerCount);
        using var finished = new CountdownEvent(WorkerCount);
        using var release = new ManualResetEventSlim();
        var path = Path.GetTempPath();
        string BlockingRead(string candidate)
        {
            _ = started.Signal();
            try
            {
                _ = release.Wait(Timeout + Timeout + Timeout);
                return candidate;
            }
            finally
            {
                _ = finished.Signal();
            }
        }
        using var first = new GtkFolderInitialDirectoryProbe(path, string.Empty, null, path, BlockingRead);
        using var second = new GtkFolderInitialDirectoryProbe(path, string.Empty, null, path, BlockingRead);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            var resolverCalls = 0;
            var historyCalls = 0;
            var currentDirectoryError = ExceptionDispatchInfo.Capture(new DirectoryNotFoundException("working directory missing"));
            using var probe = new GtkFolderInitialDirectoryProbe(
                string.Empty,
                string.Empty,
                null,
                string.Empty,
                candidate =>
                {
                    _ = Interlocked.Increment(ref resolverCalls);
                    return candidate;
                },
                key =>
                {
                    _ = Interlocked.Increment(ref historyCalls);
                    return path;
                },
                currentDirectoryError);
            await Assert.That(probe.TryTake(out var result)).IsTrue();
            await Assert.That(result).IsEmpty();
            await Assert.That(probe.TryTake(out result)).IsFalse();
            await Assert.That(result).IsEmpty();
            await Assert.That(resolverCalls).IsEqualTo(0);
            await Assert.That(historyCalls).IsEqualTo(0);
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }
}
