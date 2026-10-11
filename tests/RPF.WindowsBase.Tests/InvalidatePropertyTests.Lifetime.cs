// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Observes explicit refresh lifetime on an idle, still-live owner thread.</summary>
public sealed partial class InvalidatePropertyTests
{
    /// <summary>Success, no-op, nested and exceptional refreshes release completed targets and payloads.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task CompletedInvalidationsReleaseOwnersOnLiveThread()
    {
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var state = new LifetimeState();
        var worker = new Thread(() =>
        {
            try
            {
                PrepareLifetime(state);
            }
            catch (Exception exception)
            {
                state.Failure = exception;
            }
            finally
            {
                ready.Set();
            }

            _ = release.Wait(TimeSpan.FromSeconds(TimeoutSeconds));
            GC.KeepAlive(state.Root);
        }) { IsBackground = true };
        worker.Start();
        bool reachedIdle;
        bool completed;
        bool alive;
        bool positiveRetained;
        bool positiveReleased;
        bool joined;
        var released = new List<bool>();
        try
        {
            reachedIdle = ready.Wait(TimeSpan.FromSeconds(TimeoutSeconds));
            completed = state.Failure is null && state.Completed is not null;
            CollectCompletedInvalidations();
            alive = worker.IsAlive;
            if (state.Completed is { } references)
            {
                foreach (var reference in references)
                {
                    released.Add(!IsRetained(reference));
                }
            }

            positiveRetained = state.Positive is not null && IsRetained(state.Positive);
            state.Root = null;
            CollectCompletedInvalidations();
            positiveReleased = state.Positive is not null && !IsRetained(state.Positive);
        }
        finally
        {
            release.Set();
            joined = worker.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        }

        await AssertInvalidationLifetime(state, released, (reachedIdle, completed, alive, positiveRetained, positiveReleased, joined));
    }

    /// <summary>Checks observations after the synchronous lifetime scenario and worker join.</summary>
    /// <param name="state">The completed exit controls.</param>
    /// <param name="released">The captured weak observations.</param>
    /// <param name="observed">The captured lifetime and worker conditions.</param>
    /// <returns>The completed assertions.</returns>
    private static async Task AssertInvalidationLifetime(
        LifetimeState state,
        List<bool> released,
        (bool Ready, bool Completed, bool Alive, bool Retained, bool Released, bool Joined) observed)
    {
        await Assert.That(observed.Ready).IsTrue().Because("The invalidation worker must reach its idle boundary.");
        await Assert.That(observed.Completed).IsTrue().Because("Every real invalidation exit must finish before collection.");
        foreach (var exitControl in state.ExitControls)
        {
            await Assert.That(exitControl).IsTrue().Because("The exceptional lifetime control must actually throw.");
        }

        await Assert.That(observed.Alive).IsTrue().Because("Collection must occur while the publication thread remains alive.");
        foreach (var observation in released)
        {
            await Assert.That(observation).IsTrue().Because("Completed explicit refresh must release its owner and independent payload.");
        }

        await Assert.That(observed.Retained).IsTrue().Because("An explicit positive owner root must remain alive.");
        await Assert.That(observed.Released).IsTrue().Because("Removing the positive root must permit collection on the same live thread.");
        await Assert.That(observed.Joined).IsTrue().Because("The background observation worker must exit within the bound.");
    }

    /// <summary>Moves setup temporaries outside the idle worker stack frame.</summary>
    /// <param name="state">The synchronized observations.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void PrepareLifetime(LifetimeState state)
    {
        var references = new List<WeakReference<object>>();
        var exitControls = new List<bool>();
        foreach (var path in new[] { "success", "noop", "nested", "throw" })
        {
            exitControls.Add(CreateCompletedInvalidation(path, references));
        }

        state.ExitControls = exitControls.ToArray();
        state.Completed = references.ToArray();
        state.Root = new Owner();
        state.Positive = new(state.Root);
    }

    /// <summary>Completes one actual public entry without retaining its target in the observing thread.</summary>
    /// <param name="path">The requested exit.</param>
    /// <param name="references">Only weak observations leave the allocation frame.</param>
    /// <returns>Whether the exceptional exit matches its control.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool CreateCompletedInvalidation(string path, List<WeakReference<object>> references)
    {
        var owner = new Owner();
        var payload = new object();
        owner.SetValue(Owner.PayloadProperty, payload);
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.Coercing = path switch
        {
            "success" => static _ => Constraint,
            "nested" => _ =>
            {
                owner.InvalidateProperty(Owner.ValueProperty);
                return Outer;
            },
            "throw" => static _ => throw new InvalidOperationException("Expected explicit refresh cleanup."),
            _ => static value => value,
        };
        var failure = Capture(() => owner.InvalidateProperty(Owner.ValueProperty));
        var exitControl = (failure is InvalidOperationException) == (path == "throw");
        references.Add(new(owner));
        references.Add(new(payload));
        return exitControl;
    }

    /// <summary>Collects outside all allocation and successful weak-target-read stack frames.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Forced collection measures transient publication retention while the owner thread stays alive.")]
    private static void CollectCompletedInvalidations()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Prevents successful weak reads from extending a target's observing lifetime.</summary>
    /// <param name="reference">The weak observation.</param>
    /// <returns>Whether it remains live.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsRetained(WeakReference<object> reference) => reference.TryGetTarget(out _);

    /// <summary>Shares only weak completed observations and one explicit positive root.</summary>
    private sealed class LifetimeState
    {
        /// <summary>Gets or sets synchronous exceptional-exit observations.</summary>
        internal bool[] ExitControls { get; set; } = [];

        /// <summary>Gets or sets the completed weak observations.</summary>
        internal WeakReference<object>[]? Completed { get; set; }

        /// <summary>Gets or sets the deliberate positive root.</summary>
        internal object? Root { get; set; }

        /// <summary>Gets or sets the positive weak observation.</summary>
        internal WeakReference<object>? Positive { get; set; }

        /// <summary>Gets or sets a real setup failure.</summary>
        internal Exception? Failure { get; set; }
    }
}
