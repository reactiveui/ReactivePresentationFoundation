// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks the standard collection and currency weak event managers through real sources.</summary>
[NotInParallel]
public sealed class StandardWeakEventManagerTests
{
    /// <summary>Identifies collection notifications.</summary>
    private const int Collection = 0;

    /// <summary>Identifies completed currency notifications.</summary>
    private const int Changed = 1;

    /// <summary>Identifies cancellable currency notifications.</summary>
    private const int Changing = 2;

    /// <summary>Bounds a physical dispatcher owner.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Names the listener registration parameter.</summary>
    private const string ListenerParameter = "listener";

    /// <summary>Names the handler registration parameter.</summary>
    private const string HandlerParameter = "handler";

    /// <summary>Lists the expected collection actions in delivery order.</summary>
    private static readonly NotifyCollectionChangedAction[] ExpectedActions =
    [
        NotifyCollectionChangedAction.Add,
        NotifyCollectionChangedAction.Add,
        NotifyCollectionChangedAction.Replace,
        NotifyCollectionChangedAction.Move,
        NotifyCollectionChangedAction.Remove,
        NotifyCollectionChangedAction.Reset,
    ];

    /// <summary>Checks exact public registration signatures and the protected override boundary.</summary>
    /// <param name="kind">The manager to inspect.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Collection)]
    [Arguments(Changed)]
    [Arguments(Changing)]
    public async Task SurfaceMatchesTheCanonicalManager(int kind)
    {
        var type = ManagerType(kind);
        var sourceType = kind == Collection ? typeof(INotifyCollectionChanged) : typeof(ICollectionView);
        var argsType = kind switch
        {
            Collection => typeof(NotifyCollectionChangedEventArgs),
            Changed => typeof(EventArgs),
            _ => typeof(CurrentChangingEventArgs),
        };
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic);
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(WeakEventManager));
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsPrivate).IsTrue();
        await Assert.That(constructors[0].GetParameters().Length).IsEqualTo(0);
        await AssertRegistrationMethods(type, sourceType, argsType);
        await AssertProtectedOverrides(type);
    }

    /// <summary>Checks null validation order, argument names, and source validation asymmetry.</summary>
    /// <param name="kind">The manager to inspect.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Collection)]
    [Arguments(Changed)]
    [Arguments(Changing)]
    public async Task NullContractsMatchTheCanonicalGuards(int kind)
    {
        var result = await OnOwner(() =>
        {
            var source = CreateSource(kind);
            var listener = new Listener();
            var addSource = Capture(() => Add(kind, null, null, false));
            var addListener = Capture(() => Add(kind, source, null, false));
            var removeListener = Capture(() => Remove(kind, null, null, false));
            var addHandler = Capture(() => Add(kind, null, null, true));
            var removeHandler = Capture(() => Remove(kind, null, null, true));
            var addNullSource = Capture(() => Add(kind, null, listener, true));

            // A failed start leaves an empty table entry; the first removal deletes it before stopping.
            _ = Capture(() => Remove(kind, null, listener, true));
            return (addSource, addListener, removeListener, addHandler, removeHandler, addNullSource,
                RemoveNullListenerSource: Capture(() => Remove(kind, null, listener, false)),
                RemoveNullHandlerSource: Capture(() => Remove(kind, null, listener, true)));
        });
        await Assert.That((result.addSource as ArgumentNullException)?.ParamName).IsEqualTo("source");
        await Assert.That((result.addListener as ArgumentNullException)?.ParamName).IsEqualTo(ListenerParameter);
        await Assert.That((result.removeListener as ArgumentNullException)?.ParamName).IsEqualTo(ListenerParameter);
        await Assert.That((result.addHandler as ArgumentNullException)?.ParamName).IsEqualTo(HandlerParameter);
        await Assert.That((result.removeHandler as ArgumentNullException)?.ParamName).IsEqualTo(HandlerParameter);
        await Assert.That(result.addNullSource).IsTypeOf<NullReferenceException>();
        await Assert.That(result.RemoveNullListenerSource).IsNull();
        await Assert.That(result.RemoveNullHandlerSource).IsNull();
    }

    /// <summary>Checks every observable collection action preserves sender and original event arguments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionActionsPreserveOriginalEventArguments()
    {
        var result = await OnOwner(static () =>
        {
            var source = new ObservableCollection<object>();
            var listener = new Listener();
            var handler = new Listener();
            var original = new List<EventArgs>();
            source.CollectionChanged += (_, args) => original.Add(args);
            Add(Collection, source, listener, false);
            Add(Collection, source, handler, true);
            source.Add(new());
            source.Add(new());
            source[0] = new();
            source.Move(0, 1);
            source.RemoveAt(0);
            source.Clear();
            var identities = listener.Events.Count == original.Count && handler.Events.Count == original.Count;
            for (var i = 0; i < original.Count; i++)
            {
                identities &= ReferenceEquals(original[i], listener.Events[i]) && ReferenceEquals(original[i], handler.Events[i]);
            }

            return (listener.Calls, identities, Sender: ReferenceEquals(listener.Sender, source) && ReferenceEquals(handler.Sender, source), listener.ManagerType,
                Actions: listener.Events.ConvertAll(static args => ((NotifyCollectionChangedEventArgs)args).Action).ToArray());
        });
        const int expectedCalls = 6;
        await Assert.That(result.Calls).IsEqualTo(expectedCalls);
        await Assert.That(result.identities).IsTrue();
        await Assert.That(result.Sender).IsTrue();
        await Assert.That(result.ManagerType).IsEqualTo(typeof(CollectionChangedEventManager));
        await Assert.That(result.Actions).IsEquivalentTo(ExpectedActions, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Checks duplicate listener and delegate removals leave other registrations active.</summary>
    /// <param name="kind">The manager to exercise.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Collection)]
    [Arguments(Changed)]
    [Arguments(Changing)]
    public async Task MixedDuplicateRegistrationsRemoveOneOccurrence(int kind)
    {
        var result = await OnOwner(() =>
        {
            var source = CreateSource(kind);
            var listener = new Listener();
            var handler = new Listener();
            Add(kind, source, listener, false);
            Add(kind, source, listener, false);
            Add(kind, source, handler, true);
            Add(kind, source, handler, true);
            Publish(kind, source);
            const int duplicateRegistrations = 2;
            var initial = listener.Calls == duplicateRegistrations && handler.Calls == duplicateRegistrations;
            Remove(kind, source, listener, false);
            Remove(kind, source, handler, true);
            Publish(kind, source);
            Remove(kind, source, listener, false);
            Remove(kind, source, handler, true);
            Remove(kind, source, listener, false);
            Remove(kind, source, handler, true);
            Publish(kind, source);
            return (initial, listener.Calls, HandlerCalls: handler.Calls, listener.ManagerType,
                Sender: ReferenceEquals(listener.Sender, source), Args: ReferenceEquals(listener.Args, handler.Args));
        });
        const int expectedCalls = 3;
        await Assert.That(result.initial).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(expectedCalls);
        await Assert.That(result.HandlerCalls).IsEqualTo(expectedCalls);
        await Assert.That(result.ManagerType).IsEqualTo(ManagerType(kind));
        await Assert.That(result.Sender).IsTrue();
        await Assert.That(result.Args).IsTrue();
    }

    /// <summary>Checks cancellation propagates through the original changing arguments and blocks changed delivery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurrentChangingCancellationUsesOriginalArguments()
    {
        var result = await OnOwner(static () =>
        {
            var view = (CollectionView)CreateSource(Changing);
            CurrentChangingEventArgs? original = null;
            view.CurrentChanging += (_, args) => original = args;
            var changing = new Listener { Cancel = true };
            var changed = new Listener();
            Add(Changing, view, changing, true);
            Add(Changed, view, changed, false);
            var initialPosition = view.CurrentPosition;
            _ = view.MoveCurrentToNext();
            var cancelled = view.CurrentPosition == initialPosition && changed.Calls == 0 && original?.Cancel == true && ReferenceEquals(original, changing.Args);
            changing.Cancel = false;
            _ = view.MoveCurrentToNext();
            return (cancelled, changing.Calls, ChangedCalls: changed.Calls,
                Moved: view.CurrentPosition == initialPosition + 1, SameArgs: ReferenceEquals(original, changing.Args),
                Sender: ReferenceEquals(changing.Sender, view), Cancelable: original?.IsCancelable);
        });
        await Assert.That(result.cancelled).IsTrue();
        const int expectedChangingCalls = 2;
        await Assert.That(result.Calls).IsEqualTo(expectedChangingCalls);
        await Assert.That(result.ChangedCalls).IsEqualTo(1);
        await Assert.That(result.Moved).IsTrue();
        await Assert.That(result.SameArgs).IsTrue();
        await Assert.That(result.Sender).IsTrue();
        await Assert.That(result.Cancelable).IsTrue();
    }

    /// <summary>Checks live sources retain neither listener objects nor typed delegate targets.</summary>
    /// <param name="kind">The manager to exercise.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Collection)]
    [Arguments(Changed)]
    [Arguments(Changing)]
    public async Task LiveSourcesDoNotRetainWeakTargets(int kind)
    {
        var result = await OnOwner(() =>
        {
            var source = CreateSource(kind);
            var listener = AddCollectibleTarget(kind, source, false);
            var handler = AddCollectibleTarget(kind, source, true);
            var retained = new Listener();
            Add(kind, source, retained, false);
            Collect();
            Publish(kind, source);
            GC.KeepAlive(source);
            return (ListenerAlive: listener.IsAlive, HandlerAlive: handler.IsAlive, retained.Calls);
        });
        await Assert.That(result.ListenerAlive).IsFalse();
        await Assert.That(result.HandlerAlive).IsFalse();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks a retained listener does not keep its registered source alive through the table.</summary>
    /// <param name="kind">The manager to exercise.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Collection)]
    [Arguments(Changed)]
    [Arguments(Changing)]
    public async Task LiveListenersDoNotRetainSources(int kind)
    {
        var alive = await OnOwner(() =>
        {
            var listener = new Listener();
            var source = AddCollectibleSource(kind, listener);
            Collect();
            GC.KeepAlive(listener);
            return source.IsAlive;
        });
        await Assert.That(alive).IsFalse();
    }

    /// <summary>Checks dispatcher shutdown detaches collection notifications from retained sources.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownDetachesCollectionSubscriptions()
    {
        var calls = await OnOwner(static () =>
        {
            var source = new ObservableCollection<object>();
            var listener = new Listener();
            Add(Collection, source, listener, false);
            source.Add(new());
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            source.Add(new());
            return listener.Calls;
        });
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Checks the canonical public registration methods.</summary>
    /// <param name="type">The manager type.</param>
    /// <param name="sourceType">The expected source type.</param>
    /// <param name="argsType">The expected event arguments type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRegistrationMethods(Type type, Type sourceType, Type argsType)
    {
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        const int registrationMethods = 4;
        const int registrationParameters = 2;
        await Assert.That(methods.Length).IsEqualTo(registrationMethods);
        foreach (var method in methods)
        {
            var parameters = method.GetParameters();
            await Assert.That(method.Name is "AddListener" or "RemoveListener" or "AddHandler" or "RemoveHandler").IsTrue();
            await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
            await Assert.That(parameters.Length).IsEqualTo(registrationParameters);
            await Assert.That(parameters[0].ParameterType).IsEqualTo(sourceType);
            await Assert.That(parameters[0].Name).IsEqualTo("source");
            var listener = method.Name.EndsWith("Listener", StringComparison.Ordinal);
            await Assert.That(parameters[1].ParameterType).IsEqualTo(listener ? typeof(IWeakEventListener) : typeof(EventHandler<>).MakeGenericType(argsType));
            await Assert.That(parameters[1].Name).IsEqualTo(listener ? ListenerParameter : HandlerParameter);
        }
    }

    /// <summary>Checks the canonical protected override boundary.</summary>
    /// <param name="type">The manager type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertProtectedOverrides(Type type)
    {
        var overrides = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var count = 0;
        foreach (var method in overrides)
        {
            if (method.Name is "NewListenerList" or "StartListening" or "StopListening")
            {
                await Assert.That(method.IsFamily).IsTrue();
                await Assert.That(method.IsVirtual).IsTrue();
                await Assert.That(method.GetBaseDefinition().DeclaringType).IsEqualTo(typeof(WeakEventManager));
                count++;
            }
        }

        const int protectedOverrides = 3;
        await Assert.That(count).IsEqualTo(protectedOverrides);
    }

    /// <summary>Gets the canonical manager type.</summary>
    /// <param name="kind">The manager selector.</param>
    /// <returns>The manager type.</returns>
    private static Type ManagerType(int kind) => kind switch
    {
        Collection => typeof(CollectionChangedEventManager),
        Changed => typeof(CurrentChangedEventManager),
        _ => typeof(CurrentChangingEventManager),
    };

    /// <summary>Creates a real observable collection or currency view.</summary>
    /// <param name="kind">The manager selector.</param>
    /// <returns>The source.</returns>
    private static object CreateSource(int kind) => kind == Collection ? new ObservableCollection<object>() : new CollectionView(new ArrayList { new object(), new object() });

    /// <summary>Publishes through the actual source implementation.</summary>
    /// <param name="kind">The manager selector.</param>
    /// <param name="source">The source.</param>
    private static void Publish(int kind, object source)
    {
        if (kind == Collection)
        {
            ((ObservableCollection<object>)source).Add(new());
        }
        else
        {
            var view = (CollectionView)source;
            _ = view.MoveCurrentToPosition(view.CurrentPosition == 0 ? 1 : 0);
        }
    }

    /// <summary>Registers using strongly typed canonical entry points.</summary>
    /// <param name="kind">The manager selector.</param>
    /// <param name="source">The source.</param>
    /// <param name="listener">The target.</param>
    /// <param name="handler">Whether to use a typed delegate.</param>
    private static void Add(int kind, object? source, Listener? listener, bool handler)
    {
        if (kind == Collection)
        {
            AddCollection(source, listener, handler);
            return;
        }

        if (kind == Changed)
        {
            AddChanged(source, listener, handler);
            return;
        }

        AddChanging(source, listener, handler);
    }

    /// <summary>Removes one registration using strongly typed canonical entry points.</summary>
    /// <param name="kind">The manager selector.</param>
    /// <param name="source">The source.</param>
    /// <param name="listener">The target.</param>
    /// <param name="handler">Whether to use a typed delegate.</param>
    private static void Remove(int kind, object? source, Listener? listener, bool handler)
    {
        if (kind == Collection)
        {
            RemoveCollection(source, listener, handler);
            return;
        }

        if (kind == Changed)
        {
            RemoveChanged(source, listener, handler);
            return;
        }

        RemoveChanging(source, listener, handler);
    }

    /// <summary>Registers a collection notification target.</summary>
    /// <param name="source">The source.</param>
    /// <param name="listener">The target.</param>
    /// <param name="handler">Whether to use a typed delegate.</param>
    private static void AddCollection(object? source, Listener? listener, bool handler)
    {
        if (handler)
        {
            CollectionChangedEventManager.AddHandler((INotifyCollectionChanged)source!, listener is null ? null! : listener.ReceiveCollection);
            return;
        }

        CollectionChangedEventManager.AddListener((INotifyCollectionChanged)source!, listener!);
    }

    /// <summary>Registers a changed notification target.</summary>
    /// <param name="source">The source.</param>
    /// <param name="listener">The target.</param>
    /// <param name="handler">Whether to use a typed delegate.</param>
    private static void AddChanged(object? source, Listener? listener, bool handler)
    {
        if (handler)
        {
            CurrentChangedEventManager.AddHandler((ICollectionView)source!, listener is null ? null! : listener.Receive);
            return;
        }

        CurrentChangedEventManager.AddListener((ICollectionView)source!, listener!);
    }

    /// <summary>Registers a changing notification target.</summary>
    /// <param name="source">The source.</param>
    /// <param name="listener">The target.</param>
    /// <param name="handler">Whether to use a typed delegate.</param>
    private static void AddChanging(object? source, Listener? listener, bool handler)
    {
        if (handler)
        {
            CurrentChangingEventManager.AddHandler((ICollectionView)source!, listener is null ? null! : listener.ReceiveChanging);
            return;
        }

        CurrentChangingEventManager.AddListener((ICollectionView)source!, listener!);
    }

    /// <summary>Removes a collection notification target.</summary>
    /// <param name="source">The source.</param>
    /// <param name="listener">The target.</param>
    /// <param name="handler">Whether to use a typed delegate.</param>
    private static void RemoveCollection(object? source, Listener? listener, bool handler)
    {
        if (handler)
        {
            CollectionChangedEventManager.RemoveHandler((INotifyCollectionChanged)source!, listener is null ? null! : listener.ReceiveCollection);
            return;
        }

        CollectionChangedEventManager.RemoveListener((INotifyCollectionChanged)source!, listener!);
    }

    /// <summary>Removes a changed notification target.</summary>
    /// <param name="source">The source.</param>
    /// <param name="listener">The target.</param>
    /// <param name="handler">Whether to use a typed delegate.</param>
    private static void RemoveChanged(object? source, Listener? listener, bool handler)
    {
        if (handler)
        {
            CurrentChangedEventManager.RemoveHandler((ICollectionView)source!, listener is null ? null! : listener.Receive);
            return;
        }

        CurrentChangedEventManager.RemoveListener((ICollectionView)source!, listener!);
    }

    /// <summary>Removes a changing notification target.</summary>
    /// <param name="source">The source.</param>
    /// <param name="listener">The target.</param>
    /// <param name="handler">Whether to use a typed delegate.</param>
    private static void RemoveChanging(object? source, Listener? listener, bool handler)
    {
        if (handler)
        {
            CurrentChangingEventManager.RemoveHandler((ICollectionView)source!, listener is null ? null! : listener.ReceiveChanging);
            return;
        }

        CurrentChangingEventManager.RemoveListener((ICollectionView)source!, listener!);
    }

    /// <summary>Captures a synchronous exception without changing its type.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception or null.</returns>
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

    /// <summary>Runs a scenario on a physical dispatcher owner with deterministic shutdown.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="action">The scenario.</param>
    /// <returns>The observations.</returns>
    private static async Task<T> OnOwner<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() =>
        {
            try
            {
                T result;
                try
                {
                    result = action();
                }
                finally
                {
                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                }

                completion.SetResult(result);
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        owner.Start();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        if (!owner.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The standard event manager owner did not finish.");
        }

        return result;
    }

    /// <summary>Registers a target outside the collecting stack frame.</summary>
    /// <param name="kind">The manager selector.</param>
    /// <param name="source">The live source.</param>
    /// <param name="handler">Whether to register a delegate.</param>
    /// <returns>The target's weak reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleTarget(int kind, object source, bool handler)
    {
        var listener = new Listener();
        Add(kind, source, listener, handler);
        return new(listener);
    }

    /// <summary>Registers a source outside the collecting stack frame.</summary>
    /// <param name="kind">The manager selector.</param>
    /// <param name="listener">The live listener.</param>
    /// <returns>The source's weak reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleSource(int kind, Listener listener)
    {
        var source = CreateSource(kind);
        Add(kind, source, listener, false);
        return new(source);
    }

    /// <summary>Collects weak targets and finalizable intermediates.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Weak event lifetime regressions require collection while a real source or listener stays alive.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Records real event identity and optionally cancels currency changes.</summary>
    private sealed class Listener : IWeakEventListener
    {
        /// <summary>Gets the notification count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the delivering manager.</summary>
        internal Type? ManagerType { get; private set; }

        /// <summary>Gets the last source.</summary>
        internal object? Sender { get; private set; }

        /// <summary>Gets the last original event arguments.</summary>
        internal EventArgs? Args { get; private set; }

        /// <summary>Gets all original event arguments in delivery order.</summary>
        internal List<EventArgs> Events { get; } = [];

        /// <summary>Gets or sets whether to cancel currency changes.</summary>
        internal bool Cancel { get; set; }

        /// <inheritdoc/>
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            ManagerType = managerType;
            Receive(sender, e);
            return true;
        }

        /// <summary>Records a typed collection notification.</summary>
        /// <param name="sender">The source.</param>
        /// <param name="args">The original arguments.</param>
        internal void ReceiveCollection(object? sender, NotifyCollectionChangedEventArgs args) => Receive(sender, args);

        /// <summary>Records a typed currency notification.</summary>
        /// <param name="sender">The source.</param>
        /// <param name="args">The original arguments.</param>
        internal void ReceiveChanging(object? sender, CurrentChangingEventArgs args) => Receive(sender, args);

        /// <summary>Records the original notification and applies requested cancellation.</summary>
        /// <param name="sender">The source.</param>
        /// <param name="args">The original arguments.</param>
        internal void Receive(object? sender, EventArgs args)
        {
            Calls++;
            Sender = sender;
            Args = args;
            Events.Add(args);
            if (!Cancel || args is not CurrentChangingEventArgs changing)
            {
                return;
            }

            changing.Cancel = true;
        }
    }
}
