// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Checks the direct WPF collection-synchronization registration and access contract.</summary>
public sealed class CollectionSynchronizationTests
{
    /// <summary>The canonical collection argument name.</summary>
    private const string CollectionParameterName = "collection";

    /// <summary>The number of repeated access-action invocations.</summary>
    private const int ExpectedCalls = 2;

    /// <summary>Bounds thread coordination failures without asserting elapsed time.</summary>
    private static readonly TimeSpan CoordinationTimeout = TimeSpan.FromSeconds(10);

    /// <summary>All reference parameters retain the canonical oblivious nullable metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicMethodsHaveCanonicalSignatures()
    {
        var signatures = new (string Name, Type[] Types, string[] Names)[]
        {
            ("EnableCollectionSynchronization", [typeof(IEnumerable), typeof(object), typeof(CollectionSynchronizationCallback)], [CollectionParameterName, "context", "synchronizationCallback"]),
            ("EnableCollectionSynchronization", [typeof(IEnumerable), typeof(object)], [CollectionParameterName, "lockObject"]),
            ("DisableCollectionSynchronization", [typeof(IEnumerable)], [CollectionParameterName]),
            ("AccessCollection", [typeof(IEnumerable), typeof(Action), typeof(bool)], [CollectionParameterName, "accessMethod", "writeAccess"]),
        };
        foreach (var signature in signatures)
        {
            var method = typeof(BindingOperations).GetMethod(signature.Name, signature.Types)!;
            await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
            await Assert.That(method.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig);
            var parameters = method.GetParameters();
            await Assert.That(parameters.Length).IsEqualTo(signature.Names.Length);
            for (var index = 0; index < parameters.Length; index++)
            {
                await Assert.That(parameters[index].Name).IsEqualTo(signature.Names[index]);
                if (!parameters[index].ParameterType.IsValueType)
                {
                    await Assert.That(new NullabilityInfoContext().Create(parameters[index]).ReadState).IsEqualTo(NullabilityState.Unknown);
                }
            }
        }
    }

    /// <summary>Enable and disable reject exactly the canonical required arguments and guard order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationGuardsUseCanonicalParameterNames()
    {
        var collection = new ArrayList();
        var actual = new[]
        {
            Capture(static () => BindingOperations.EnableCollectionSynchronization(null!, null!, null!)),
            Capture(() => BindingOperations.EnableCollectionSynchronization(collection, null!, null!)),
            Capture(static () => BindingOperations.EnableCollectionSynchronization(null!, null!)),
            Capture(() => BindingOperations.EnableCollectionSynchronization(collection, null!)),
            Capture(static () => BindingOperations.DisableCollectionSynchronization(null!)),
        };
        var expected = new[] { CollectionParameterName, "synchronizationCallback", CollectionParameterName, "lockObject", CollectionParameterName };
        for (var index = 0; index < actual.Length; index++)
        {
            await Assert.That(actual[index]?.GetType()).IsEqualTo(typeof(ArgumentNullException));
            await Assert.That((actual[index] as ArgumentNullException)?.ParamName).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Unregistered access runs directly, accepts a null collection and naturally faults on a null action.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredAccessHasNoInventedNullGuards()
    {
        var calls = 0;
        BindingOperations.AccessCollection(new ArrayList(), () => calls++, false);
        BindingOperations.AccessCollection(null!, () => calls++, true);
        var failure = Capture(static () => BindingOperations.AccessCollection(null!, null!, false));
        await Assert.That(calls).IsEqualTo(ExpectedCalls);
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(NullReferenceException));
    }

    /// <summary>The registered object is a real reentrant monitor and action failures release it unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MonitorIsOwnedReentrantlyAndReleasesAfterFailure()
    {
        var collection = new ArrayList();
        var gate = new object();
        var owned = false;
        var nestedOwned = false;
        var calls = 0;
        var expected = new InvalidOperationException("access failure");
        BindingOperations.EnableCollectionSynchronization(collection, gate);
        BindingOperations.AccessCollection(
            collection,
            () =>
            {
                owned = Monitor.IsEntered(gate);
                BindingOperations.AccessCollection(
                    collection,
                    () =>
                    {
                        nestedOwned = Monitor.IsEntered(gate);
                        calls++;
                    },
                    true);
            },
            false);
        var actual = Capture(() => BindingOperations.AccessCollection(collection, () => throw expected, true));
        var released = !Monitor.IsEntered(gate);
        BindingOperations.DisableCollectionSynchronization(collection);
        await Assert.That(owned).IsTrue();
        await Assert.That(nestedOwned).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(released).IsTrue();
    }

    /// <summary>A second thread cannot enter the registered monitor until its current owner releases it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MonitorContendsWithAnotherThread()
    {
        var collection = new ArrayList();
        var gate = new object();
        var observations = RunContentionScenario(collection, gate);
        await Assert.That(observations.HolderFailure).IsNull();
        await Assert.That(observations.AccessorFailure).IsNull();
        await Assert.That(observations.EnteredWhileHeld).IsFalse();
        await Assert.That(observations.Entered).IsTrue();
        await Assert.That(observations.OwnsMonitor).IsTrue();
    }

    /// <summary>The callback receives exact references and flags, and controls if and how often the action runs.</summary>
    /// <param name="writeAccess">Whether the access is a write.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallbackReceivesExactArgumentsAndControlsAction(bool writeAccess)
    {
        var collection = new ArrayList();
        var context = new object();
        var owner = new CallbackOwner { ActionRepetitions = ExpectedCalls };
        var calls = 0;
        Action access = () => calls++;
        BindingOperations.EnableCollectionSynchronization(collection, context, owner.Invoke);
        BindingOperations.AccessCollection(collection, access, writeAccess);
        BindingOperations.DisableCollectionSynchronization(collection);
        await Assert.That((object?)owner.Collection).IsSameReferenceAs(collection);
        await Assert.That(owner.Context).IsSameReferenceAs(context);
        await Assert.That((object?)owner.Access).IsSameReferenceAs(access);
        await Assert.That(owner.WriteAccess).IsEqualTo(writeAccess);
        await Assert.That(calls).IsEqualTo(ExpectedCalls);
    }

    /// <summary>A callback can accept null context and null action without an additional access guard.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallbackCanHandleNullContextAndAction()
    {
        var collection = new ArrayList();
        var owner = new CallbackOwner();
        BindingOperations.EnableCollectionSynchronization(collection, null!, owner.Invoke);
        BindingOperations.AccessCollection(collection, null!, false);
        BindingOperations.DisableCollectionSynchronization(collection);
        await Assert.That((object?)owner.Collection).IsSameReferenceAs(collection);
        await Assert.That(owner.Context).IsNull();
        await Assert.That((object?)owner.Access).IsNull();
    }

    /// <summary>A true static callback remains valid without an instance target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StaticCallbackWorks()
    {
        var collection = new ArrayList();
        var calls = 0;
        BindingOperations.EnableCollectionSynchronization(collection, null!, InvokeStatic);
        BindingOperations.AccessCollection(collection, () => calls++, true);
        BindingOperations.DisableCollectionSynchronization(collection);
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Canonical method/target registration represents the final multicast callback rather than its entire invocation list.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MulticastCallbackUsesItsCanonicalMethodAndTarget()
    {
        var collection = new ArrayList();
        var first = new CallbackOwner();
        var last = new CallbackOwner();
        CollectionSynchronizationCallback callback = first.Invoke;
        callback += last.Invoke;
        BindingOperations.EnableCollectionSynchronization(collection, null!, callback);
        BindingOperations.AccessCollection(collection, static () => { }, false);
        BindingOperations.DisableCollectionSynchronization(collection);
        await Assert.That((object?)first.Collection).IsNull();
        await Assert.That((object?)last.Collection).IsSameReferenceAs(collection);
    }

    /// <summary>Callback and callback-invoked action failures retain reflection invocation wrapping.</summary>
    /// <param name="fromAction">Whether the failure originates in the action.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallbackFailuresKeepTargetInvocationException(bool fromAction)
    {
        var collection = new ArrayList();
        var expected = new InvalidOperationException("callback failure");
        var owner = new CallbackOwner { Failure = fromAction ? null : expected, ActionRepetitions = 1 };
        BindingOperations.EnableCollectionSynchronization(collection, null!, owner.Invoke);
        var actual = Capture(() => BindingOperations.AccessCollection(collection, () => throw expected, true));
        BindingOperations.DisableCollectionSynchronization(collection);
        GC.KeepAlive(owner);
        await Assert.That(actual?.GetType()).IsEqualTo(typeof(TargetInvocationException));
        await Assert.That(actual?.InnerException).IsSameReferenceAs(expected);
    }

    /// <summary>Replacement takes effect immediately and disable restores direct access without acquiring the old lock.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementAndDisableUpdateTheCurrentThreadPolicy()
    {
        var collection = new ArrayList();
        var first = new object();
        var second = new object();
        var owner = new CallbackOwner();
        var firstOwned = false;
        var secondOwned = false;
        var disabledOwned = false;
        BindingOperations.EnableCollectionSynchronization(collection, first);
        BindingOperations.EnableCollectionSynchronization(collection, second);
        BindingOperations.AccessCollection(
            collection,
            () =>
            {
                firstOwned = Monitor.IsEntered(first);
                secondOwned = Monitor.IsEntered(second);
            },
            false);
        BindingOperations.EnableCollectionSynchronization(collection, null!, owner.Invoke);
        BindingOperations.AccessCollection(collection, static () => throw new InvalidOperationException("callback must skip this action"), true);
        BindingOperations.DisableCollectionSynchronization(collection);
        BindingOperations.AccessCollection(collection, () => disabledOwned = Monitor.IsEntered(second), false);
        await Assert.That(firstOwned).IsFalse();
        await Assert.That(secondOwned).IsTrue();
        await Assert.That((object?)owner.Collection).IsSameReferenceAs(collection);
        await Assert.That(disabledOwned).IsFalse();
    }

    /// <summary>Equal collections remain separate identity keys.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualCollectionsDoNotShareRegistrations()
    {
        var first = new EqualCollection();
        var second = new EqualCollection();
        var gate = new object();
        var firstOwned = false;
        var secondOwned = false;
        BindingOperations.EnableCollectionSynchronization(first, gate);
        BindingOperations.AccessCollection(first, () => firstOwned = Monitor.IsEntered(gate), false);
        BindingOperations.AccessCollection(second, () => secondOwned = Monitor.IsEntered(gate), false);
        BindingOperations.DisableCollectionSynchronization(first);
        await Assert.That(firstOwned).IsTrue();
        await Assert.That(secondOwned).IsFalse();
    }

    /// <summary>A registration and a disable on another thread do not alter the registering thread's policy.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationsBelongToTheCallingThread()
    {
        var collection = new ArrayList();
        var parentGate = new object();
        var workerGate = new object();
        var initialWorkerOwned = false;
        var registeredWorkerOwned = false;
        var parentOwned = false;
        Exception? failure = null;
        BindingOperations.EnableCollectionSynchronization(collection, parentGate);
        var worker = new Thread(() =>
        {
            failure = Capture(() =>
            {
                BindingOperations.AccessCollection(collection, () => initialWorkerOwned = Monitor.IsEntered(parentGate), false);
                BindingOperations.EnableCollectionSynchronization(collection, workerGate);
                BindingOperations.AccessCollection(collection, () => registeredWorkerOwned = Monitor.IsEntered(workerGate), false);
                BindingOperations.DisableCollectionSynchronization(collection);
            });
        });
        try
        {
            worker.Start();
            Join(worker);
            BindingOperations.AccessCollection(collection, () => parentOwned = Monitor.IsEntered(parentGate), false);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(collection);
        }

        await Assert.That(failure).IsNull();
        await Assert.That(initialWorkerOwned).IsFalse();
        await Assert.That(registeredWorkerOwned).IsTrue();
        await Assert.That(parentOwned).IsTrue();
    }

    /// <summary>Weak context expiration supplies null; weak target expiration reports the canonical missing callback error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WeakStorageAndExpiredCallbackBehaviorAreDeterministic()
    {
        var collection = new ArrayList();
        var context = new object();
        var owner = new CallbackOwner();
        BindingOperations.EnableCollectionSynchronization(collection, context, owner.Invoke);
        var information = GetInformation(collection);
        var contextReference = (WeakReference)GetField(information, "_context")!;
        var targetReference = (WeakReference)GetField(information, "_callbackTarget")!;
        var method = GetField(information, "_callbackMethod");
        var originalContext = contextReference.Target;
        var originalTarget = targetReference.Target;
        contextReference.Target = null;
        BindingOperations.AccessCollection(collection, static () => { }, false);
        var expiredContext = owner.Context;
        targetReference.Target = null;
        var failure = Capture(() => BindingOperations.AccessCollection(collection, static () => { }, false));
        BindingOperations.DisableCollectionSynchronization(collection);
        GC.KeepAlive(context);
        GC.KeepAlive(owner);
        await Assert.That(originalContext).IsSameReferenceAs(context);
        await Assert.That(originalTarget).IsSameReferenceAs(owner);
        await Assert.That(method).IsEqualTo(typeof(CallbackOwner).GetMethod(nameof(CallbackOwner.Invoke)));
        await Assert.That(expiredContext).IsNull();
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(failure?.Message).IsEqualTo($"Synchronization callback for '{collection}' collection is no longer available.\\n This could happen if the callback is an anonymous method.");
    }

    /// <summary>The monitor policy retains its actual lock object strongly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MonitorStorageIsStrong()
    {
        var collection = new ArrayList();
        var gate = new object();
        BindingOperations.EnableCollectionSynchronization(collection, gate);
        var information = GetInformation(collection);
        var stored = GetField(information, "_context");
        var method = GetField(information, "_callbackMethod");
        var target = GetField(information, "_callbackTarget");
        BindingOperations.DisableCollectionSynchronization(collection);
        await Assert.That(stored).IsSameReferenceAs(gate);
        await Assert.That(method).IsNull();
        await Assert.That(target).IsNull();
    }

    /// <summary>Runs independent lock-holder and registered accessor threads.</summary>
    /// <param name="collection">The registered collection.</param>
    /// <param name="gate">The shared monitor.</param>
    /// <returns>The failures and ownership observations captured by both threads.</returns>
    private static ContentionObservations RunContentionScenario(IEnumerable collection, object gate)
    {
        using var held = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var requesting = new ManualResetEventSlim();
        using var entered = new ManualResetEventSlim();
        Exception? holderFailure = null;
        Exception? accessorFailure = null;
        var ownsMonitor = false;
        var holder = CreateHolderThread(gate, held, release, failure => holderFailure = failure);
        var accessor = CreateAccessorThread(
            collection,
            gate,
            requesting,
            entered,
            owns => ownsMonitor = owns,
            failure => accessorFailure = failure);
        var enteredWhileHeld = false;
        holder.Start();
        try
        {
            Wait(held);
            accessor.Start();
            Wait(requesting);
            enteredWhileHeld = entered.IsSet;
        }
        finally
        {
            release.Set();
            Join(holder);
            if (accessor.ThreadState != ThreadState.Unstarted)
            {
                Join(accessor);
            }
        }

        return new(holderFailure, accessorFailure, enteredWhileHeld, entered.IsSet, ownsMonitor);
    }

    /// <summary>Creates a thread that holds the monitor until explicitly released.</summary>
    /// <param name="gate">The shared monitor.</param>
    /// <param name="held">Signals that the monitor is owned.</param>
    /// <param name="release">Signals that ownership may end.</param>
    /// <param name="recordFailure">Records any fixture failure.</param>
    /// <returns>The unstarted holder thread.</returns>
    private static Thread CreateHolderThread(object gate, ManualResetEventSlim held, ManualResetEventSlim release, Action<Exception?> recordFailure) =>
        new(() => recordFailure(Capture(() =>
        {
            lock (gate)
            {
                held.Set();
                Wait(release);
            }
        })));

    /// <summary>Creates a thread that registers and accesses the collection under the monitor.</summary>
    /// <param name="collection">The registered collection.</param>
    /// <param name="gate">The shared monitor.</param>
    /// <param name="requesting">Signals that access is about to begin.</param>
    /// <param name="entered">Signals execution of the protected action.</param>
    /// <param name="recordOwnership">Records monitor ownership inside the action.</param>
    /// <param name="recordFailure">Records any fixture failure.</param>
    /// <returns>The unstarted accessor thread.</returns>
    private static Thread CreateAccessorThread(
        IEnumerable collection,
        object gate,
        ManualResetEventSlim requesting,
        ManualResetEventSlim entered,
        Action<bool> recordOwnership,
        Action<Exception?> recordFailure) =>
        new(() => recordFailure(Capture(() =>
        {
            BindingOperations.EnableCollectionSynchronization(collection, gate);
            try
            {
                requesting.Set();
                BindingOperations.AccessCollection(
                    collection,
                    () =>
                    {
                        recordOwnership(Monitor.IsEntered(gate));
                        entered.Set();
                    },
                    true);
            }
            finally
            {
                BindingOperations.DisableCollectionSynchronization(collection);
            }
        })));

    /// <summary>Invokes an action through a genuine static callback.</summary>
    /// <param name="collection">The supplied collection.</param>
    /// <param name="context">The supplied context.</param>
    /// <param name="accessMethod">The access action.</param>
    /// <param name="writeAccess">Whether the access is a write.</param>
    private static void InvokeStatic(IEnumerable collection, object context, Action accessMethod, bool writeAccess) => accessMethod();

    /// <summary>Captures an operation failure without depending on another assertion library.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The failure, or null on success.</returns>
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

    /// <summary>Bounds fixture coordination without timing-based correctness assertions.</summary>
    /// <param name="signal">The signal to await.</param>
    private static void Wait(ManualResetEventSlim signal)
    {
        if (signal.Wait(CoordinationTimeout))
        {
            return;
        }

        throw new TimeoutException("Collection synchronization fixture did not signal completion.");
    }

    /// <summary>Bounds a fixture thread so a broken synchronization policy cannot hang the test process.</summary>
    /// <param name="thread">The thread to join.</param>
    private static void Join(Thread thread)
    {
        if (thread.Join(CoordinationTimeout))
        {
            return;
        }

        throw new TimeoutException("Collection synchronization fixture thread did not complete.");
    }

    /// <summary>Reads one registration for deterministic retention checks without forced garbage collections.</summary>
    /// <param name="collection">The registered collection.</param>
    /// <returns>The boxed internal registration snapshot.</returns>
    private static object GetInformation(IEnumerable collection)
    {
        var type = typeof(BindingOperations).Assembly.GetType("System.Windows.Data.CollectionSynchronizationRegistry")!;
        var registry = type.GetProperty("Current", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        return type.GetMethod("GetSynchronizationInfo", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(registry, [collection])!;
    }

    /// <summary>Reads the storage whose reference strength forms part of the retention contract.</summary>
    /// <param name="information">The registration snapshot.</param>
    /// <param name="name">The field name.</param>
    /// <returns>The stored value.</returns>
    private static object? GetField(object information, string name) =>
        information.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(information);

    /// <summary>Records callback arguments and optionally runs the action or throws an application failure.</summary>
    private sealed class CallbackOwner
    {
        /// <summary>Gets or sets the number of action invocations.</summary>
        public int ActionRepetitions { get; set; }

        /// <summary>Gets or sets an optional callback failure.</summary>
        public Exception? Failure { get; set; }

        /// <summary>Gets the observed collection identity.</summary>
        public IEnumerable? Collection { get; private set; }

        /// <summary>Gets the observed context identity.</summary>
        public object? Context { get; private set; }

        /// <summary>Gets the observed action identity.</summary>
        public Action? Access { get; private set; }

        /// <summary>Gets a value indicating whether write access was requested.</summary>
        public bool WriteAccess { get; private set; }

        /// <summary>Records one synchronization request.</summary>
        /// <param name="collection">The supplied collection.</param>
        /// <param name="context">The supplied context.</param>
        /// <param name="accessMethod">The supplied access action.</param>
        /// <param name="writeAccess">Whether the access is a write.</param>
        public void Invoke(IEnumerable collection, object context, Action accessMethod, bool writeAccess)
        {
            Collection = collection;
            Context = context;
            Access = accessMethod;
            WriteAccess = writeAccess;
            if (Failure is { } failure)
            {
                throw failure;
            }

            for (var index = 0; index < ActionRepetitions; index++)
            {
                accessMethod();
            }
        }
    }

    /// <summary>Supplies equal values with distinct identities and colliding hashes.</summary>
    private sealed class EqualCollection : IEnumerable
    {
        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => Array.Empty<object>().GetEnumerator();

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is EqualCollection;

        /// <inheritdoc/>
        public override int GetHashCode() => 17;
    }

    /// <summary>Retains completed thread coordination observations.</summary>
    /// <param name="HolderFailure">The holder thread failure, if any.</param>
    /// <param name="AccessorFailure">The accessor thread failure, if any.</param>
    /// <param name="EnteredWhileHeld">Whether access ran before the holder released the monitor.</param>
    /// <param name="Entered">Whether the access action eventually executed.</param>
    /// <param name="OwnsMonitor">Whether the access action owned the registered monitor.</param>
    private sealed record ContentionObservations(
        Exception? HolderFailure,
        Exception? AccessorFailure,
        bool EnteredWhileHeld,
        bool Entered,
        bool OwnsMonitor);
}
