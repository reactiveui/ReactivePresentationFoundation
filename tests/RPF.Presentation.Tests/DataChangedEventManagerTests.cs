// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks the provider-specific weak event manager against its canonical contract.</summary>
[NotInParallel]
public sealed class DataChangedEventManagerTests
{
    /// <summary>Bounds a physical dispatcher owner.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Checks the public manager shape and its private construction boundary.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SurfaceMatchesTheCanonicalManager()
    {
        var type = typeof(DataChangedEventManager);
        var constructors = type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance);
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(WeakEventManager));
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsPrivate).IsTrue();
        await Assert.That(constructors[0].GetParameters().Length).IsEqualTo(0);
        var handler = type.GetMethod(nameof(DataChangedEventManager.AddHandler))!;
        await Assert.That(handler.GetParameters()[1].ParameterType).IsEqualTo(typeof(EventHandler<EventArgs>));
    }

    /// <summary>Checks the asymmetric null validation and preserved argument names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullArgumentsFollowTheCanonicalValidationOrder()
    {
        var result = await OnOwner(static () =>
        {
            var provider = new Provider();
            var listener = new Listener();
            EventHandler<EventArgs> handler = listener.Receive;
            var addNullHandlerSource = Capture(() => DataChangedEventManager.AddHandler(null!, handler));
            _ = Capture(() => DataChangedEventManager.RemoveHandler(null!, handler));
            return (
                AddSource: Capture(static () => DataChangedEventManager.AddListener(null!, null!)),
                AddListener: Capture(() => DataChangedEventManager.AddListener(provider, null!)),
                RemoveListener: Capture(static () => DataChangedEventManager.RemoveListener(null!, null!)),
                AddHandler: Capture(static () => DataChangedEventManager.AddHandler(null!, null!)),
                RemoveHandler: Capture(static () => DataChangedEventManager.RemoveHandler(null!, null!)),
                RemoveNullListenerSource: Capture(() => DataChangedEventManager.RemoveListener(null!, listener)),
                RemoveNullHandlerSource: Capture(() => DataChangedEventManager.RemoveHandler(null!, handler)),
                AddNullHandlerSource: addNullHandlerSource);
        });
        await Assert.That((result.AddSource as ArgumentNullException)?.ParamName).IsEqualTo("source");
        await Assert.That((result.AddListener as ArgumentNullException)?.ParamName).IsEqualTo("listener");
        await Assert.That((result.RemoveListener as ArgumentNullException)?.ParamName).IsEqualTo("listener");
        await Assert.That((result.AddHandler as ArgumentNullException)?.ParamName).IsEqualTo("handler");
        await Assert.That((result.RemoveHandler as ArgumentNullException)?.ParamName).IsEqualTo("handler");
        await Assert.That(result.RemoveNullListenerSource).IsNull();
        await Assert.That(result.RemoveNullHandlerSource).IsNull();
        await Assert.That(result.AddNullHandlerSource).IsTypeOf<NullReferenceException>();
    }

    /// <summary>Checks duplicate registrations, shared subscription and final detachment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListenersAndHandlersShareOneSubscriptionAndRemoveOneOccurrence()
    {
        const int duplicateCalls = 2;
        const int finalCalls = 3;
        var result = await OnOwner(static () =>
        {
            var provider = new Provider();
            var listener = new Listener();
            var handlerTarget = new Listener();
            EventHandler<EventArgs> handler = handlerTarget.Receive;
            DataChangedEventManager.AddListener(provider, listener);
            DataChangedEventManager.AddListener(provider, listener);
            DataChangedEventManager.AddHandler(provider, handler);
            var subscribed = Subscribers(provider);
            provider.Publish();
            var firstCalls = listener.Calls;
            DataChangedEventManager.RemoveListener(provider, listener);
            provider.Publish();
            DataChangedEventManager.RemoveListener(provider, listener);
            var remaining = Subscribers(provider);
            provider.Publish();
            DataChangedEventManager.RemoveHandler(provider, handler);
            DataChangedEventManager.RemoveHandler(provider, handler);
            provider.Publish();
            return (subscribed, remaining, Detached: Subscribers(provider), firstCalls, listener.Calls,
                HandlerCalls: handlerTarget.Calls, listener.ManagerType,
                Sender: ReferenceEquals(listener.Sender, provider), Args: ReferenceEquals(listener.Args, EventArgs.Empty));
        });
        await Assert.That(result.subscribed).IsEqualTo(1);
        await Assert.That(result.remaining).IsEqualTo(1);
        await Assert.That(result.Detached).IsEqualTo(0);
        await Assert.That(result.firstCalls).IsEqualTo(duplicateCalls);
        await Assert.That(result.Calls).IsEqualTo(finalCalls);
        await Assert.That(result.HandlerCalls).IsEqualTo(finalCalls);
        await Assert.That(result.ManagerType).IsEqualTo(typeof(DataChangedEventManager));
        await Assert.That(result.Sender).IsTrue();
        await Assert.That(result.Args).IsTrue();
    }

    /// <summary>Checks duplicate typed delegates independently detach their final subscription.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateHandlersDeliverUntilTheirLastRemoval()
    {
        const int expectedCalls = 3;
        var result = await OnOwner(static () =>
        {
            var provider = new Provider();
            var listener = new Listener();
            EventHandler<EventArgs> handler = listener.Receive;
            DataChangedEventManager.AddHandler(provider, handler);
            DataChangedEventManager.AddHandler(provider, handler);
            provider.Publish();
            DataChangedEventManager.RemoveHandler(provider, handler);
            provider.Publish();
            DataChangedEventManager.RemoveHandler(provider, handler);
            provider.Publish();
            return (listener.Calls, Subscribers: Subscribers(provider));
        });
        await Assert.That(result.Calls).IsEqualTo(expectedCalls);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks neither legacy listeners nor typed handler targets are retained by a live provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveProviderDoesNotRetainWeakTargets()
    {
        var result = await OnOwner(static () =>
        {
            var provider = new Provider();
            var listener = AddCollectibleTarget(provider, false);
            var handler = AddCollectibleTarget(provider, true);
            Collect();
            provider.Publish();
            GC.KeepAlive(provider);
            return (ListenerAlive: listener.IsAlive, HandlerAlive: handler.IsAlive);
        });
        await Assert.That(result.ListenerAlive).IsFalse();
        await Assert.That(result.HandlerAlive).IsFalse();
    }

    /// <summary>Checks the manager's table does not root a provider for a live listener.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveListenerDoesNotRetainItsProvider()
    {
        var alive = await OnOwner(static () =>
        {
            var listener = new Listener();
            var provider = AddCollectibleProvider(listener);
            Collect();
            GC.KeepAlive(listener);
            return provider.IsAlive;
        });
        await Assert.That(alive).IsFalse();
    }

    /// <summary>Counts actual provider subscriptions at the event storage boundary.</summary>
    /// <param name="provider">The live provider.</param>
    /// <returns>The invocation count.</returns>
    private static int Subscribers(Provider provider) =>
        (typeof(DataSourceProvider).GetField("_dataChanged", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(provider) as Delegate)?.GetInvocationList().Length ?? 0;

    /// <summary>Captures an exact synchronous exception.</summary>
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

    /// <summary>Runs a real dispatcher owner and shuts it down before returning.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="action">The owner scenario.</param>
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
            throw new TimeoutException("The provider event test owner did not finish.");
        }

        return result;
    }

    /// <summary>Registers a target without retaining it on the caller stack.</summary>
    /// <param name="provider">The live provider.</param>
    /// <param name="handler">Whether to use the delegate API.</param>
    /// <returns>The weak target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleTarget(Provider provider, bool handler)
    {
        var listener = new Listener();
        if (handler)
        {
            DataChangedEventManager.AddHandler(provider, new(listener.Receive));
        }
        else
        {
            DataChangedEventManager.AddListener(provider, listener);
        }

        return new(listener);
    }

    /// <summary>Registers a provider without retaining it on the caller stack.</summary>
    /// <param name="listener">The live listener.</param>
    /// <returns>The weak provider.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleProvider(Listener listener)
    {
        var provider = new Provider();
        DataChangedEventManager.AddListener(provider, listener);
        return new(provider);
    }

    /// <summary>Completes collection of weak targets and finalizable intermediates.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Weak-registration lifetime regressions require explicit collection while the real manager or source remains alive.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Publishes genuine provider notifications.</summary>
    private sealed class Provider : DataSourceProvider
    {
        /// <summary>Publishes a synchronous result.</summary>
        internal void Publish() => OnQueryFinished(new());
    }

    /// <summary>Records both listener and typed delegate delivery.</summary>
    private sealed class Listener : IWeakEventListener
    {
        /// <summary>Gets the delivery count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the manager type.</summary>
        internal Type? ManagerType { get; private set; }

        /// <summary>Gets the last sender.</summary>
        internal object? Sender { get; private set; }

        /// <summary>Gets the last arguments.</summary>
        internal EventArgs? Args { get; private set; }

        /// <inheritdoc/>
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            ManagerType = managerType;
            Receive(sender, e);
            return true;
        }

        /// <summary>Records a real event notification.</summary>
        /// <param name="sender">The provider.</param>
        /// <param name="args">The published arguments.</param>
        internal void Receive(object? sender, EventArgs args)
        {
            Calls++;
            Sender = sender;
            Args = args;
        }
    }
}
