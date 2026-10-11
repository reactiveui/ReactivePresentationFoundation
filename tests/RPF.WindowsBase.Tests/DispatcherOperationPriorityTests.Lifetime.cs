// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks actual temporary-buffer retention on a live idle owner thread.</summary>
public sealed partial class DispatcherOperationPriorityTests
{
    /// <summary>Retired owners collect while a diagnostically witnessed cleared rental remains rooted on net8.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RetiredReprioritizedOwnersCollectWhileTheirThreadRemainsAlive()
    {
        List<(bool Condition, string Message)> observations = [];
        var ready = new ManualResetEventSlim();
        var release = new ManualResetEventSlim();
        PriorityLifeState? state = null;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                state = CreateRetiredPriorityOwners();
                ready.Set();
                if (!release.Wait(TimeSpan.FromSeconds(OwnerIdleSeconds)))
                {
                    throw new TimeoutException("The lifetime observer did not release the owner thread.");
                }

                ReturnLifeBuffer(state);
            }
            catch (Exception error)
            {
                failure = error;
                ready.Set();
            }
        }) { IsBackground = true };
        worker.Start();
        var joined = false;
        try
        {
            observations.Add((ready.Wait(TimeSpan.FromSeconds(TimeoutSeconds)), "ready.Wait(TimeSpan.FromSeconds(TimeoutSeconds)) IsTrue "));
            observations.Add((failure is null, "failure IsNull "));
            observations.Add((state is not null, "state IsNotNull "));
            if (state is not null)
            {
                CollectPriorityOwners();
                observations.Add((PriorityOwnersAlive(state) == (true, true), "PriorityOwnersAlive(state) IsEqualTo (true, true)"));
                state.Positive = null;
                for (var index = 0; index < CollectionAttempts && PriorityOwnersAlive(state) != (false, false); index++)
                {
                    CollectPriorityOwners();
                }

                observations.Add((worker.IsAlive, "worker.IsAlive IsTrue "));
                observations.Add((PriorityOwnersAlive(state) == (false, false), "PriorityOwnersAlive(state) IsEqualTo (false, false)"));
            }
        }
        finally
        {
            release.Set();
            joined = worker.Join(TimeSpan.FromSeconds(TimeoutSeconds));
            if (joined)
            {
                ready.Dispose();
                release.Dispose();
            }
        }

        observations.Add((joined, "joined IsTrue "));
        observations.Add((failure is null, "failure IsNull "));
        await AssertPriorityLifetimeObservations(observations);
    }

    /// <summary>Checks the completed synchronous lifetime observations.</summary>
    /// <param name="observations">The captured conditions and their original messages.</param>
    /// <returns>The completed assertions.</returns>
    private static async Task AssertPriorityLifetimeObservations(List<(bool Condition, string Message)> observations)
    {
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Returns only weak observations, an explicit positive root and optional rental.</summary>
    /// <returns>The owner-free observation state.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static PriorityLifeState CreateRetiredPriorityOwners()
    {
        var dispatcher = new Dispatcher();
        var owner = new PriorityCallbackOwner();
        var prefix = dispatcher.BeginInvoke(owner.Invoke, DispatcherPriority.Normal);
        var target = dispatcher.BeginInvoke(owner.Invoke, DispatcherPriority.Inactive);
#if !NET9_0_OR_GREATER
        var buffer = HoldWitnessedPriorityBuffer(() =>
        {
            target.Priority = DispatcherPriority.Send;
            target.Priority = DispatcherPriority.Inactive;
        });
#else
        target.Priority = DispatcherPriority.Send;
        target.Priority = DispatcherPriority.Inactive;
#endif
        _ = prefix.Abort();
        _ = target.Abort();
        dispatcher.Pump();
        var state = new PriorityLifeState(new(dispatcher), new(owner)) { Positive = (dispatcher, owner) };
#if !NET9_0_OR_GREATER
        // Actual reuse is a required observation, not an ArrayPool guarantee; diagnostic IDs are runtime-qualified.
        state.Buffer = buffer;
#endif
        return state;
    }

    /// <summary>Releases the deliberate rental control after observation ends.</summary>
    /// <param name="state">The observation state.</param>
    private static void ReturnLifeBuffer(PriorityLifeState state)
    {
#if !NET9_0_OR_GREATER
        var buffer = ((DispatcherOperation, long, long)[]?)state.Buffer;
        if (buffer is not null)
        {
            System.Buffers.ArrayPool<(DispatcherOperation, long, long)>.Shared.Return(buffer, clearArray: true);
        }
#endif
        state.Buffer = null;
    }

    /// <summary>Reads weak roots in a returned frame before the next collection.</summary>
    /// <param name="state">The weak observation state.</param>
    /// <returns>Current dispatcher and callback liveness.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (bool Dispatcher, bool Callback) PriorityOwnersAlive(PriorityLifeState state) =>
        (state.Dispatcher.TryGetTarget(out _), state.Callback.TryGetTarget(out _));

    /// <summary>Collects outside all allocation counters with the owner thread still alive.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Positive-rooted lifetime observations require collection while the owner thread remains alive.")]
    private static void CollectPriorityOwners()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Retains only explicit observation/control roots.</summary>
    /// <param name="dispatcher">The weak dispatcher reference.</param>
    /// <param name="callback">The weak callback owner reference.</param>
    private sealed class PriorityLifeState(WeakReference<Dispatcher> dispatcher, WeakReference<PriorityCallbackOwner> callback)
    {
        /// <summary>Gets the dispatcher weak observation.</summary>
        internal WeakReference<Dispatcher> Dispatcher { get; } = dispatcher;

        /// <summary>Gets the callback weak observation.</summary>
        internal WeakReference<PriorityCallbackOwner> Callback { get; } = callback;

        /// <summary>Gets or sets the deliberate positive root.</summary>
        internal object? Positive { get; set; }

        /// <summary>Gets or sets the deliberately retained real rental.</summary>
        internal object? Buffer { get; set; }
    }

    /// <summary>Provides a real bound callback owner for retention checks.</summary>
    private sealed class PriorityCallbackOwner
    {
        /// <summary>Stores actual callback activity on the retained owner.</summary>
        private int _calls;

        /// <summary>Provides the callback whose ownership is being observed.</summary>
        internal void Invoke() => _calls++;
    }
}
