// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies measurement preparation adds no permanent ownership of released layout graphs.</summary>
public sealed partial class LayoutEntrypointTests
{
    /// <summary>The bounded number of collection attempts after dropping the positive root.</summary>
    private const int CollectionAttempts = 12;

    /// <summary>Holds the measured graph only for the explicit positive-root control.</summary>
    private static object? _lifetimeRoot;

    /// <summary>A released measured parent, child and resource dictionary collect while their owner thread remains alive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReleasedMeasuredGraphCollectsOnLiveIdleOwnerThread()
    {
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        WeakReference[] references = [];
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                references = CreateMeasuredWeakGraph();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                ready.Set();
            }

            _ = release.Wait(TimeSpan.FromSeconds(TimeoutSeconds));
        }) { IsBackground = true };
        thread.Start();
        var positive = false;
        var collected = false;
        var idleOwnerAlive = false;
        try
        {
            if (!ready.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
            {
                throw new TimeoutException("Measured graph setup did not complete.");
            }

            if (failure is not null)
            {
                throw new InvalidOperationException("Measured graph setup failed.", failure);
            }

            CollectWeakReferences();
            positive = HasMeasuredGraphRoot() && Array.TrueForAll(references, static value => value.IsAlive);
            ReleaseMeasuredGraph();
            for (var attempt = 0; attempt < CollectionAttempts && Array.Exists(references, static value => value.IsAlive); attempt++)
            {
                CollectWeakReferences();
            }

            collected = Array.TrueForAll(references, static value => !value.IsAlive);
            idleOwnerAlive = thread.IsAlive;
        }
        finally
        {
            ReleaseMeasuredGraph();
            release.Set();
            Join(thread);
        }

        await Assert.That(positive).IsTrue();
        await Assert.That(collected).IsTrue();
        await Assert.That(idleOwnerAlive).IsTrue();
    }

    /// <summary>Returns only weak references after the creating frame has fully unwound.</summary>
    /// <returns>Weak graph ownership probes with a separate explicit positive root.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateMeasuredWeakGraph()
    {
        var (element, resources, _) = CreateProbe();
        var parent = new Decorator { Child = element };
        Layout(parent);
        _lifetimeRoot = parent;
        return [new(parent), new(element), new(resources)];
    }

    /// <summary>Drops the independent held root without exposing its strong value to the collecting frame.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void ReleaseMeasuredGraph() => _lifetimeRoot = null;

    /// <summary>Reads root presence without returning a strong graph reference to the collecting frame.</summary>
    /// <returns>Whether the independent positive root remains installed.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static bool HasMeasuredGraphRoot() => _lifetimeRoot is not null;

    /// <summary>Exercises collection only inside the deliberate lifetime fixture.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Forced collections verify weak ownership after an independently held positive root is released.")]
    private static void CollectWeakReferences()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
