// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical handler-only data error weak event manager.</summary>
[NotInParallel]
public sealed class ErrorsChangedEventManagerTests
{
    /// <summary>Bounds a physical dispatcher owner.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Names the source argument checked by both public methods.</summary>
    private const string SourceParameterName = "source";

    /// <summary>Names the handler argument checked after the source.</summary>
    private const string HandlerParameterName = "handler";

    /// <summary>Checks exact registration signatures and protected extension points.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SurfaceMatchesTheCanonicalHandlerOnlyManager()
    {
        var type = typeof(ErrorsChangedEventManager);
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic);
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(WeakEventManager));
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsPrivate).IsTrue();
        await Assert.That(constructors[0].GetParameters().Length).IsEqualTo(0);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        const int methodCount = 2;
        const int parameterCount = 2;
        await Assert.That(methods.Length).IsEqualTo(methodCount);
        foreach (var method in methods)
        {
            var parameters = method.GetParameters();
            await Assert.That(method.Name is "AddHandler" or "RemoveHandler").IsTrue();
            await Assert.That(method.IsStatic).IsTrue();
            await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
            await Assert.That(parameters.Length).IsEqualTo(parameterCount);
            await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(INotifyDataErrorInfo));
            await Assert.That(parameters[0].Name).IsEqualTo(SourceParameterName);
            await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(EventHandler<DataErrorsChangedEventArgs>));
            await Assert.That(parameters[1].Name).IsEqualTo(HandlerParameterName);
        }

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

        const int overrideCount = 3;
        await Assert.That(count).IsEqualTo(overrideCount);
    }

    /// <summary>Checks both entry points validate source before handler.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullGuardsValidateSourceBeforeHandler()
    {
        var result = await OnOwner(static () =>
        {
            var source = new ErrorSource();
            var listener = new Listener();
            EventHandler<DataErrorsChangedEventArgs> handler = listener.Receive;
            return (
                AddBoth: Capture(static () => ErrorsChangedEventManager.AddHandler(null!, null!)),
                RemoveBoth: Capture(static () => ErrorsChangedEventManager.RemoveHandler(null!, null!)),
                AddSource: Capture(() => ErrorsChangedEventManager.AddHandler(null!, handler)),
                RemoveSource: Capture(() => ErrorsChangedEventManager.RemoveHandler(null!, handler)),
                AddHandler: Capture(() => ErrorsChangedEventManager.AddHandler(source, null!)),
                RemoveHandler: Capture(() => ErrorsChangedEventManager.RemoveHandler(source, null!)), source.Adds, source.Removes);
        });
        await Assert.That((result.AddBoth as ArgumentNullException)?.ParamName).IsEqualTo(SourceParameterName);
        await Assert.That((result.RemoveBoth as ArgumentNullException)?.ParamName).IsEqualTo(SourceParameterName);
        await Assert.That((result.AddSource as ArgumentNullException)?.ParamName).IsEqualTo(SourceParameterName);
        await Assert.That((result.RemoveSource as ArgumentNullException)?.ParamName).IsEqualTo(SourceParameterName);
        await Assert.That((result.AddHandler as ArgumentNullException)?.ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That((result.RemoveHandler as ArgumentNullException)?.ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(result.Adds).IsEqualTo(0);
        await Assert.That(result.Removes).IsEqualTo(0);
    }

    /// <summary>Checks duplicate handlers share one subscription and remove one occurrence at a time.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateHandlersDetachOnlyAfterTheirLastRemoval()
    {
        var result = await OnOwner(static () =>
        {
            var source = new ErrorSource();
            var listener = new Listener();
            EventHandler<DataErrorsChangedEventArgs> handler = listener.Receive;
            ErrorsChangedEventManager.RemoveHandler(source, handler);
            ErrorsChangedEventManager.AddHandler(source, handler);
            ErrorsChangedEventManager.AddHandler(source, handler);
            source.Publish(new("Name"));
            var firstCalls = listener.Calls;
            ErrorsChangedEventManager.RemoveHandler(source, handler);
            var remaining = source.Subscribers;
            source.Publish(new("Name"));
            ErrorsChangedEventManager.RemoveHandler(source, handler);
            ErrorsChangedEventManager.RemoveHandler(source, handler);
            source.Publish(new("Name"));
            return (firstCalls, remaining, listener.Calls, source.Adds, source.Removes, source.Subscribers);
        });
        const int duplicateCalls = 2;
        const int totalCalls = 3;
        await Assert.That(result.firstCalls).IsEqualTo(duplicateCalls);
        await Assert.That(result.remaining).IsEqualTo(1);
        await Assert.That(result.Calls).IsEqualTo(totalCalls);
        await Assert.That(result.Adds).IsEqualTo(1);
        await Assert.That(result.Removes).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks property names are unfiltered and every original argument is delivered unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AllPropertyNameVariantsPreserveSenderAndArguments()
    {
        var result = await OnOwner(static () =>
        {
            var source = new ErrorSource();
            var listener = new Listener();
            ErrorsChangedEventManager.AddHandler(source, listener.Receive);
            string?[] names = [null, string.Empty, "Name", "name", "Other"];
            var identities = true;
            foreach (var name in names)
            {
                var args = new DataErrorsChangedEventArgs(name);
                source.Publish(args);
                identities &= ReferenceEquals(listener.Args, args) && ReferenceEquals(listener.Sender, source);
            }

            return (identities, listener.Calls);
        });
        const int expectedCalls = 5;
        await Assert.That(result.identities).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(expectedCalls);
    }

    /// <summary>Checks mutations during delivery apply to the next notification's listener snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantRegistrationUsesTheCurrentDeliverySnapshot()
    {
        var result = await OnOwner(static () =>
        {
            var source = new ErrorSource();
            var second = new Listener();
            var third = new Listener();
            var changed = false;
            EventHandler<DataErrorsChangedEventArgs> first = (_, _) =>
            {
                if (changed)
                {
                    return;
                }

                changed = true;
                ErrorsChangedEventManager.RemoveHandler(source, second.Receive);
                ErrorsChangedEventManager.AddHandler(source, third.Receive);
            };
            ErrorsChangedEventManager.AddHandler(source, first);
            ErrorsChangedEventManager.AddHandler(source, second.Receive);
            source.Publish(new("Name"));
            var firstSecond = second.Calls;
            var firstThird = third.Calls;
            source.Publish(new("Name"));
            GC.KeepAlive(first);
            return (firstSecond, firstThird, Second: second.Calls, Third: third.Calls, source.Adds);
        });
        await Assert.That(result.firstSecond).IsEqualTo(1);
        await Assert.That(result.firstThird).IsEqualTo(0);
        await Assert.That(result.Second).IsEqualTo(1);
        await Assert.That(result.Third).IsEqualTo(1);
        await Assert.That(result.Adds).IsEqualTo(1);
    }

    /// <summary>Checks a callback failure propagates unchanged and removal restores subsequent delivery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallbackExceptionsPropagateAndDoNotPreventRemoval()
    {
        var result = await OnOwner(static () =>
        {
            var source = new ErrorSource();
            var expected = new InvalidOperationException("Expected callback failure.");
            EventHandler<DataErrorsChangedEventArgs> throwing = (_, _) => throw expected;
            var listener = new Listener();
            ErrorsChangedEventManager.AddHandler(source, throwing);
            ErrorsChangedEventManager.AddHandler(source, listener.Receive);
            var observed = Capture(() => source.Publish(new("Name")));
            var interruptedCalls = listener.Calls;
            ErrorsChangedEventManager.RemoveHandler(source, throwing);
            source.Publish(new("Name"));
            return (SameError: ReferenceEquals(expected, observed), interruptedCalls, listener.Calls);
        });
        await Assert.That(result.SameError).IsTrue();
        await Assert.That(result.interruptedCalls).IsEqualTo(0);
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks a live source retains no handler target while a held target still receives events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSourceDoesNotRetainHandlerTarget()
    {
        var result = await OnOwner(static () =>
        {
            var source = new ErrorSource();
            var collectible = AddCollectibleTarget(source);
            var retained = new Listener();
            ErrorsChangedEventManager.AddHandler(source, retained.Receive);
            Collect();
            source.Publish(new("Name"));
            GC.KeepAlive(source);
            return (collectible.IsAlive, retained.Calls);
        });
        await Assert.That(result.IsAlive).IsFalse();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks a retained handler target does not root the source through the manager table.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveHandlerTargetDoesNotRetainSource()
    {
        var result = await OnOwner(static () =>
        {
            var retained = new Listener();
            var collectible = AddCollectibleSource(retained);
            var held = new ErrorSource();
            ErrorsChangedEventManager.AddHandler(held, retained.Receive);
            Collect();
            var alive = collectible.IsAlive;
            held.Publish(new("Name"));
            GC.KeepAlive(retained);
            return (alive, retained.Calls);
        });
        await Assert.That(result.alive).IsFalse();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks dispatcher shutdown detaches a retained source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DispatcherShutdownDetachesTheSource()
    {
        var result = await OnOwner(static () =>
        {
            var source = new ErrorSource();
            var listener = new Listener();
            ErrorsChangedEventManager.AddHandler(source, listener.Receive);
            source.Publish(new("Name"));
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            source.Publish(new("Name"));
            return (listener.Calls, source.Subscribers, source.Removes);
        });
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
        await Assert.That(result.Removes).IsEqualTo(1);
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

    /// <summary>Runs a scenario on a physical dispatcher owner with shutdown even after failure.</summary>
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
            throw new TimeoutException("The error event test owner did not finish.");
        }

        return result;
    }

    /// <summary>Registers a handler target outside the collecting stack frame.</summary>
    /// <param name="source">The held source.</param>
    /// <returns>The weak target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleTarget(ErrorSource source)
    {
        var listener = new Listener();
        ErrorsChangedEventManager.AddHandler(source, listener.Receive);
        return new(listener);
    }

    /// <summary>Registers a source outside the collecting stack frame.</summary>
    /// <param name="listener">The held handler target.</param>
    /// <returns>The weak source.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleSource(Listener listener)
    {
        var source = new ErrorSource();
        ErrorsChangedEventManager.AddHandler(source, listener.Receive);
        return new(source);
    }

    /// <summary>Completes collection of weak targets and finalizable intermediates.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Weak event lifetime regressions require collection while a real source or handler target remains alive.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Publishes genuine data error notifications with observable subscription boundaries.</summary>
    private sealed class ErrorSource : INotifyDataErrorInfo
    {
        /// <summary>Stores the actual event registrations.</summary>
        private EventHandler<DataErrorsChangedEventArgs>? _errorsChanged;

        /// <inheritdoc/>
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged
        {
            add
            {
                Adds++;
                _errorsChanged += value;
            }

            remove
            {
                Removes++;
                _errorsChanged -= value;
            }
        }

        /// <inheritdoc/>
        public bool HasErrors => false;

        /// <summary>Gets the subscription count.</summary>
        internal int Subscribers => _errorsChanged?.GetInvocationList().Length ?? 0;

        /// <summary>Gets the number of event additions.</summary>
        internal int Adds { get; private set; }

        /// <summary>Gets the number of event removals.</summary>
        internal int Removes { get; private set; }

        /// <inheritdoc/>
        public IEnumerable GetErrors(string? propertyName) => Array.Empty<object>();

        /// <summary>Publishes the original argument instance.</summary>
        /// <param name="args">The notification arguments.</param>
        internal void Publish(DataErrorsChangedEventArgs args) => _errorsChanged?.Invoke(this, args);
    }

    /// <summary>Records typed data error notification delivery.</summary>
    private sealed class Listener
    {
        /// <summary>Gets the delivery count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the last sender.</summary>
        internal object? Sender { get; private set; }

        /// <summary>Gets the last original arguments.</summary>
        internal DataErrorsChangedEventArgs? Args { get; private set; }

        /// <summary>Records the original notification.</summary>
        /// <param name="sender">The original source.</param>
        /// <param name="args">The original arguments.</param>
        internal void Receive(object? sender, DataErrorsChangedEventArgs args)
        {
            Calls++;
            Sender = sender;
            Args = args;
        }
    }
}
