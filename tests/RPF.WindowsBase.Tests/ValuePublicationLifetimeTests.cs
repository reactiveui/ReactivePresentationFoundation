// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks transient publication lifetimes while the originating thread remains alive.</summary>
[NotInParallel]
public sealed class ValuePublicationLifetimeTests
{
    /// <summary>Bounds synchronization without depending on thread-pool reuse.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The nested accepted assignment and rejected-request case identity.</summary>
    private const int NestedPath = 2;

    /// <summary>The exception-path identity.</summary>
    private const int ThrowingPath = 3;

    /// <summary>The number of independently exercised exit paths.</summary>
    private const int PathCount = 4;

    /// <summary>Completed success, rejection and exceptional paths release targets and values from a live thread.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task CompletedFramesDoNotRetainTargetsOnIdleLiveThread()
    {
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var state = new LifetimeState();
        var worker = new Thread(() =>
        {
            try
            {
                PrepareState(state);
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
        try
        {
            Check(ready.Wait(TimeSpan.FromSeconds(TimeoutSeconds)), "The dedicated publication thread must reach its idle boundary.");
            Check(state.Failure is null && state.References is not null, "All real request paths must complete before collection.");
            CollectOwners();
            Check(worker.IsAlive, "The producer thread must still be alive when its transient owners are collected.");
            foreach (var reference in state.References!)
            {
                Check(!IsAlive(reference), "Completed frames must release every target and payload after normal, nested, rejected and throwing requests.");
            }

            Check(state.Control is not null && IsAlive(state.Control), "A deliberately retained live owner must remain reachable as a positive collection control.");
            state.Root = null;
            CollectOwners();
            Check(state.Control is not null && !IsAlive(state.Control), "Removing the real positive root must permit collection on the same idle worker thread.");
        }
        finally
        {
            release.Set();
            Check(worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)), "The dedicated worker must exit after the observation.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Publishes setup results without leaving target temporaries in the idle worker's stack frame.</summary>
    /// <param name="state">The synchronized weak observations and positive control.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void PrepareState(LifetimeState state)
    {
        state.References = CreateCompletedRequests();
        state.Root = CreateLiveControl(out var control);
        state.Control = control;
    }

    /// <summary>Allocates and completes real requests outside all collecting stack frames.</summary>
    /// <returns>Only weak target and payload references.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<object>[] CreateCompletedRequests()
    {
        var references = new List<WeakReference<object>>();
        for (var path = 0; path < PathCount; path++)
        {
            CreateCompletedRequest(path, references);
        }

        return references.ToArray();
    }

    /// <summary>Exercises each lexical exit without exposing the owner to the observing thread.</summary>
    /// <param name="path">The success, nesting, rejection or failure case.</param>
    /// <param name="references">The externally observed weak references.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CreateCompletedRequest(int path, List<WeakReference<object>> references)
    {
        var owner = new LifetimeOwner();
        var payload = new object();
        owner.SetValue(LifetimeOwner.PayloadProperty, payload);
        owner.SetValue(LifetimeOwner.ValueProperty, 1);
        owner.Callback = path switch
        {
            1 => () => owner.SetValue(LifetimeOwner.ValueProperty, NestedPath),
            NestedPath => () => _ = Capture(() => owner.SetValue(LifetimeOwner.ValueProperty, -1)),
            ThrowingPath => static () => throw new InvalidOperationException("Expected publication exit."),
            _ => static () => { },
        };
        var failure = Capture(() => owner.CoerceValue(LifetimeOwner.ValueProperty));
        Check((failure is InvalidOperationException) == (path == ThrowingPath), "The throwing request must actually take the exceptional cleanup path.");
        references.Add(new(owner));
        references.Add(new(payload));
    }

    /// <summary>Provides a known strong target root independently of the transient frame state.</summary>
    /// <param name="reference">The positive weak observation.</param>
    /// <returns>The deliberate strong root.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static LifetimeOwner CreateLiveControl(out WeakReference<object> reference)
    {
        var owner = new LifetimeOwner();
        owner.SetValue(LifetimeOwner.ValueProperty, 1);
        reference = new(owner);
        return owner;
    }

    /// <summary>Collects outside allocation frames to test actual lifetime, rather than TLS implementation details.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Forced collection observes thread-static retention while the producer thread remains alive.")]
    private static void CollectOwners()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Prevents a temporary successful target read from surviving into collection.</summary>
    /// <param name="reference">The weak observation.</param>
    /// <returns>Whether a target remains reachable.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive(WeakReference<object> reference) => reference.TryGetTarget(out _);

    /// <summary>Captures only the actual synchronous request exception.</summary>
    /// <param name="action">The request.</param>
    /// <returns>The original error, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Checks a lifetime observation.</summary>
    /// <param name="condition">Whether it holds.</param>
    /// <param name="message">The failure description.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Shares weak observations and an explicit positive root across synchronized threads.</summary>
    private sealed class LifetimeState
    {
        /// <summary>Gets or sets completed request observations.</summary>
        internal WeakReference<object>[]? References { get; set; }

        /// <summary>Gets or sets the deliberate positive strong root.</summary>
        internal object? Root { get; set; }

        /// <summary>Gets or sets the positive weak observation.</summary>
        internal WeakReference<object>? Control { get; set; }

        /// <summary>Gets or sets a real worker setup failure.</summary>
        internal Exception? Failure { get; set; }
    }

    /// <summary>Owns real validated/coerced storage and an independently retained payload.</summary>
    private sealed class LifetimeOwner : DependencyObject
    {
        /// <summary>Identifies the coerced request used by every exit case.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "LifetimeValue",
            typeof(int),
            typeof(LifetimeOwner),
            new(0, null, static (owner, value) => ((LifetimeOwner)owner).Coerce(value)),
            static value => value is int integer && integer >= 0);

        /// <summary>Identifies a real value that must be released with its otherwise unreachable owner.</summary>
        internal static readonly DependencyProperty PayloadProperty = DependencyProperty.Register("LifetimePayload", typeof(object), typeof(LifetimeOwner));

        /// <summary>Gets or sets one-shot request reentry or failure.</summary>
        internal Action? Callback { get; set; }

        /// <summary>Consumes one callback before running nested work.</summary>
        /// <param name="value">The incoming effective candidate.</param>
        /// <returns>The unchanged effective value.</returns>
        private object? Coerce(object? value)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return value;
        }
    }
}
