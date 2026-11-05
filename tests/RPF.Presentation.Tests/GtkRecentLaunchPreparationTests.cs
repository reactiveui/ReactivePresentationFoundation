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
        await Assert.That(preparation.TryGet()![0]).IsEqualTo("/app");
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
        var readFailure = new GtkRecentLaunchPreparation(static () => throw new InvalidOperationException(), static work => work());
        var scheduleFailure = new GtkRecentLaunchPreparation(static () => ["/app"], static _ => throw new ThreadStateException());
        readFailure.Start();
        scheduleFailure.Start();
        await Assert.That(readFailure.TryGet()).IsNull();
        await Assert.That(scheduleFailure.TryGet()).IsNull();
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
