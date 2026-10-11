// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks nonblocking GTK launch identity preparation.</summary>
public sealed class GtkRecentLaunchPreparationTests
{
    /// <summary>Pending work is scheduled once and publishes a defensively copied result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingWorkDoesNotBlockAndStartsOnce()
    {
        Action? pending = null;
        var schedules = 0;
        var source = new[] { "/app", "host-option" };
        var preparation = new GtkRecentLaunchPreparation(() => source, work =>
        {
            schedules++;
            pending = work;
        });
        preparation.Start();
        preparation.Start();
        await Assert.That(schedules).IsEqualTo(1);
        await Assert.That(preparation.TryGet()).IsNull();
        pending!();
        source[0] = "changed source";
        var first = preparation.TryGet()!;
        first[0] = "changed";
        preparation.Start();
        await Assert.That(schedules).IsEqualTo(1);
        await Assert.That(preparation.TryGet()![0]).IsEqualTo("/app");
    }

    /// <summary>A later dialog retries a failed read while each pending read remains unique.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedReadCanBeRetriedWithoutOverlappingWorkers()
    {
        const int ExpectedAttempts = 2;
        Action? pending = null;
        var schedules = 0;
        var attempts = 0;
        var preparation = new GtkRecentLaunchPreparation(
            () =>
            {
                attempts++;
                return attempts == 1 ? null : ["/app"];
            },
            work =>
            {
                schedules++;
                pending = work;
            });
        preparation.Start();
        preparation.Start();
        await Assert.That(schedules).IsEqualTo(1);
        pending!();
        await Assert.That(preparation.TryGet()).IsNull();
        preparation.Start();
        preparation.Start();
        await Assert.That(schedules).IsEqualTo(ExpectedAttempts);
        pending!();
        await Assert.That(preparation.TryGet()![0]).IsEqualTo("/app");
        preparation.Start();
        await Assert.That(schedules).IsEqualTo(ExpectedAttempts);
    }

    /// <summary>A scheduling failure permits a later dialog to retry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedScheduleCanBeRetried()
    {
        var attempts = 0;
        var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], work =>
        {
            attempts++;
            if (attempts == 1)
            {
                throw new ThreadStateException();
            }

            work();
        });
        preparation.Start();
        await Assert.That(preparation.TryGet()).IsNull();
        preparation.Start();
        await Assert.That(preparation.TryGet()![0]).IsEqualTo("/app");
    }

    /// <summary>A stalled reader cannot start overlapping background reads.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedReaderDoesNotStartAnotherWorker()
    {
        const int TimeoutSeconds = 5;
        const int StartCalls = 10;
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var reads = 0;
        var preparation = new GtkRecentLaunchPreparation(() =>
        {
            _ = Interlocked.Increment(ref reads);
            entered.Set();
            release.Wait();
            return ["/app"];
        });
        try
        {
            preparation.Start();
            await Assert.That(entered.Wait(TimeSpan.FromSeconds(TimeoutSeconds))).IsTrue();
            for (var index = 0; index < StartCalls; index++)
            {
                preparation.Start();
            }

            await Assert.That(Volatile.Read(ref reads)).IsEqualTo(1);
            await Assert.That(preparation.TryGet()).IsNull();
        }
        finally
        {
            release.Set();
        }

        var completed = SpinWait.SpinUntil(() => preparation.TryGet() is not null, TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(completed).IsTrue();
    }

    /// <summary>An unavailable identity leaves the caller free to use its fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnavailableIdentityStaysUnavailable()
    {
        var preparation = new GtkRecentLaunchPreparation(static () => null, static work => work());
        preparation.Start();
        await Assert.That(preparation.TryGet()).IsNull();
    }

    /// <summary>A failed optional read or scheduler does not fail the caller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailuresLeaveFallbackAvailable()
    {
        var attempts = 0;
        var readFailure = new GtkRecentLaunchPreparation(
            () =>
            {
                attempts++;
                return attempts == 1 ? throw new InvalidOperationException() : ["/app"];
            },
            static work => work());
        var scheduleFailure = new GtkRecentLaunchPreparation(static () => ["/app"], static _ => throw new ThreadStateException());
        readFailure.Start();
        scheduleFailure.Start();
        await Assert.That(readFailure.TryGet()).IsNull();
        await Assert.That(scheduleFailure.TryGet()).IsNull();
        readFailure.Start();
        await Assert.That(readFailure.TryGet()![0]).IsEqualTo("/app");
    }

    /// <summary>The Native AOT fixture can discover its own executable without retaining test arguments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeAotProcessIdentityIsAvailable()
    {
        if (!OperatingSystem.IsLinux() || RuntimeFeature.IsDynamicCodeSupported)
        {
            Skip.Test("Run on Linux with Native AOT.");
            return;
        }

        var prefix = GtkRecentLaunchPreparation.ReadCurrent();
        await Assert.That(prefix).IsNotNull();
        await Assert.That(prefix!.Length).IsEqualTo(1);
        await Assert.That(prefix[0]).IsEqualTo(Environment.ProcessPath);
    }
}
