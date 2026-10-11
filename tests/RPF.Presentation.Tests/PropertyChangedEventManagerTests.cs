// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical property-specific weak event registration and lifetime contracts.</summary>
[NotInParallel]
public sealed class PropertyChangedEventManagerTests
{
    /// <summary>Bounds a physical dispatcher owner.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Names the source argument.</summary>
    private const string SourceParameterName = "source";

    /// <summary>Names the listener argument.</summary>
    private const string ListenerParameterName = "listener";

    /// <summary>Names the handler argument.</summary>
    private const string HandlerParameterName = "handler";

    /// <summary>Names the property-name argument.</summary>
    private const string PropertyParameterName = "propertyName";

    /// <summary>Identifies a property bucket.</summary>
    private const string NameProperty = "Name";

    /// <summary>Identifies an unrelated property bucket.</summary>
    private const string OtherProperty = "Other";

    /// <summary>Identifies the canonical aggregate-cache key.</summary>
    private const string AllListenersProperty = "<All Listeners>";

    /// <summary>Checks the private constructor, public registration signatures and protected overrides.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SurfaceMatchesTheCanonicalPropertyManager()
    {
        var type = typeof(PropertyChangedEventManager);
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic);
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(WeakEventManager));
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsPrivate).IsTrue();
        await Assert.That(constructors[0].GetParameters().Length).IsEqualTo(0);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        const int methodCount = 4;
        await Assert.That(methods.Length).IsEqualTo(methodCount);
        foreach (var method in methods)
        {
            await VerifyRegistrationMethod(method);
        }

        var overrides = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var count = 0;
        foreach (var method in overrides)
        {
            if (method.Name is "NewListenerList" or "StartListening" or "StopListening" or "Purge")
            {
                await Assert.That(method.IsFamily).IsTrue();
                await Assert.That(method.IsVirtual).IsTrue();
                await Assert.That(method.GetBaseDefinition().DeclaringType).IsEqualTo(typeof(WeakEventManager));
                count++;
            }
        }

        await Assert.That(count).IsEqualTo(methodCount);
    }

    /// <summary>Checks the intentionally different listener and handler null guards.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullGuardsPreserveCanonicalValidationOrder()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var listener = new Listener();
            return (
                AddBoth: Capture(static () => PropertyChangedEventManager.AddListener(null!, null!, NameProperty)),
                AddListener: Capture(() => PropertyChangedEventManager.AddListener(source, null!, NameProperty)),
                RemoveBoth: Capture(static () => PropertyChangedEventManager.RemoveListener(null!, null!, NameProperty)),
                RemoveNullSource: Capture(() => PropertyChangedEventManager.RemoveListener(null!, listener, NameProperty)),
                AddHandler: Capture(static () => PropertyChangedEventManager.AddHandler(null!, null!, NameProperty)),
                RemoveHandler: Capture(static () => PropertyChangedEventManager.RemoveHandler(null!, null!, NameProperty)),
                AddHandlerNullSource: Capture(() => PropertyChangedEventManager.AddHandler(null!, listener.Receive, NameProperty)),
                RemoveHandlerNullSource: Capture(() => PropertyChangedEventManager.RemoveHandler(null!, listener.Receive, NameProperty)), source.Adds);
        });
        await Assert.That((result.AddBoth as ArgumentNullException)?.ParamName).IsEqualTo(SourceParameterName);
        await Assert.That((result.AddListener as ArgumentNullException)?.ParamName).IsEqualTo(ListenerParameterName);
        await Assert.That((result.RemoveBoth as ArgumentNullException)?.ParamName).IsEqualTo(ListenerParameterName);
        await Assert.That(result.RemoveNullSource).IsNull();
        await Assert.That((result.AddHandler as ArgumentNullException)?.ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That((result.RemoveHandler as ArgumentNullException)?.ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(result.AddHandlerNullSource).IsTypeOf<NullReferenceException>();
        await Assert.That(result.RemoveHandlerNullSource).IsNull();
        await Assert.That(result.Adds).IsEqualTo(0);
    }

    /// <summary>Checks null property keys fail after source subscription rather than at a public guard.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FreshNullPropertyRegistrationsSubscribeBeforeDictionaryFailure()
    {
        var result = await OnOwner(static () =>
        {
            var listenerSource = new PropertySource();
            var handlerSource = new PropertySource();
            var listener = new Listener();
            var listenerError = Capture(() => PropertyChangedEventManager.AddListener(listenerSource, listener, null!));
            var handlerError = Capture(() => PropertyChangedEventManager.AddHandler(handlerSource, listener.Receive, null!));
            return (listenerError, handlerError, ListenerAdds: listenerSource.Adds, HandlerAdds: handlerSource.Adds);
        });
        await Assert.That(result.listenerError is ArgumentNullException).IsTrue();
        await Assert.That(result.handlerError is ArgumentNullException).IsTrue();
        await Assert.That((result.listenerError as ArgumentNullException)?.ParamName == PropertyParameterName).IsFalse();
        await Assert.That((result.handlerError as ArgumentNullException)?.ParamName == PropertyParameterName).IsFalse();
        await Assert.That(result.ListenerAdds).IsEqualTo(1);
        await Assert.That(result.HandlerAdds).IsEqualTo(1);
    }

    /// <summary>Checks case-insensitive routing and unrelated-property isolation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PropertyBucketsAreCaseInsensitiveAndIgnoreUnrelatedChanges()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var listener = new Listener();
            PropertyChangedEventManager.AddListener(source, listener, NameProperty);
            source.Publish(new(OtherProperty));
            var unrelatedCalls = listener.Calls;
            source.Publish(new("nAmE"));
            PropertyChangedEventManager.RemoveListener(source, listener, "NAME");
            source.Publish(new(NameProperty));
            return (unrelatedCalls, listener.Calls, source.Adds, source.Removes, source.Subscribers);
        });
        await Assert.That(result.unrelatedCalls).IsEqualTo(0);
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.Adds).IsEqualTo(1);
        await Assert.That(result.Removes).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks a named notification delivers its specific bucket before the wildcard bucket.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SpecificBucketPrecedesWildcardRegardlessOfRegistrationOrder()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var order = new List<string>();
            var wildcard = new Listener(order, "wildcard");
            var specific = new Listener(order, "specific");
            PropertyChangedEventManager.AddListener(source, wildcard, string.Empty);
            PropertyChangedEventManager.AddHandler(source, specific.Receive, NameProperty);
            source.Publish(new(NameProperty));
            var namedOrder = string.Join(',', order);
            order.Clear();
            source.Publish(new(OtherProperty));
            GC.KeepAlive(specific);
            GC.KeepAlive(wildcard);
            return (namedOrder, OtherOrder: string.Join(',', order), source.Adds);
        });
        await Assert.That(result.namedOrder).IsEqualTo("specific,wildcard");
        await Assert.That(result.OtherOrder).IsEqualTo("wildcard");
        await Assert.That(result.Adds).IsEqualTo(1);
    }

    /// <summary>Checks duplicate listener removal removes the last matching registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateListenerRemovalPreservesEarlierRegistrationOrder()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var order = new List<string>();
            var first = new Listener(order, "first");
            var second = new Listener(order, "second");
            PropertyChangedEventManager.AddListener(source, first, NameProperty);
            PropertyChangedEventManager.AddListener(source, second, NameProperty);
            PropertyChangedEventManager.AddListener(source, first, NameProperty);
            source.Publish(new(NameProperty));
            var duplicates = string.Join(',', order);
            order.Clear();
            PropertyChangedEventManager.RemoveListener(source, first, NameProperty);
            source.Publish(new(NameProperty));
            PropertyChangedEventManager.RemoveListener(source, first, NameProperty);
            PropertyChangedEventManager.RemoveListener(source, second, NameProperty);
            return (duplicates, Remaining: string.Join(',', order), source.Adds, source.Removes, source.Subscribers);
        });
        await Assert.That(result.duplicates).IsEqualTo("first,second,first");
        await Assert.That(result.Remaining).IsEqualTo("first,second");
        await Assert.That(result.Adds).IsEqualTo(1);
        await Assert.That(result.Removes).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks duplicate typed handlers share a subscription and remove one registration at a time.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateHandlersDetachOnlyAfterTheirLastRemoval()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var listener = new Listener();
            EventHandler<PropertyChangedEventArgs> handler = listener.Receive;
            PropertyChangedEventManager.RemoveHandler(source, handler, NameProperty);
            PropertyChangedEventManager.AddHandler(source, handler, NameProperty);
            PropertyChangedEventManager.AddHandler(source, handler, NameProperty);
            source.Publish(new(NameProperty));
            var duplicateCalls = listener.Calls;
            PropertyChangedEventManager.RemoveHandler(source, handler, NameProperty);
            source.Publish(new(NameProperty));
            PropertyChangedEventManager.RemoveHandler(source, handler, NameProperty);
            PropertyChangedEventManager.RemoveHandler(source, handler, NameProperty);
            source.Publish(new(NameProperty));
            return (duplicateCalls, listener.Calls, source.Adds, source.Removes, source.Subscribers);
        });
        const int duplicates = 2;
        const int totalCalls = 3;
        await Assert.That(result.duplicateCalls).IsEqualTo(duplicates);
        await Assert.That(result.Calls).IsEqualTo(totalCalls);
        await Assert.That(result.Adds).IsEqualTo(1);
        await Assert.That(result.Removes).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks null and empty raised property names notify each registration in all buckets once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullAndEmptyNotificationsBroadcastEveryRegistrationOnce()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var specific = new Listener();
            var wildcard = new Listener();
            var multiple = new Listener();
            PropertyChangedEventManager.AddListener(source, specific, NameProperty);
            PropertyChangedEventManager.AddHandler(source, wildcard.Receive, string.Empty);
            PropertyChangedEventManager.AddHandler(source, multiple.Receive, NameProperty);
            PropertyChangedEventManager.AddHandler(source, multiple.Receive, OtherProperty);
            source.Publish(new(null));
            var firstSpecific = specific.Calls;
            var firstWildcard = wildcard.Calls;
            var firstMultiple = multiple.Calls;
            source.Publish(new(string.Empty));
            return (firstSpecific, firstWildcard, firstMultiple, Specific: specific.Calls, Wildcard: wildcard.Calls, Multiple: multiple.Calls);
        });
        const int oncePerTwoBuckets = 2;
        const int twicePerTwoBuckets = 4;
        await Assert.That(result.firstSpecific).IsEqualTo(1);
        await Assert.That(result.firstWildcard).IsEqualTo(1);
        await Assert.That(result.firstMultiple).IsEqualTo(oncePerTwoBuckets);
        await Assert.That(result.Specific).IsEqualTo(oncePerTwoBuckets);
        await Assert.That(result.Wildcard).IsEqualTo(oncePerTwoBuckets);
        await Assert.That(result.Multiple).IsEqualTo(twicePerTwoBuckets);
    }

    /// <summary>Checks the canonical cached aggregate delays detachment after the last explicit removal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LastRemovalAfterBroadcastRetainsSubscriptionUntilCleanup()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var listener = new Listener();
            PropertyChangedEventManager.AddListener(source, listener, NameProperty);
            source.Publish(new(string.Empty));
            PropertyChangedEventManager.RemoveListener(source, listener, NameProperty);
            var subscribersAfterRemoval = source.Subscribers;
            var removesAfterRemoval = source.Removes;
            source.Publish(new(NameProperty));
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            return (subscribersAfterRemoval, removesAfterRemoval, listener.Calls, source.Subscribers, source.Removes);
        });
        await Assert.That(result.subscribersAfterRemoval).IsEqualTo(1);
        await Assert.That(result.removesAfterRemoval).IsEqualTo(0);
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
        await Assert.That(result.Removes).IsEqualTo(1);
    }

    /// <summary>Checks typed handlers and weak listeners receive the original sender, arguments and manager identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeliveryPreservesSenderArgumentsAndManagerType()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var weak = new Listener();
            var typed = new Listener();
            var args = new PropertyChangedEventArgs(NameProperty);
            PropertyChangedEventManager.AddListener(source, weak, NameProperty);
            PropertyChangedEventManager.AddHandler(source, typed.Receive, NameProperty);
            source.Publish(args);
            return (WeakSender: ReferenceEquals(weak.Sender, source), TypedSender: ReferenceEquals(typed.Sender, source),
                WeakArgs: ReferenceEquals(weak.Args, args), TypedArgs: ReferenceEquals(typed.Args, args), weak.ManagerType, WeakCalls: weak.Calls, TypedCalls: typed.Calls);
        });
        await Assert.That(result.WeakSender).IsTrue();
        await Assert.That(result.TypedSender).IsTrue();
        await Assert.That(result.WeakArgs).IsTrue();
        await Assert.That(result.TypedArgs).IsTrue();
        await Assert.That(result.ManagerType).IsEqualTo(typeof(PropertyChangedEventManager));
        await Assert.That(result.WeakCalls).IsEqualTo(1);
        await Assert.That(result.TypedCalls).IsEqualTo(1);
    }

    /// <summary>Checks the reserved aggregate-key spelling is accepted and invalidated by canonical registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReservedAggregateKeyIsAcceptedWithCanonicalInvalidation()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var listener = new Listener();
            var error = Capture(() => PropertyChangedEventManager.AddListener(source, listener, AllListenersProperty));
            source.Publish(new(AllListenersProperty));
            PropertyChangedEventManager.RemoveListener(source, listener, AllListenersProperty);
            return (error, listener.Calls, source.Adds, source.Removes, source.Subscribers);
        });
        await Assert.That(result.error).IsNull();
        await Assert.That(result.Calls).IsEqualTo(0);
        await Assert.That(result.Adds).IsEqualTo(1);
        await Assert.That(result.Removes).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks a held source and populated broadcast cache do not retain a typed handler target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSourceAndBroadcastCacheDoNotRetainHandlerTarget()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var collectible = AddCollectibleTarget(source, true);
            var retained = new Listener();
            PropertyChangedEventManager.AddHandler(source, retained.Receive, NameProperty);
            source.Publish(new(string.Empty));
            Collect();
            source.Publish(new(NameProperty));
            GC.KeepAlive(source);
            return (collectible.IsAlive, retained.Calls);
        });
        const int retainedCalls = 2;
        await Assert.That(result.IsAlive).IsFalse();
        await Assert.That(result.Calls).IsEqualTo(retainedCalls);
    }

    /// <summary>Checks a held source and populated broadcast cache do not retain a weak listener.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSourceAndBroadcastCacheDoNotRetainWeakListener()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var collectible = AddCollectibleTarget(source, false);
            var retained = new Listener();
            PropertyChangedEventManager.AddListener(source, retained, NameProperty);
            source.Publish(new(null));
            Collect();
            source.Publish(new(NameProperty));
            GC.KeepAlive(source);
            return (collectible.IsAlive, retained.Calls);
        });
        const int retainedCalls = 2;
        await Assert.That(result.IsAlive).IsFalse();
        await Assert.That(result.Calls).IsEqualTo(retainedCalls);
    }

    /// <summary>Checks held targets do not retain a source while another held source remains usable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveTargetsDoNotRetainTheirSource()
    {
        var result = await OnOwner(static () =>
        {
            var retained = new Listener();
            var collectible = AddCollectibleSource(retained);
            var held = new PropertySource();
            PropertyChangedEventManager.AddHandler(held, retained.Receive, NameProperty);
            Collect();
            var alive = collectible.IsAlive;
            held.Publish(new(NameProperty));
            GC.KeepAlive(retained);
            return (alive, retained.Calls);
        });
        await Assert.That(result.alive).IsFalse();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks shutdown detaches a shared subscription containing listeners and typed handlers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DispatcherShutdownDetachesTheSource()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var listener = new Listener();
            PropertyChangedEventManager.AddListener(source, listener, NameProperty);
            PropertyChangedEventManager.AddHandler(source, listener.Receive, OtherProperty);
            source.Publish(new(string.Empty));
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            source.Publish(new(string.Empty));
            return (listener.Calls, source.Adds, source.Subscribers, source.Removes);
        });
        const int registrations = 2;
        await Assert.That(result.Calls).IsEqualTo(registrations);
        await Assert.That(result.Adds).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
        await Assert.That(result.Removes).IsEqualTo(1);
    }

    /// <summary>Checks callback exceptions propagate unchanged and explicit removal restores delivery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallbackExceptionsPropagateAndDoNotPreventRemoval()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var expected = new InvalidOperationException("Expected callback failure.");
            EventHandler<PropertyChangedEventArgs> throwing = (_, _) => throw expected;
            var listener = new Listener();
            PropertyChangedEventManager.AddHandler(source, throwing, NameProperty);
            PropertyChangedEventManager.AddListener(source, listener, NameProperty);
            var observed = Capture(() => source.Publish(new(NameProperty)));
            var interruptedCalls = listener.Calls;
            PropertyChangedEventManager.RemoveHandler(source, throwing, NameProperty);
            source.Publish(new(NameProperty));
            return (SameError: ReferenceEquals(expected, observed), interruptedCalls, listener.Calls);
        });
        await Assert.That(result.SameError).IsTrue();
        await Assert.That(result.interruptedCalls).IsEqualTo(0);
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks one public registration method's canonical signature.</summary>
    /// <param name="method">The declared registration method.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRegistrationMethod(MethodInfo method)
    {
        const int parameterCount = 3;
        var parameters = method.GetParameters();
        var isListener = method.Name is "AddListener" or "RemoveListener";
        await Assert.That(isListener || method.Name is "AddHandler" or "RemoveHandler").IsTrue();
        await Assert.That(method.IsStatic).IsTrue();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(parameters.Length).IsEqualTo(parameterCount);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(INotifyPropertyChanged));
        await Assert.That(parameters[0].Name).IsEqualTo(SourceParameterName);
        await Assert.That(parameters[1].ParameterType).IsEqualTo(isListener ? typeof(IWeakEventListener) : typeof(EventHandler<PropertyChangedEventArgs>));
        await Assert.That(parameters[1].Name).IsEqualTo(isListener ? ListenerParameterName : HandlerParameterName);
        await Assert.That(parameters[2].ParameterType).IsEqualTo(typeof(string));
        await Assert.That(parameters[2].Name).IsEqualTo(PropertyParameterName);
    }

    /// <summary>Captures an exact synchronous exception.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The observed exception or null.</returns>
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

    /// <summary>Runs a scenario on a physical dispatcher owner with unconditional shutdown.</summary>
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
            throw new TimeoutException("The property event test owner did not finish.");
        }

        return result;
    }

    /// <summary>Registers a target outside the collecting stack frame.</summary>
    /// <param name="source">The held source.</param>
    /// <param name="handler">Whether to register a typed handler.</param>
    /// <returns>The weak target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleTarget(PropertySource source, bool handler)
    {
        var listener = new Listener();
        if (handler)
        {
            PropertyChangedEventManager.AddHandler(source, listener.Receive, NameProperty);
        }
        else
        {
            PropertyChangedEventManager.AddListener(source, listener, NameProperty);
        }

        return new(listener);
    }

    /// <summary>Registers a source outside the collecting stack frame.</summary>
    /// <param name="listener">The held targets.</param>
    /// <returns>The weak source.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleSource(Listener listener)
    {
        var source = new PropertySource();
        PropertyChangedEventManager.AddListener(source, listener, NameProperty);
        PropertyChangedEventManager.AddHandler(source, listener.Receive, OtherProperty);
        return new(source);
    }

    /// <summary>Completes collection of weak targets and finalizable intermediates.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Weak event lifetime regressions require collection while a genuine source or target remains alive.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Publishes property notifications with observable subscription boundaries.</summary>
    private sealed class PropertySource : INotifyPropertyChanged
    {
        /// <summary>Stores the actual event registrations.</summary>
        private PropertyChangedEventHandler? _propertyChanged;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                Adds++;
                _propertyChanged += value;
            }

            remove
            {
                Removes++;
                _propertyChanged -= value;
            }
        }

        /// <summary>Gets the subscription count.</summary>
        internal int Subscribers => _propertyChanged?.GetInvocationList().Length ?? 0;

        /// <summary>Gets the event addition count.</summary>
        internal int Adds { get; private set; }

        /// <summary>Gets the event removal count.</summary>
        internal int Removes { get; private set; }

        /// <summary>Publishes the original argument instance.</summary>
        /// <param name="args">The notification arguments.</param>
        internal void Publish(PropertyChangedEventArgs args) => _propertyChanged?.Invoke(this, args);
    }

    /// <summary>Records weak-listener and typed-handler delivery.</summary>
    private sealed class Listener : IWeakEventListener
    {
        /// <summary>Stores the optional delivery order.</summary>
        private readonly List<string>? _order;

        /// <summary>Stores the optional order label.</summary>
        private readonly string? _label;

        /// <summary>Initializes a new instance of the <see cref="Listener"/> class.</summary>
        /// <param name="order">The optional delivery order.</param>
        /// <param name="label">The optional label.</param>
        internal Listener(List<string>? order = null, string? label = null)
        {
            _order = order;
            _label = label;
        }

        /// <summary>Gets the delivery count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the last sender.</summary>
        internal object? Sender { get; private set; }

        /// <summary>Gets the last original arguments.</summary>
        internal PropertyChangedEventArgs? Args { get; private set; }

        /// <summary>Gets the last weak event manager type.</summary>
        internal Type? ManagerType { get; private set; }

        /// <inheritdoc/>
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            ManagerType = managerType;
            Receive(sender, (PropertyChangedEventArgs)e);
            return true;
        }

        /// <summary>Records the original notification.</summary>
        /// <param name="sender">The original source.</param>
        /// <param name="args">The original arguments.</param>
        internal void Receive(object? sender, PropertyChangedEventArgs args)
        {
            Calls++;
            Sender = sender;
            Args = args;
            if (_label is null)
            {
                return;
            }

            _order?.Add(_label);
        }
    }
}
