// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace RPF.Validation.DispatcherLookup;

/// <summary>Checks non-creating lookup, publication, ownership and weak lifetime through public APIs.</summary>
[SuppressMessage("Performance", "PSH1021", Justification = "Explicit full collection is required to verify that registry associations do not root dead objects.")]
[SuppressMessage("StyleSharp", "SST1471", Justification = "Literal iteration counts bound public concurrency and lifetime tests without entering product behavior.")]
public sealed class LookupTests
{
    /// <summary>Bounds thread synchronization.</summary>
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(10);

    /// <summary>Checks the canonical null argument contract.</summary>
    [Test]
    public void NullArgument()
    {
        try
        {
            _ = Dispatcher.FromThread(null!);
        }
        catch (ArgumentNullException error)
        {
            Check(error.ParamName == "thread", "The null parameter is named thread.");
            return;
        }

        throw new InvalidOperationException("Null lookup did not throw ArgumentNullException.");
    }

    /// <summary>Checks lookup does not create or adopt independently constructed dispatchers.</summary>
    [Test]
    public void NonCreatingAndAdditiveConstructors()
    {
        var unstarted = new Thread(static () => { });
        Check(LookupCaller.Lookup(unstarted) is null, "An unstarted thread has no dispatcher.");
        RunOwner(static () =>
        {
            var thread = Thread.CurrentThread;
            Check(Dispatcher.FromThread(thread) is null, "An untouched current thread has no dispatcher.");
            var first = new Dispatcher();
            var second = new Dispatcher(TimeProvider.System);
            Check(Dispatcher.FromThread(thread) is null, "Additive public constructors do not establish the canonical association.");
            Check(first.CheckAccess() && second.CheckAccess(), "Independent instances retain owner access.");
            var canonical = Dispatcher.CurrentDispatcher;
            Check(!ReferenceEquals(first, canonical) && !ReferenceEquals(second, canonical), "CurrentDispatcher preserves its canonical instance.");
            Check(ReferenceEquals(Dispatcher.CurrentDispatcher, canonical), "CurrentDispatcher is cached.");
            Check(ReferenceEquals(LookupCaller.ObliviousAssignment(thread), canonical), "The common reference caller discovers the canonical instance.");
            _ = new Dispatcher();
            Check(ReferenceEquals(Dispatcher.FromThread(thread), canonical), "Later independent instances do not replace the association.");
        });
        var stopped = new Thread(static () => { });
        stopped.Start();
        Check(stopped.Join(Bound), "Empty thread terminated.");
        Check(Dispatcher.FromThread(stopped) is null, "A terminated thread without a dispatcher has no association.");
    }

    /// <summary>Checks publication is visible to concurrent foreign callers without changing ownership.</summary>
    [Test]
    public void ConcurrentForeignLookupAndPublication()
    {
        using var started = new ManualResetEventSlim();
        using var publish = new ManualResetEventSlim();
        using var published = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        Dispatcher? ownerDispatcher = null;
        Exception? failure = null;
        var owner = new Thread(() =>
        {
            try
            {
                started.Set();
                Check(publish.Wait(Bound), "Owner was released to publish.");
                ownerDispatcher = Dispatcher.CurrentDispatcher;
                Check(ownerDispatcher.CheckAccess(), "Owner access remains valid.");
                published.Set();
                Check(release.Wait(Bound), "Owner was released to terminate.");
            }
            catch (Exception error)
            {
                failure = error;
                published.Set();
            }
        });
        owner.Start();
        try
        {
            Check(started.Wait(Bound), "Owner started.");
            _ = Parallel.For(0, 64, _ => Check(Dispatcher.FromThread(owner) is null, "Foreign lookup before publication does not create."));
            publish.Set();
            Check(published.Wait(Bound), "Owner published.");
            Rethrow(failure);
            _ = Parallel.For(0, 512, _ =>
            {
                var observed = Dispatcher.FromThread(owner);
                Check(ReferenceEquals(observed, ownerDispatcher), "All foreign callers see the published instance.");
                Check(!observed!.CheckAccess(), "Lookup does not transfer owner access.");
                Check(ReferenceEquals(observed.Thread, owner), "Lookup preserves the exact owner Thread object.");
            });
            GC.Collect();
            GC.WaitForPendingFinalizers();
            Check(ReferenceEquals(Dispatcher.FromThread(owner), ownerDispatcher), "A live owner retains its canonical dispatcher.");
        }
        finally
        {
            publish.Set();
            release.Set();
            Check(owner.Join(Bound), "Owner terminated.");
        }

        Rethrow(failure);
        Check(ReferenceEquals(Dispatcher.FromThread(owner), ownerDispatcher), "A held dispatcher remains discoverable after termination.");
        GC.KeepAlive(ownerDispatcher);
    }

    /// <summary>Checks a thread's live TLS cache retains its dispatcher without an external strong reference.</summary>
    [Test]
    public void LiveThreadRetainsCanonicalDispatcher()
    {
        using var published = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        WeakReference<Dispatcher>? weak = null;
        Exception? failure = null;
        var owner = new Thread(() =>
        {
            try
            {
                weak = PublishWeakDispatcher();
                published.Set();
                Check(release.Wait(Bound), "Live owner released.");
                Check(ReferenceEquals(Dispatcher.FromThread(Thread.CurrentThread), Dispatcher.CurrentDispatcher), "The TLS instance remains canonical after collection.");
            }
            catch (Exception error)
            {
                failure = error;
                published.Set();
            }
        });
        owner.Start();
        try
        {
            Check(published.Wait(Bound), "Live owner published.");
            Rethrow(failure);
            ForceCollection();
            Check(HasTarget(weak!), "Live owner TLS retains the dispatcher.");
            Check(Dispatcher.FromThread(owner) is not null, "Live owner is still discoverable.");
        }
        finally
        {
            release.Set();
            Check(owner.Join(Bound), "Live owner terminated.");
        }

        Rethrow(failure);
    }

    /// <summary>Checks shutdown retains the association during both events and afterwards.</summary>
    [Test]
    public void ShutdownPreservesAssociation()
    {
        RunOwner(static () =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var observed = 0;
            dispatcher.ShutdownStarted += (_, _) =>
            {
                Check(ReferenceEquals(Dispatcher.FromThread(Thread.CurrentThread), dispatcher), "ShutdownStarted retains association.");
                ++observed;
            };
            dispatcher.ShutdownFinished += (_, _) =>
            {
                Check(ReferenceEquals(Dispatcher.FromThread(Thread.CurrentThread), dispatcher), "ShutdownFinished retains association.");
                ++observed;
            };
            dispatcher.InvokeShutdown();
            Check(observed == 2 && dispatcher.HasShutdownFinished, "Both shutdown events completed.");
            Check(ReferenceEquals(Dispatcher.FromThread(Thread.CurrentThread), dispatcher), "Completed shutdown retains association.");
            Check(ReferenceEquals(Dispatcher.CurrentDispatcher, dispatcher), "CurrentDispatcher does not replace a shut down dispatcher.");
        });
    }

    /// <summary>Checks retaining a terminated Thread does not retain its dispatcher through the registry.</summary>
    [Test]
    public void RetainedTerminatedThreadDoesNotRetainDispatcher()
    {
        var (owner, dispatcher) = CreateTerminatedOwner();
        for (var attempt = 0; attempt < 12 && HasTarget(dispatcher); ++attempt)
        {
            ForceCollection();
        }

        Check(!HasTarget(dispatcher), "The registry must not retain a terminated owner's dispatcher.");
        Check(Dispatcher.FromThread(owner) is null, "An expired weak association returns null without recreation.");
        Check(Dispatcher.FromThread(owner) is null, "Repeated expired lookup stays non-creating.");
        GC.KeepAlive(owner);
    }

    /// <summary>Checks the registry does not retain either side of an otherwise unreachable association.</summary>
    [Test]
    public void UnreachableThreadAndDispatcherAreCollectible()
    {
        var (owner, dispatcher) = CreateWeakTerminatedOwner();
        for (var attempt = 0; attempt < 12 && (HasTarget(owner) || HasTarget(dispatcher)); ++attempt)
        {
            ForceCollection();
        }

        Check(!HasTarget(owner) && !HasTarget(dispatcher), "The registry retains neither dead thread nor dispatcher.");
    }

    /// <summary>Creates an association while ensuring no caller stack retains the dispatcher.</summary>
    /// <returns>A weak reference to the current dispatcher.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<Dispatcher> PublishWeakDispatcher() => new(Dispatcher.CurrentDispatcher);

    /// <summary>Creates a terminated thread whose dispatcher has no external strong reference.</summary>
    /// <returns>The retained thread and weak dispatcher.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (Thread Owner, WeakReference<Dispatcher> Dispatcher) CreateTerminatedOwner()
    {
        WeakReference<Dispatcher>? weak = null;
        var owner = new Thread(() => weak = PublishWeakDispatcher());
        owner.Start();
        Check(owner.Join(Bound), "Lifetime owner terminated.");
        return (owner, weak!);
    }

    /// <summary>Drops both strong references outside the collection caller's stack.</summary>
    /// <returns>The weak thread and dispatcher references.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<Thread> Owner, WeakReference<Dispatcher> Dispatcher) CreateWeakTerminatedOwner()
    {
        var (owner, dispatcher) = CreateTerminatedOwner();
        return (new WeakReference<Thread>(owner), dispatcher);
    }

    /// <summary>Queries a weak reference without extending the target lifetime into a collection loop.</summary>
    /// <typeparam name="T">The target type.</typeparam>
    /// <param name="reference">The weak reference.</param>
    /// <returns>Whether its target is still reachable.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool HasTarget<T>(WeakReference<T> reference)
        where T : class => reference.TryGetTarget(out _);

    /// <summary>Collects all generations and finalizer survivors.</summary>
    private static void ForceCollection()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Runs a case on a fresh thread and propagates its failure.</summary>
    /// <param name="action">The owner-thread case.</param>
    private static void RunOwner(Action action)
    {
        Exception? failure = null;
        var owner = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                failure = error;
            }
        });
        owner.Start();
        Check(owner.Join(Bound), "Owner case terminated.");
        Rethrow(failure);
    }

    /// <summary>Rethrows a worker failure on the test thread.</summary>
    /// <param name="error">The captured error, if any.</param>
    private static void Rethrow(Exception? error)
    {
        if (error is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(error).Throw();
    }

    /// <summary>Requires a public observable condition.</summary>
    /// <param name="condition">The observed condition.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
