// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the protected weak manager through real event subscriptions.</summary>
[NotInParallel]
public sealed class WeakEventManagerTests
{
    /// <summary>The deadline for a genuine owner or worker thread.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Checks the published ancestry, constructor and nested type accessibility.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FoundationSurfaceUsesTheCanonicalProtectedTypes()
    {
        var type = typeof(WeakEventManager);
        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(DispatcherObject));
        var constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        await Assert.That(constructor?.IsFamily == true).IsTrue();
        var list = type.GetNestedType("ListenerList", BindingFlags.NonPublic)!;
        var generic = type.GetNestedType("ListenerList`1", BindingFlags.NonPublic)!;
        await Assert.That(list.IsNestedFamily).IsTrue();
        await Assert.That(generic.IsNestedFamily).IsTrue();
        await Assert.That(generic.BaseType).IsEqualTo(list);
        await Assert.That(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length).IsEqualTo(0);
        await Assert.That(IsProtected(type, "StartListening", true)).IsTrue();
        await Assert.That(IsProtected(type, "StopListening", true)).IsTrue();
        await Assert.That(IsProtected(type, "DeliverEvent", false)).IsTrue();
        await Assert.That(IsProtected(type, "ProtectedAddHandler", false)).IsTrue();
    }

    /// <summary>Checks duplicate legacy registration, final detachment and event identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateListenersShareOneSubscriptionAndRemoveOneOccurrence()
    {
        const int payloadValue = 13;
        const int duplicateCalls = 2;
        const int totalCalls = 3;
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            var listener = new Listener();
            var args = new PayloadArgs(payloadValue);
            manager.Add(source, listener);
            manager.Add(source, listener);
            source.Raise(args);
            var firstCalls = listener.Calls;
            manager.Delete(source, listener);
            source.Raise(args);
            var secondCalls = listener.Calls;
            manager.Delete(source, listener);
            manager.Delete(source, listener);
            source.Raise(args);
            return (manager.Starts, manager.Stops, firstCalls, secondCalls, listener.Calls,
                CorrectSender: ReferenceEquals(listener.Sender, source), CorrectArgs: ReferenceEquals(listener.Args, args),
                CorrectValue: (listener.Args as PayloadArgs)?.Value == payloadValue, listener.ManagerType);
        });
        await Assert.That(result.Starts).IsEqualTo(1);
        await Assert.That(result.Stops).IsEqualTo(1);
        await Assert.That(result.firstCalls).IsEqualTo(duplicateCalls);
        await Assert.That(result.secondCalls).IsEqualTo(totalCalls);
        await Assert.That(result.Calls).IsEqualTo(totalCalls);
        await Assert.That(result.CorrectSender).IsTrue();
        await Assert.That(result.CorrectArgs).IsTrue();
        await Assert.That(result.CorrectValue).IsTrue();
        await Assert.That(result.ManagerType).IsEqualTo(typeof(ProbeManager));
    }

    /// <summary>Checks equal delegate registrations and the generic manager's typed list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateHandlersDeliverAndDetachIndependently()
    {
        const int totalCalls = 3;
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            var listener = new Listener();
            EventHandler<PayloadArgs> handler = listener.Receive;
            manager.AddHandler(source, handler);
            manager.AddHandler(source, handler);
            source.Raise(new());
            manager.DeleteHandler(source, handler);
            source.Raise(new());
            manager.DeleteHandler(source, handler);
            source.Raise(new());
            return (listener.Calls, manager.Starts, manager.Stops);
        });
        await Assert.That(result.Calls).IsEqualTo(totalCalls);
        await Assert.That(result.Starts).IsEqualTo(1);
        await Assert.That(result.Stops).IsEqualTo(1);
    }

    /// <summary>Checks callback changes affect the next delivery while current listeners keep their snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantAddAndRemovePreserveTheCurrentDelivery()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            var calls = new List<string>();
            var later = new Listener(() => calls.Add("later"));
            var added = new Listener(() => calls.Add("added"));
            var changed = false;
            var first = new Listener(() =>
            {
                calls.Add("first");
                if (changed)
                {
                    return;
                }

                changed = true;
                manager.Delete(source, later);
                manager.Add(source, added);
            });
            manager.Add(source, first);
            manager.Add(source, later);
            source.Raise(new());
            source.Raise(new());
            GC.KeepAlive(first);
            GC.KeepAlive(later);
            GC.KeepAlive(added);
            return string.Join(",", calls);
        });
        await Assert.That(result).IsEqualTo("first,later,first,added");
    }

    /// <summary>Checks callback failure propagation and release of the active delivery lease.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallbackFailurePropagatesAndTheListRemainsWritable()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            var expected = new InvalidOperationException("Callback failure.");
            var failing = new Listener(() => throw expected);
            var later = new Listener();
            manager.Add(source, failing);
            manager.Add(source, later);
            var actual = Capture(() => source.Raise(new()));
            var callsBeforeRemoval = later.Calls;
            manager.Delete(source, failing);
            source.Raise(new());
            return (SameFailure: ReferenceEquals(actual, expected), callsBeforeRemoval, later.Calls);
        });
        await Assert.That(result.SameFailure).IsTrue();
        await Assert.That(result.callsBeforeRemoval).IsEqualTo(0);
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks a failed start leaves its empty entry installed without retrying the subscription.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartFailureRetainsTheEntryAndTheNextAddDoesNotRetryListening()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            var listener = new Listener();
            var expected = new InvalidOperationException("Start failure.");
            try
            {
                manager.StartFailure = expected;
                var actual = Capture(() => manager.Add(source, listener));
                var entry = manager.ReadData(source);
                manager.StartFailure = null;
                manager.Add(source, listener);
                var reused = ReferenceEquals(entry, manager.ReadData(source));
                source.Raise(new());
                manager.Delete(source, listener);
                return (SameFailure: ReferenceEquals(actual, expected), Installed: entry is not null, reused,
                    Removed: manager.ReadData(source) is null, manager.Starts, manager.Stops, source.Subscribers, listener.Calls);
            }
            finally
            {
                manager.StartFailure = null;
                manager.StopFailure = null;
                manager.DeleteData(source);
            }
        });
        await Assert.That(result.SameFailure).IsTrue();
        await Assert.That(result.Installed).IsTrue();
        await Assert.That(result.reused).IsTrue();
        await Assert.That(result.Removed).IsTrue();
        await Assert.That(result.Starts).IsEqualTo(1);
        await Assert.That(result.Stops).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
        await Assert.That(result.Calls).IsEqualTo(0);
    }

    /// <summary>Checks explicit final removal deletes the entry before a stop failure propagates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FinalListenerRemovalDeletesTheEntryBeforeStopFailure()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            var listener = new Listener();
            var expected = new InvalidOperationException("Stop failure.");
            try
            {
                manager.Add(source, listener);
                manager.StopFailure = expected;
                var actual = Capture(() => manager.Delete(source, listener));
                return (SameFailure: ReferenceEquals(actual, expected), Removed: manager.ReadData(source) is null,
                    StopsBeforeCleanup: manager.Stops, source.Subscribers);
            }
            finally
            {
                manager.StartFailure = null;
                manager.StopFailure = null;
                manager.ForceStop(source);
                manager.DeleteData(source);
            }
        });
        await Assert.That(result.SameFailure).IsTrue();
        await Assert.That(result.Removed).IsTrue();
        await Assert.That(result.StopsBeforeCleanup).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(1);
    }

    /// <summary>Checks purge retains an empty entry when stopping fails before its deletion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PurgeStopFailureRetainsTheInstalledEmptyEntry()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            var listener = new Listener();
            var startFailure = new InvalidOperationException("Start failure.");
            var stopFailure = new InvalidOperationException("Stop failure.");
            try
            {
                manager.StartFailure = startFailure;
                var actualStart = Capture(() => manager.Add(source, listener));
                manager.StartFailure = null;
                var entry = manager.ReadData(source);
                manager.StopFailure = stopFailure;
                var actualStop = Capture(() => manager.PurgeSource(source));
                return (SameStartFailure: ReferenceEquals(actualStart, startFailure), SameStopFailure: ReferenceEquals(actualStop, stopFailure),
                    Installed: entry is not null, Retained: ReferenceEquals(entry, manager.ReadData(source)), manager.Stops, source.Subscribers);
            }
            finally
            {
                manager.StartFailure = null;
                manager.StopFailure = null;
                manager.DeleteData(source);
            }
        });
        await Assert.That(result.SameStartFailure).IsTrue();
        await Assert.That(result.SameStopFailure).IsTrue();
        await Assert.That(result.Installed).IsTrue();
        await Assert.That(result.Retained).IsTrue();
        await Assert.That(result.Stops).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks the manager captures its owner registry while a genuine foreign thread raises the event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WorkerDeliveryUsesTheRegisteringManagersTable()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            var listener = new Listener();
            manager.Add(source, listener);
            ProbeManager? foreignManager = null;
            Exception? failure = null;
            var workerId = 0;
            var worker = new Thread(() =>
            {
                try
                {
                    workerId = Environment.CurrentManagedThreadId;
                    foreignManager = ProbeManager.Current;
                    source.Raise(new());
                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                }
                catch (Exception error)
                {
                    failure = error;
                }
            }) { IsBackground = true };
            worker.Start();
            Join(worker);
            return (failure, listener.Calls, listener.ThreadId, workerId, Different: !ReferenceEquals(manager, foreignManager),
                SameOwner: ReferenceEquals(manager.Dispatcher, Dispatcher.CurrentDispatcher));
        });
        await Assert.That(result.failure).IsNull();
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.ThreadId).IsEqualTo(result.workerId);
        await Assert.That(result.Different).IsTrue();
        await Assert.That(result.SameOwner).IsTrue();
    }

    /// <summary>Checks per-thread current-manager replacement using the protected static protocol.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentManagerRegistrySupportsReplacementAndRemoval()
    {
        var result = await OnOwner(static () =>
        {
            var first = ProbeManager.Current;
            var same = ReferenceEquals(first, ProbeManager.Current);
            var replacement = new ProbeManager();
            ProbeManager.Register(replacement);
            var replaced = ReferenceEquals(replacement, ProbeManager.Current);
            ProbeManager.Register(null!);
            return (same, replaced, Missing: ProbeManager.Lookup() is null, NewInstance: !ReferenceEquals(first, ProbeManager.Current));
        });
        await Assert.That(result.same).IsTrue();
        await Assert.That(result.replaced).IsTrue();
        await Assert.That(result.Missing).IsTrue();
        await Assert.That(result.NewInstance).IsTrue();
    }

    /// <summary>Checks the null-source protocol for a genuine static event and explicit final removal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullSourceRegistersAndDeliversStaticEvents()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var listener = new Listener();
            manager.Add(null!, listener);
            ProbeManager.RaiseStatic(new());
            manager.Delete(null!, listener);
            ProbeManager.RaiseStatic(new());
            return (listener.Calls, NullSender: listener.Sender is null, manager.Starts, manager.Stops);
        });
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.NullSender).IsTrue();
        await Assert.That(result.Starts).IsEqualTo(1);
        await Assert.That(result.Stops).IsEqualTo(1);
    }

    /// <summary>Checks required null listener and handler guards before any source is subscribed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullListenersAndHandlersAreRejectedBeforeListening()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            return (Add: Capture(() => manager.Add(source, null!)), Delete: Capture(() => manager.Delete(source, null!)),
                AddHandler: Capture(() => manager.AddHandler(source, null!)), DeleteHandler: Capture(() => manager.DeleteHandler(source, null!)), manager.Starts);
        });
        await Assert.That(result.Add is ArgumentNullException).IsTrue();
        await Assert.That(result.Delete is ArgumentNullException).IsTrue();
        await Assert.That(result.AddHandler is ArgumentNullException).IsTrue();
        await Assert.That(result.DeleteHandler is ArgumentNullException).IsTrue();
        await Assert.That(result.Starts).IsEqualTo(0);
    }

    /// <summary>Checks derived manager storage under recursive read and write lock scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProtectedStorageAndLockScopesSupportDerivedManagers()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new object();
            var data = new object();
            manager.WriteData(source, data);
            var stored = ReferenceEquals(manager.ReadData(source), data);
            manager.DeleteData(source);
            return (stored, Removed: manager.ReadData(source) is null);
        });
        await Assert.That(result.stored).IsTrue();
        await Assert.That(result.Removed).IsTrue();
    }

    /// <summary>Checks an unused delegate cannot prolong a manager listener target's lifetime.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeadHandlerTargetsCanBePurgedAndDetached()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            var dead = AddCollectibleHandler(manager, source);
            Collect();
            source.Raise(new());
            var purged = manager.PurgeSource(source);
            return (Dead: !dead.IsAlive, purged, manager.Stops, source.Subscribers);
        });
        await Assert.That(result.Dead).IsTrue();
        await Assert.That(result.purged).IsTrue();
        await Assert.That(result.Stops).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks the manager table does not strongly retain an event source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredSourcesAreWeaklyHeld()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var listener = new Listener();
            var dead = AddCollectibleSource(manager, listener);
            Collect();
            var collected = !dead.IsAlive;
            var nullPurge = manager.PurgeMissingSource();
            GC.KeepAlive(listener);
            return (collected, nullPurge, manager.Stops);
        });
        await Assert.That(result.collected).IsTrue();
        await Assert.That(result.nullPurge).IsFalse();
        await Assert.That(result.Stops).IsEqualTo(0);
    }

    /// <summary>Checks owner dispatcher shutdown detaches live sources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DispatcherShutdownDetachesLiveSources()
    {
        var result = await OnOwner(static () =>
        {
            var manager = ProbeManager.Current;
            var source = new Source();
            var listener = new Listener();
            manager.Add(source, listener);
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            source.Raise(new());
            GC.KeepAlive(listener);
            return (manager.Stops, source.Subscribers, listener.Calls);
        });
        await Assert.That(result.Stops).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
        await Assert.That(result.Calls).IsEqualTo(0);
    }

    /// <summary>Checks the accessibility and abstract marker of one canonical method.</summary>
    /// <param name="type">The foundation type.</param>
    /// <param name="name">The declared method name.</param>
    /// <param name="isAbstract">The expected abstract marker.</param>
    /// <returns>Whether the contract matches.</returns>
    private static bool IsProtected(Type type, string name, bool isAbstract)
    {
        var method = type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        return method?.IsFamily == true && method.IsAbstract == isAbstract;
    }

    /// <summary>Observes a callback exception without replacing its identity.</summary>
    /// <param name="action">The real event operation.</param>
    /// <returns>The exact exception, if any.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Runs an isolated real dispatcher owner with deterministic shutdown.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="action">The owner scenario.</param>
    /// <returns>The observations after the owner exits.</returns>
    private static async Task<T> OnOwner<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() =>
        {
            try
            {
                var result = action();
                Dispatcher.CurrentDispatcher.InvokeShutdown();
                completion.SetResult(result);
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        owner.Start();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        Join(owner);
        return result;
    }

    /// <summary>Bounds the lifetime of a test-owned thread.</summary>
    /// <param name="thread">The thread to join.</param>
    private static void Join(Thread thread)
    {
        if (thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException("The weak event test thread did not finish.");
    }

    /// <summary>Adds an instance handler without leaving a strong caller-stack reference.</summary>
    /// <param name="manager">The real manager.</param>
    /// <param name="source">The real source.</param>
    /// <returns>The weak target observation.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleHandler(ProbeManager manager, Source source)
    {
        var listener = new Listener();
        manager.AddHandler(source, new EventHandler<PayloadArgs>(listener.Receive));
        return new(listener);
    }

    /// <summary>Adds a source without leaving a strong caller-stack reference.</summary>
    /// <param name="manager">The real manager.</param>
    /// <param name="listener">The strongly live listener.</param>
    /// <returns>The weak source observation.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleSource(ProbeManager manager, Listener listener)
    {
        var source = new Source();
        manager.Add(source, listener);
        return new(source);
    }

    /// <summary>Completes collection of weak targets and finalizable intermediates.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Weak-registration lifetime regressions require explicit collection while the real manager or source remains alive.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Supplies distinct event arguments.</summary>
    /// <param name="value">The typed payload.</param>
    private sealed class PayloadArgs(int value = 0) : EventArgs
    {
        /// <summary>Gets the typed event payload.</summary>
        public int Value { get; } = value;
    }

    /// <summary>Provides a real event with observable subscription lifetime.</summary>
    private sealed class Source
    {
        /// <summary>The event delegate backing the source.</summary>
        private EventHandler<PayloadArgs>? _raised;

        /// <summary>Occurs when the source raises a notification.</summary>
        public event EventHandler<PayloadArgs> Raised
        {
            add => _raised += value;
            remove => _raised -= value;
        }

        /// <summary>Gets the number of genuine subscriptions.</summary>
        public int Subscribers => _raised?.GetInvocationList().Length ?? 0;

        /// <summary>Raises the real source event.</summary>
        /// <param name="args">The notification data.</param>
        public void Raise(PayloadArgs args) => _raised?.Invoke(this, args);
    }

    /// <summary>Records accepted listener and delegate delivery.</summary>
    /// <param name="callback">The optional reentrant notification callback.</param>
    private sealed class Listener(Action? callback = null) : IWeakEventListener
    {
        /// <summary>Gets the number of notifications received.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the most recent event sender.</summary>
        public object? Sender { get; private set; }

        /// <summary>Gets the most recent event data.</summary>
        public EventArgs? Args { get; private set; }

        /// <summary>Gets the last manager type used for legacy delivery.</summary>
        public Type? ManagerType { get; private set; }

        /// <summary>Gets the actual callback thread identifier.</summary>
        public int ThreadId { get; private set; }

        /// <inheritdoc/>
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            ManagerType = managerType;
            Record(sender, e);
            return true;
        }

        /// <summary>Receives a strongly typed event handler notification.</summary>
        /// <param name="sender">The real source.</param>
        /// <param name="args">The event data.</param>
        public void Receive(object? sender, PayloadArgs args) => Record(sender, args);

        /// <summary>Records and optionally reenters the manager.</summary>
        /// <param name="sender">The notification source.</param>
        /// <param name="args">The notification data.</param>
        private void Record(object? sender, EventArgs args)
        {
            Calls++;
            Sender = sender;
            Args = args;
            ThreadId = Environment.CurrentManagedThreadId;
            callback?.Invoke();
        }
    }

    /// <summary>Connects the protected foundation to real instance and static source events.</summary>
    private sealed class ProbeManager : WeakEventManager
    {
        /// <summary>The actual static notification source.</summary>
        private static event EventHandler<PayloadArgs>? StaticRaised;

        /// <summary>Gets the current owner's single manager.</summary>
        public static ProbeManager Current
        {
            get
            {
                var manager = Lookup();
                if (manager is null)
                {
                    manager = new();
                    Register(manager);
                }

                return manager;
            }
        }

        /// <summary>Gets the number of source subscriptions started.</summary>
        public int Starts { get; private set; }

        /// <summary>Gets the number of source subscriptions stopped.</summary>
        public int Stops { get; private set; }

        /// <summary>Gets or sets the failure raised before attaching a source event.</summary>
        public Exception? StartFailure { get; set; }

        /// <summary>Gets or sets the failure raised before detaching a source event.</summary>
        public Exception? StopFailure { get; set; }

        /// <summary>Finds the current owner registry entry.</summary>
        /// <returns>The entry, when registered.</returns>
        public static ProbeManager? Lookup() => (ProbeManager?)GetCurrentManager(typeof(ProbeManager));

        /// <summary>Writes the actual protected current-manager registry.</summary>
        /// <param name="manager">The replacement manager.</param>
        public static void Register(ProbeManager manager) => SetCurrentManager(typeof(ProbeManager), manager);

        /// <summary>Raises the actual static source event.</summary>
        /// <param name="args">The source event data.</param>
        public static void RaiseStatic(PayloadArgs args) => StaticRaised?.Invoke(null, args);

        /// <summary>Registers a weak legacy listener.</summary>
        /// <param name="source">The instance source or null static source.</param>
        /// <param name="listener">The weak listener.</param>
        public void Add(Source source, IWeakEventListener listener) => ProtectedAddListener(source, listener);

        /// <summary>Removes one weak legacy registration.</summary>
        /// <param name="source">The instance source or null static source.</param>
        /// <param name="listener">The weak listener.</param>
        public void Delete(Source source, IWeakEventListener listener) => ProtectedRemoveListener(source, listener);

        /// <summary>Registers a weak delegate target.</summary>
        /// <param name="source">The instance source.</param>
        /// <param name="handler">The handler.</param>
        public void AddHandler(Source source, Delegate handler) => ProtectedAddHandler(source, handler);

        /// <summary>Removes one weak delegate registration.</summary>
        /// <param name="source">The instance source.</param>
        /// <param name="handler">The handler.</param>
        public void DeleteHandler(Source source, Delegate handler) => ProtectedRemoveHandler(source, handler);

        /// <summary>Purges the live source's actual registered listener list.</summary>
        /// <param name="source">The source.</param>
        /// <returns>Whether stale registration data was removed.</returns>
        public bool PurgeSource(Source source) => Purge(source, this[source], false);

        /// <summary>Checks canonical purge behavior when the weak source has disappeared.</summary>
        /// <returns>Whether the null-source purge reports dirt.</returns>
        public bool PurgeMissingSource() => Purge(null!, new(), false);

        /// <summary>Stores manager-specific data through recursive write scopes.</summary>
        /// <param name="source">The key.</param>
        /// <param name="data">The manager-specific data.</param>
        public void WriteData(object source, object data)
        {
            using var outer = WriteLock;
            using var inner = WriteLock;
            this[source] = data;
        }

        /// <summary>Reads manager-specific data through recursive read scopes.</summary>
        /// <param name="source">The key.</param>
        /// <returns>The stored data.</returns>
        public object? ReadData(object source)
        {
            using var outer = ReadLock;
            using var inner = ReadLock;
            return this[source];
        }

        /// <summary>Removes manager-specific stored data.</summary>
        /// <param name="source">The key.</param>
        public void DeleteData(object source) => Remove(source);

        /// <summary>Detaches a source after an intentionally failed stop operation.</summary>
        /// <param name="source">The source whose real event needs detaching.</param>
        public void ForceStop(Source source) => StopListening(source);

        /// <inheritdoc/>
        protected override ListenerList NewListenerList() => new ListenerList<PayloadArgs>();

        /// <inheritdoc/>
        protected override void StartListening(object source)
        {
            Starts++;
            if (StartFailure is { } failure)
            {
                throw failure;
            }

            if (source is Source instance)
            {
                instance.Raised += OnRaised;
            }
            else
            {
                StaticRaised += OnRaised;
            }
        }

        /// <inheritdoc/>
        protected override void StopListening(object source)
        {
            Stops++;
            if (StopFailure is { } failure)
            {
                throw failure;
            }

            if (source is Source instance)
            {
                instance.Raised -= OnRaised;
            }
            else
            {
                StaticRaised -= OnRaised;
            }
        }

        /// <summary>Delivers notifications using this manager's captured registration table.</summary>
        /// <param name="sender">The genuine source sender.</param>
        /// <param name="args">The source data.</param>
        private void OnRaised(object? sender, PayloadArgs args) => DeliverEvent(sender!, args);
    }
}
