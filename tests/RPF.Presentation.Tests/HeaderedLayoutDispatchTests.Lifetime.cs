// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks retained header layout does not add an owner or generated-container root.</summary>
public sealed partial class HeaderedLayoutDispatchTests
{
    /// <summary>The bounded number of forced full collections.</summary>
    private const int CollectionAttempts = 12;

    /// <summary>The bound on the owner thread waiting while the observer runs its full collections, which take longer than the ordinary wait on a loaded machine.</summary>
    private const int CollectionWaitSeconds = 300;

    /// <summary>Released owner and generated container collect while their physical owner thread remains alive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReleasedOwnerAndGeneratedContainerCollectWithHeldPositiveControl()
    {
        var state = new LifetimeState();
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var released = new ManualResetEventSlim();
        using var finish = new ManualResetEventSlim();
        var thread = new Thread(() => RunLifetimeWorker(state, ready, release, released, finish)) { IsBackground = true };
        thread.Start();
        (bool Held, bool Collected) observed;
        bool joined;
        try
        {
            observed = ObserveLifetime(state, thread, ready, release, released);
        }
        finally
        {
            release.Set();
            finish.Set();
            joined = thread.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        }

        await Assert.That(observed.Held && observed.Collected && joined && state.Failure is null).IsTrue();
    }

    /// <summary>Creates an actual generated container in a completed frame.</summary>
    /// <param name="state">The only state passed to the observer.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CaptureLifetime(LifetimeState state)
    {
        var owner = GeneratedOwner();
        _ = owner.Items.Add(new());
        Layout(owner);
        state.Owner = new(owner);
        state.Container = new(owner.Host.VisualChildren[0]);
        state.Header = new(owner.Header ?? throw new InvalidOperationException("Header lifetime control is missing."));
        state.HeldOwner = owner;
    }

    /// <summary>Clears the sole positive-control root in a completed frame.</summary>
    /// <param name="state">The explicit strong and weak observations.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReleaseLifetime(LifetimeState state) => state.HeldOwner = null;

    /// <summary>Keeps the physical owner alive with no layout work during collection.</summary>
    /// <param name="state">The actual owner observations.</param>
    /// <param name="ready">Signals completed creation.</param>
    /// <param name="release">Requests releasing the positive control.</param>
    /// <param name="released">Signals completed release.</param>
    /// <param name="finish">Keeps the owner idle until observations finish.</param>
    private static void RunLifetimeWorker(LifetimeState state, ManualResetEventSlim ready, ManualResetEventSlim release, ManualResetEventSlim released, ManualResetEventSlim finish)
    {
        try
        {
            CaptureLifetime(state);
            ready.Set();
            if (!release.Wait(TimeSpan.FromSeconds(CollectionWaitSeconds)))
            {
                throw new TimeoutException("Headered owner release was not requested.");
            }

            ReleaseLifetime(state);
            released.Set();
            if (!finish.Wait(TimeSpan.FromSeconds(CollectionWaitSeconds)))
            {
                throw new TimeoutException("Headered owner observation did not complete.");
            }
        }
        catch (Exception failure)
        {
            state.Failure = failure;
        }
        finally
        {
            ready.Set();
            released.Set();
        }
    }

    /// <summary>Performs a finite collection protocol without retrieving weak targets.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Actual released-owner lifetime uses finite forced collections with a held-root positive control.")]
    private static void CollectReleasedHeadered()
    {
        for (var attempt = 0; attempt < CollectionAttempts; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    /// <summary>Certifies held and released observations on the same still-live owner thread.</summary>
    /// <param name="state">The original strong and weak observations.</param>
    /// <param name="thread">The live owner thread.</param>
    /// <param name="ready">Signals completed creation.</param>
    /// <param name="release">Requests releasing the positive control.</param>
    /// <param name="released">Signals completed release.</param>
    /// <returns>The actual held and released states.</returns>
    [SuppressMessage("Maintainability", "CA1508", Justification = "The physical worker can publish a new failure between the two synchronization waits.")]
    private static (bool Held, bool Collected) ObserveLifetime(LifetimeState state, Thread thread, ManualResetEventSlim ready, ManualResetEventSlim release, ManualResetEventSlim released)
    {
        if (!ready.Wait(TimeSpan.FromSeconds(TimeoutSeconds)) || state.Failure is not null)
        {
            return default;
        }

        CollectReleasedHeadered();
        var held = state.Owner is { IsAlive: true } && state.Container is { IsAlive: true } && state.Header is { IsAlive: true };
        release.Set();
        if (!released.Wait(TimeSpan.FromSeconds(TimeoutSeconds)) || state.Failure is not null)
        {
            return (held, false);
        }

        CollectReleasedHeadered();
        return (held, thread.IsAlive && state.Owner is { IsAlive: false } && state.Container is { IsAlive: false } && state.Header is { IsAlive: false });
    }

    /// <summary>Stores only explicit collection controls across physical threads.</summary>
    private sealed class LifetimeState
    {
        /// <summary>Gets or sets the weak owner observation.</summary>
        public WeakReference? Owner { get; set; }

        /// <summary>Gets or sets the weak generated-container observation.</summary>
        public WeakReference? Container { get; set; }

        /// <summary>Gets or sets the weak header observation.</summary>
        public WeakReference? Header { get; set; }

        /// <summary>Gets or sets the sole strong positive control.</summary>
        public object? HeldOwner { get; set; }

        /// <summary>Gets or sets an unexpected owner-thread failure.</summary>
        public Exception? Failure { get; set; }
    }
}
