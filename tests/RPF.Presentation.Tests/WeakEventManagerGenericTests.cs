// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the reflected generic weak manager through genuine source events.</summary>
[NotInParallel]
public sealed class WeakEventManagerGenericTests
{
    /// <summary>Bounds a physical dispatcher owner.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Names an event absent from the test source.</summary>
    private const string MissingEventName = nameof(MissingEventName);

    /// <summary>Names the validated handler parameter.</summary>
    private const string HandlerParameterName = "handler";

    /// <summary>Defines a compatible event delegate without using EventHandler.</summary>
    /// <param name="sender">The source.</param>
    /// <param name="args">The event arguments.</param>
    private delegate void CompatibleHandler(object? sender, PayloadArgs args);

    /// <summary>Defines an event signature the manager cannot deliver.</summary>
    /// <param name="value">The incompatible event value.</param>
    private delegate void IncompatibleHandler(int value);

    /// <summary>Checks the public shape, unconstrained source and protected overrides.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SurfaceMatchesTheCanonicalGenericManager()
    {
        const int protectedOverrideCount = 3;
        var type = typeof(WeakEventManager<,>);
        var parameters = type.GetGenericArguments();
        var constructors = type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance);
        var methods = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var overrideNames = new List<string>();
        foreach (var method in methods)
        {
            if (method.IsFamily && method.IsVirtual)
            {
                overrideNames.Add(method.Name);
            }
        }

        overrideNames.Sort(StringComparer.Ordinal);
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(WeakEventManager));
        await Assert.That(parameters[0].GenericParameterAttributes).IsEqualTo(GenericParameterAttributes.None);
        await Assert.That(parameters[0].GetGenericParameterConstraints().Length).IsEqualTo(0);
        var argumentConstraints = parameters[1].GetGenericParameterConstraints();
        await Assert.That(argumentConstraints.Length).IsEqualTo(1);
        await Assert.That(argumentConstraints[0]).IsEqualTo(typeof(EventArgs));
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsPrivate).IsTrue();
        var constructorParameters = constructors[0].GetParameters();
        await Assert.That(constructorParameters.Length).IsEqualTo(1);
        await Assert.That(constructorParameters[0].ParameterType).IsEqualTo(typeof(string));
        await Assert.That(overrideNames.Count).IsEqualTo(protectedOverrideCount);
        await Assert.That(string.Join(",", overrideNames))
            .IsEqualTo("NewListenerList,StartListening,StopListening");
        var add = typeof(WeakEventManager<Source, PayloadArgs>).GetMethod(nameof(WeakEventManager<,>.AddHandler))!;
        await Assert.That(add.IsStatic).IsTrue();
        await Assert.That(add.GetParameters()[0].ParameterType).IsEqualTo(typeof(Source));
        await Assert.That(add.GetParameters()[1].ParameterType).IsEqualTo(typeof(string));
        await Assert.That(add.GetParameters()[2].ParameterType).IsEqualTo(typeof(EventHandler<PayloadArgs>));
    }

    /// <summary>Checks duplicate handlers share a subscription and detach one occurrence at a time.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateHandlersShareOneSubscriptionUntilFinalRemoval()
    {
        const int expectedFirstCalls = 2;
        const int expectedTotalCalls = 3;
        var result = await OnOwner(static () =>
        {
            var source = new Source();
            var listener = new Listener();
            var args = new PayloadArgs();
            EventHandler<PayloadArgs> handler = listener.Receive;
            WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Primary), handler);
            WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Primary), handler);
            var subscribed = source.PrimarySubscribers;
            source.PublishPrimary(args);
            var firstCalls = listener.Calls;
            WeakEventManager<Source, PayloadArgs>.RemoveHandler(source, nameof(Source.Primary), handler);
            source.PublishPrimary(args);
            var remaining = source.PrimarySubscribers;
            WeakEventManager<Source, PayloadArgs>.RemoveHandler(source, nameof(Source.Primary), handler);
            WeakEventManager<Source, PayloadArgs>.RemoveHandler(source, nameof(Source.Primary), handler);
            source.PublishPrimary(args);
            return (subscribed, remaining, Detached: source.PrimarySubscribers, firstCalls, listener.Calls,
                Sender: ReferenceEquals(listener.Sender, source), Args: ReferenceEquals(listener.Args, args));
        });
        await Assert.That(result.subscribed).IsEqualTo(1);
        await Assert.That(result.remaining).IsEqualTo(1);
        await Assert.That(result.Detached).IsEqualTo(0);
        await Assert.That(result.firstCalls).IsEqualTo(expectedFirstCalls);
        await Assert.That(result.Calls).IsEqualTo(expectedTotalCalls);
        await Assert.That(result.Sender).IsTrue();
        await Assert.That(result.Args).IsTrue();
    }

    /// <summary>Checks separate names and source instances have independent delivery and detachment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EventNamesAndSourceInstancesHaveIndependentSubscriptions()
    {
        const int expectedFirstCalls = 2;
        var result = await OnOwner(static () =>
        {
            var first = new Source();
            var second = new Source();
            var primary = new Listener();
            var secondary = new Listener();
            EventHandler<PayloadArgs> primaryHandler = primary.Receive;
            EventHandler<PayloadArgs> secondaryHandler = secondary.Receive;
            WeakEventManager<Source, PayloadArgs>.AddHandler(first, nameof(Source.Primary), primaryHandler);
            WeakEventManager<Source, PayloadArgs>.AddHandler(second, nameof(Source.Primary), primaryHandler);
            WeakEventManager<Source, PayloadArgs>.AddHandler(first, nameof(Source.Secondary), secondaryHandler);
            first.PublishPrimary(new());
            WeakEventManager<Source, PayloadArgs>.RemoveHandler(first, nameof(Source.Primary), primaryHandler);
            first.PublishPrimary(new());
            second.PublishPrimary(new());
            first.PublishSecondary(new());
            return (primary.Calls, SecondaryCalls: secondary.Calls, FirstPrimary: first.PrimarySubscribers,
                SecondPrimary: second.PrimarySubscribers, first.SecondarySubscribers);
        });
        await Assert.That(result.Calls).IsEqualTo(expectedFirstCalls);
        await Assert.That(result.SecondaryCalls).IsEqualTo(1);
        await Assert.That(result.FirstPrimary).IsEqualTo(0);
        await Assert.That(result.SecondPrimary).IsEqualTo(1);
        await Assert.That(result.SecondarySubscribers).IsEqualTo(1);
    }

    /// <summary>Checks handler validation precedes source and event-name processing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullHandlerAlwaysFailsBeforeOtherArguments()
    {
        var result = await OnOwner(static () => (
            Add: Capture(static () => WeakEventManager<Source, PayloadArgs>.AddHandler(null!, null!, null!)),
            Remove: Capture(static () => WeakEventManager<Source, PayloadArgs>.RemoveHandler(null!, null!, null!)),
            MissingAdd: Capture(static () => WeakEventManager<Source, PayloadArgs>.AddHandler(null!, MissingEventName, null!)),
            MissingRemove: Capture(static () => WeakEventManager<Source, PayloadArgs>.RemoveHandler(null!, MissingEventName, null!))));
        await Assert.That((result.Add as ArgumentNullException)?.ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That((result.Remove as ArgumentNullException)?.ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That((result.MissingAdd as ArgumentNullException)?.ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That((result.MissingRemove as ArgumentNullException)?.ParamName).IsEqualTo(HandlerParameterName);
    }

    /// <summary>Checks invalid names are resolved even for removal before any registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingEmptyAndWrongCaseNamesHaveCanonicalErrors()
    {
        var result = await OnOwner(static () =>
        {
            var source = new Source();
            var listener = new Listener();
            EventHandler<PayloadArgs> handler = listener.Receive;
            string[] names = [string.Empty, MissingEventName, "primary"];
            var errors = new (string Name, Exception? Add, Exception? Remove)[names.Length];
            for (var index = 0; index < names.Length; index++)
            {
                var name = names[index];
                errors[index] = (
                    name,
                    Capture(() => WeakEventManager<Source, PayloadArgs>.AddHandler(source, name, handler)),
                    Capture(() => WeakEventManager<Source, PayloadArgs>.RemoveHandler(source, name, handler)));
            }

            return (errors,
                NullAdd: Capture(() => WeakEventManager<Source, PayloadArgs>.AddHandler(source, null!, handler)),
                NullRemove: Capture(() => WeakEventManager<Source, PayloadArgs>.RemoveHandler(source, null!, handler)));
        });
        foreach (var error in result.errors)
        {
            var expected = $"'{error.Name}' event not found on type '{typeof(Source).FullName}'.";
            await Assert.That(error.Add).IsTypeOf<ArgumentException>();
            await Assert.That(error.Remove).IsTypeOf<ArgumentException>();
            await Assert.That(error.Add?.Message).IsEqualTo(expected);
            await Assert.That(error.Remove?.Message).IsEqualTo(expected);
        }

        await Assert.That(result.NullAdd).IsTypeOf<NullReferenceException>();
        await Assert.That(result.NullRemove).IsTypeOf<NullReferenceException>();
    }

    /// <summary>Checks the thread registry keys omit the event argument type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DifferentArgumentTypesCollideOnlyOnTheSameOwner()
    {
        var collision = await OnOwner(static () =>
        {
            var source = new Source();
            var listener = new Listener();
            EventHandler<PayloadArgs> typed = listener.Receive;
            EventHandler<EventArgs> broad = listener.ReceiveBroad;
            WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Primary), typed);
            return (
                Add: Capture(() => WeakEventManager<Source, EventArgs>.AddHandler(source, nameof(Source.Primary), broad)),
                Remove: Capture(() => WeakEventManager<Source, EventArgs>.RemoveHandler(source, nameof(Source.Primary), broad)));
        });
        var callsOnAnotherOwner = await OnOwner(static () =>
        {
            var source = new Source();
            var listener = new Listener();
            WeakEventManager<Source, EventArgs>.AddHandler(source, nameof(Source.Primary), listener.ReceiveBroad);
            source.PublishPrimary(new());
            GC.KeepAlive(listener);
            return listener.Calls;
        });
        await Assert.That(collision.Add).IsTypeOf<InvalidCastException>();
        await Assert.That(collision.Remove).IsTypeOf<InvalidCastException>();
        await Assert.That(callsOnAnotherOwner).IsEqualTo(1);
    }

    /// <summary>Checks reflection accepts compatible custom delegates and rejects incompatible signatures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EventDelegateCompatibilityComesFromReflectedDeliveryBinding()
    {
        var result = await OnOwner(static () =>
        {
            var source = new Source();
            var listener = new Listener();
            EventHandler<PayloadArgs> handler = listener.Receive;
            WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Compatible), handler);
            source.PublishCompatible(new());
            var failure = Capture(() => WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Incompatible), handler));
            WeakEventManager<Source, PayloadArgs>.RemoveHandler(source, nameof(Source.Compatible), handler);
            return (listener.Calls, failure, source.CompatibleSubscribers);
        });
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.failure).IsTypeOf<ArgumentException>();
        await Assert.That(result.CompatibleSubscribers).IsEqualTo(0);
    }

    /// <summary>Checks lookup includes public events inherited from a base source type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicInheritedEventsAttachAndDetach()
    {
        var result = await OnOwner(static () =>
        {
            var source = new DerivedSource();
            var listener = new Listener();
            EventHandler<PayloadArgs> handler = listener.Receive;
            WeakEventManager<DerivedSource, PayloadArgs>.AddHandler(source, nameof(BaseSource.Inherited), handler);
            source.Publish(new());
            WeakEventManager<DerivedSource, PayloadArgs>.RemoveHandler(source, nameof(BaseSource.Inherited), handler);
            source.Publish(new());
            return (listener.Calls, source.Subscribers);
        });
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks static reflected events use the null source and preserve the null sender.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullSourceSupportsStaticEvents()
    {
        var result = await OnOwner(static () =>
        {
            var listener = new Listener();
            EventHandler<PayloadArgs> handler = listener.Receive;
            try
            {
                WeakEventManager<Source, PayloadArgs>.AddHandler(null!, nameof(Source.StaticRaised), handler);
                Source.PublishStatic(new());
                var subscribed = Source.StaticSubscribers;
                WeakEventManager<Source, PayloadArgs>.RemoveHandler(null!, nameof(Source.StaticRaised), handler);
                Source.PublishStatic(new());
                return (listener.Calls, subscribed, Detached: Source.StaticSubscribers, NullSender: listener.Sender is null);
            }
            finally
            {
                WeakEventManager<Source, PayloadArgs>.RemoveHandler(null!, nameof(Source.StaticRaised), handler);
            }
        });
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.subscribed).IsEqualTo(1);
        await Assert.That(result.Detached).IsEqualTo(0);
        await Assert.That(result.NullSender).IsTrue();
    }

    /// <summary>Checks null instance failure matches reflection and leaves no empty shutdown entry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullInstanceUsesTheReflectedAccessorFailure()
    {
        var result = await OnOwner(static () =>
        {
            var listener = new Listener();
            EventHandler<PayloadArgs> handler = listener.Receive;
            var eventInfo = typeof(Source).GetEvent(nameof(Source.Primary))!;
            var expected = Capture(() => eventInfo.AddEventHandler(null, handler));
            var actual = Capture(() => WeakEventManager<Source, PayloadArgs>.AddHandler(null!, nameof(Source.Primary), handler));
            var cleanup = Capture(() => WeakEventManager<Source, PayloadArgs>.RemoveHandler(null!, nameof(Source.Primary), handler));
            var removeAgain = Capture(() => WeakEventManager<Source, PayloadArgs>.RemoveHandler(null!, nameof(Source.Primary), handler));
            return (Expected: expected?.GetType(), Actual: actual?.GetType(), Cleanup: cleanup?.GetType(), removeAgain);
        });
        await Assert.That(result.Expected).IsNotNull();
        await Assert.That(result.Actual).IsEqualTo(result.Expected);
        await Assert.That(result.Cleanup).IsEqualTo(result.Expected);
        await Assert.That(result.removeAgain).IsNull();
    }

    /// <summary>Checks registration does not prevalidate event argument narrowing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IncompatibleRuntimeArgumentsFailDuringTypedDelivery()
    {
        var result = await OnOwner(static () =>
        {
            var source = new Source();
            var listener = new Listener();
            EventHandler<PayloadArgs> handler = listener.Receive;
            WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Broad), handler);
            var failure = Capture(() => source.PublishBroad(EventArgs.Empty));
            source.PublishBroad(new PayloadArgs());
            WeakEventManager<Source, PayloadArgs>.RemoveHandler(source, nameof(Source.Broad), handler);
            return (failure, listener.Calls, source.BroadSubscribers);
        });
        await Assert.That(result.failure).IsTypeOf<InvalidCastException>();
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.BroadSubscribers).IsEqualTo(0);
    }

    /// <summary>Checks handler exceptions propagate unchanged and later removal remains usable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandlerFailurePropagatesAndReleasesTheDeliverySnapshot()
    {
        var result = await OnOwner(static () =>
        {
            var source = new Source();
            var expected = new InvalidOperationException("Handler failure.");
            var first = new Listener(() => throw expected);
            var later = new Listener();
            EventHandler<PayloadArgs> firstHandler = first.Receive;
            EventHandler<PayloadArgs> laterHandler = later.Receive;
            WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Primary), firstHandler);
            WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Primary), laterHandler);
            var actual = Capture(() => source.PublishPrimary(new()));
            var beforeRemoval = later.Calls;
            WeakEventManager<Source, PayloadArgs>.RemoveHandler(source, nameof(Source.Primary), firstHandler);
            source.PublishPrimary(new());
            return (SameFailure: ReferenceEquals(expected, actual), beforeRemoval, later.Calls);
        });
        await Assert.That(result.SameFailure).IsTrue();
        await Assert.That(result.beforeRemoval).IsEqualTo(0);
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks reentrant changes affect the next delivery while preserving the active snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantChangesPreserveTheCurrentDelivery()
    {
        var result = await OnOwner(static () =>
        {
            var source = new Source();
            var calls = new List<string>();
            var later = new Listener(() => calls.Add("later"));
            var added = new Listener(() => calls.Add("added"));
            EventHandler<PayloadArgs> laterHandler = later.Receive;
            EventHandler<PayloadArgs> addedHandler = added.Receive;
            var changed = false;
            var first = new Listener(() =>
            {
                calls.Add("first");
                if (changed)
                {
                    return;
                }

                changed = true;
                WeakEventManager<Source, PayloadArgs>.RemoveHandler(source, nameof(Source.Primary), laterHandler);
                WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Primary), addedHandler);
            });
            WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Primary), first.Receive);
            WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Primary), laterHandler);
            source.PublishPrimary(new());
            source.PublishPrimary(new());
            GC.KeepAlive(first);
            GC.KeepAlive(later);
            GC.KeepAlive(added);
            return string.Join(",", calls);
        });
        await Assert.That(result).IsEqualTo("first,later,first,added");
    }

    /// <summary>Checks a live source does not retain a registered handler target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSourceDoesNotRetainTheHandlerTarget()
    {
        var alive = await OnOwner(static () =>
        {
            var source = new Source();
            var target = AddCollectibleTarget(source);
            Collect();
            source.PublishPrimary(new());
            GC.KeepAlive(source);
            return target.IsAlive;
        });
        await Assert.That(alive).IsFalse();
    }

    /// <summary>Checks a live handler target does not retain the event source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveHandlerTargetDoesNotRetainItsSource()
    {
        var alive = await OnOwner(static () =>
        {
            var listener = new Listener();
            var source = AddCollectibleSource(listener);
            Collect();
            GC.KeepAlive(listener);
            return source.IsAlive;
        });
        await Assert.That(alive).IsFalse();
    }

    /// <summary>Captures a synchronous operation's exact failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The failure or null.</returns>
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

    /// <summary>Runs each registry scenario on its own physical dispatcher owner.</summary>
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
        if (!owner.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The generic weak event test owner did not finish.");
        }

        return result;
    }

    /// <summary>Registers a target outside the collecting caller's stack.</summary>
    /// <param name="source">The live source.</param>
    /// <returns>The weak target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleTarget(Source source)
    {
        var listener = new Listener();
        WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Primary), listener.Receive);
        return new(listener);
    }

    /// <summary>Registers a source outside the collecting caller's stack.</summary>
    /// <param name="listener">The live target.</param>
    /// <returns>The weak source.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleSource(Listener listener)
    {
        var source = new Source();
        WeakEventManager<Source, PayloadArgs>.AddHandler(source, nameof(Source.Primary), listener.Receive);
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

    /// <summary>Supplies typed event arguments.</summary>
    private sealed class PayloadArgs : EventArgs;

    /// <summary>Records typed and broad handler delivery.</summary>
    /// <param name="callback">The optional delivery callback.</param>
    private sealed class Listener(Action? callback = null)
    {
        /// <summary>Gets the delivery count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the last sender.</summary>
        internal object? Sender { get; private set; }

        /// <summary>Gets the last event arguments.</summary>
        internal EventArgs? Args { get; private set; }

        /// <summary>Records a typed event.</summary>
        /// <param name="sender">The source.</param>
        /// <param name="args">The original arguments.</param>
        internal void Receive(object? sender, PayloadArgs args) => ReceiveBroad(sender, args);

        /// <summary>Records a broad event.</summary>
        /// <param name="sender">The source.</param>
        /// <param name="args">The original arguments.</param>
        internal void ReceiveBroad(object? sender, EventArgs args)
        {
            Calls++;
            Sender = sender;
            Args = args;
            callback?.Invoke();
        }
    }

    /// <summary>Publishes independent instance, static and custom-delegate events.</summary>
    private sealed class Source
    {
        /// <summary>The static event storage.</summary>
        private static EventHandler<PayloadArgs>? _staticRaised;

        /// <summary>The primary event storage.</summary>
        private EventHandler<PayloadArgs>? _primary;

        /// <summary>The secondary event storage.</summary>
        private EventHandler<PayloadArgs>? _secondary;

        /// <summary>The broad argument event storage.</summary>
        private EventHandler<EventArgs>? _broad;

        /// <summary>The compatible custom event storage.</summary>
        private CompatibleHandler? _compatible;

        /// <summary>The incompatible custom event storage.</summary>
        private IncompatibleHandler? _incompatible;

        /// <summary>Occurs with a null source.</summary>
        public static event EventHandler<PayloadArgs> StaticRaised
        {
            add => _staticRaised += value;
            remove => _staticRaised -= value;
        }

        /// <summary>Occurs for primary notifications.</summary>
        public event EventHandler<PayloadArgs> Primary
        {
            add => _primary += value;
            remove => _primary -= value;
        }

        /// <summary>Occurs independently for secondary notifications.</summary>
        public event EventHandler<PayloadArgs> Secondary
        {
            add => _secondary += value;
            remove => _secondary -= value;
        }

        /// <summary>Occurs with potentially incompatible runtime arguments.</summary>
        public event EventHandler<EventArgs> Broad
        {
            add => _broad += value;
            remove => _broad -= value;
        }

        /// <summary>Occurs through a compatible custom delegate.</summary>
        [SuppressMessage("Design", "RCS1159", Justification = "Canonical reflected event compatibility requires a custom delegate with a compatible signature.")]
        [SuppressMessage("Design", "SST2304", Justification = "Canonical reflected event compatibility requires a custom delegate with a compatible signature.")]
        public event CompatibleHandler Compatible
        {
            add => _compatible += value;
            remove => _compatible -= value;
        }

        /// <summary>Occurs through an incompatible custom delegate.</summary>
        [SuppressMessage("Design", "SST2304", Justification = "Canonical reflected event rejection requires a custom delegate with an incompatible signature.")]
        public event IncompatibleHandler Incompatible
        {
            add => _incompatible += value;
            remove => _incompatible -= value;
        }

        /// <summary>Gets the static source subscription count.</summary>
        internal static int StaticSubscribers => _staticRaised?.GetInvocationList().Length ?? 0;

        /// <summary>Gets the primary source subscription count.</summary>
        internal int PrimarySubscribers => _primary?.GetInvocationList().Length ?? 0;

        /// <summary>Gets the secondary source subscription count.</summary>
        internal int SecondarySubscribers => _secondary?.GetInvocationList().Length ?? 0;

        /// <summary>Gets the broad source subscription count.</summary>
        internal int BroadSubscribers => _broad?.GetInvocationList().Length ?? 0;

        /// <summary>Gets the compatible source subscription count.</summary>
        internal int CompatibleSubscribers => _compatible?.GetInvocationList().Length ?? 0;

        /// <summary>Publishes the static event.</summary>
        /// <param name="args">The original event arguments.</param>
        internal static void PublishStatic(PayloadArgs args) => _staticRaised?.Invoke(null, args);

        /// <summary>Publishes the primary event.</summary>
        /// <param name="args">The original event arguments.</param>
        internal void PublishPrimary(PayloadArgs args) => _primary?.Invoke(this, args);

        /// <summary>Publishes the secondary event.</summary>
        /// <param name="args">The original event arguments.</param>
        internal void PublishSecondary(PayloadArgs args) => _secondary?.Invoke(this, args);

        /// <summary>Publishes the broad event.</summary>
        /// <param name="args">The original event arguments.</param>
        internal void PublishBroad(EventArgs args) => _broad?.Invoke(this, args);

        /// <summary>Publishes the compatible custom event.</summary>
        /// <param name="args">The original event arguments.</param>
        internal void PublishCompatible(PayloadArgs args) => _compatible?.Invoke(this, args);
    }

    /// <summary>Declares the inherited public event.</summary>
    private class BaseSource
    {
        /// <summary>The inherited event storage.</summary>
        private EventHandler<PayloadArgs>? _inherited;

        /// <summary>Occurs on the base source.</summary>
        public event EventHandler<PayloadArgs> Inherited
        {
            add => _inherited += value;
            remove => _inherited -= value;
        }

        /// <summary>Gets the inherited subscription count.</summary>
        internal int Subscribers => _inherited?.GetInvocationList().Length ?? 0;

        /// <summary>Publishes an inherited notification.</summary>
        /// <param name="args">The original event arguments.</param>
        internal void Publish(PayloadArgs args) => _inherited?.Invoke(this, args);
    }

    /// <summary>Provides a derived generic source for inherited event discovery.</summary>
    private sealed class DerivedSource : BaseSource;
}
