// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks property listener snapshots and aggregate publication during reentrant notifications.</summary>
[NotInParallel]
public sealed class PropertyChangedEventManagerReentryTests
{
    /// <summary>Bounds completion of a physical dispatcher owner.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Names an ordinary property bucket.</summary>
    private const string PropertyName = "Name";

    /// <summary>Names a second ordinary property bucket.</summary>
    private const string OtherPropertyName = "Other";

    /// <summary>Labels a handler removed during delivery.</summary>
    private const string RemovedHandlerLabel = "removed";

    /// <summary>Names the canonical aggregate cache entry.</summary>
    private const string AllListenersKey = "<All Listeners>";

    /// <summary>Checks a specific bucket remains unchanged until its active delivery finishes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SpecificBucketMutationPreservesTheCurrentSnapshot()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var calls = new List<string>();
            var changed = false;
            EventHandler<PropertyChangedEventArgs> removed = (_, _) => calls.Add(RemovedHandlerLabel);
            EventHandler<PropertyChangedEventArgs> added = (_, _) => calls.Add("added");
            EventHandler<PropertyChangedEventArgs> first = (_, _) =>
            {
                calls.Add("first");
                if (changed)
                {
                    return;
                }

                changed = true;
                PropertyChangedEventManager.RemoveHandler(source, removed, PropertyName);
                PropertyChangedEventManager.AddHandler(source, added, PropertyName);
            };
            PropertyChangedEventManager.AddHandler(source, first, PropertyName);
            PropertyChangedEventManager.AddHandler(source, removed, PropertyName);
            var original = GetDictionary(source)[PropertyName];
            source.Publish(new(PropertyName));
            var replaced = !ReferenceEquals(original, GetDictionary(source)[PropertyName]);
            source.Publish(new(PropertyName));
            GC.KeepAlive(first);
            GC.KeepAlive(removed);
            GC.KeepAlive(added);
            return (Calls: string.Join(",", calls), replaced);
        });
        await Assert.That(result.Calls).IsEqualTo("first,removed,first,added");
        await Assert.That(result.replaced).IsTrue();
    }

    /// <summary>Checks a wildcard-only bucket uses copy-on-write and newly added specific handlers run first next time.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WildcardBucketMutationPreservesTheCurrentSnapshot()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var calls = new List<string>();
            var changed = false;
            EventHandler<PropertyChangedEventArgs> removed = (_, _) => calls.Add(RemovedHandlerLabel);
            EventHandler<PropertyChangedEventArgs> added = (_, _) => calls.Add("specific");
            EventHandler<PropertyChangedEventArgs> first = (_, _) =>
            {
                calls.Add("wildcard");
                if (changed)
                {
                    return;
                }

                changed = true;
                PropertyChangedEventManager.RemoveHandler(source, removed, string.Empty);
                PropertyChangedEventManager.AddHandler(source, added, PropertyName);
            };
            PropertyChangedEventManager.AddHandler(source, first, string.Empty);
            PropertyChangedEventManager.AddHandler(source, removed, string.Empty);
            var original = GetDictionary(source)[string.Empty];
            source.Publish(new(PropertyName));
            var replaced = !ReferenceEquals(original, GetDictionary(source)[string.Empty]);
            source.Publish(new(PropertyName));
            GC.KeepAlive(first);
            GC.KeepAlive(removed);
            GC.KeepAlive(added);
            return (Calls: string.Join(",", calls), replaced);
        });
        await Assert.That(result.Calls).IsEqualTo("wildcard,removed,specific,wildcard");
        await Assert.That(result.replaced).IsTrue();
    }

    /// <summary>Checks the temporary specific-plus-wildcard merge retains removed wildcard entries for its current delivery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CombinedDeliveryKeepsSpecificThenWildcardOrderAcrossMutation()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var calls = new List<string>();
            var changed = false;
            EventHandler<PropertyChangedEventArgs> removed = (_, _) => calls.Add("old-wildcard");
            EventHandler<PropertyChangedEventArgs> added = (_, _) => calls.Add("new-wildcard");
            EventHandler<PropertyChangedEventArgs> first = (_, _) =>
            {
                calls.Add("specific");
                if (changed)
                {
                    return;
                }

                changed = true;
                PropertyChangedEventManager.RemoveHandler(source, removed, string.Empty);
                PropertyChangedEventManager.AddHandler(source, added, string.Empty);
            };
            PropertyChangedEventManager.AddHandler(source, removed, string.Empty);
            PropertyChangedEventManager.AddHandler(source, first, PropertyName);
            source.Publish(new(PropertyName));
            source.Publish(new(PropertyName));
            GC.KeepAlive(first);
            GC.KeepAlive(removed);
            GC.KeepAlive(added);
            return string.Join(",", calls);
        });
        await Assert.That(result).IsEqualTo("specific,old-wildcard,specific,new-wildcard");
    }

    /// <summary>Checks a mutation invalidates an already published aggregate without changing the active cached snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CachedAllPropertyDeliveryInvalidatesAfterReentrantMutation()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var calls = new List<string>();
            var mutate = false;
            EventHandler<PropertyChangedEventArgs> removed = (_, _) => calls.Add(RemovedHandlerLabel);
            EventHandler<PropertyChangedEventArgs> added = (_, _) => calls.Add("added");
            EventHandler<PropertyChangedEventArgs> first = (_, _) =>
            {
                calls.Add("first");
                if (!mutate)
                {
                    return;
                }

                mutate = false;
                PropertyChangedEventManager.RemoveHandler(source, removed, PropertyName);
                PropertyChangedEventManager.AddHandler(source, added, PropertyName);
            };
            PropertyChangedEventManager.AddHandler(source, first, PropertyName);
            PropertyChangedEventManager.AddHandler(source, removed, PropertyName);
            source.Publish(new(string.Empty));
            var original = GetDictionary(source)[AllListenersKey];
            mutate = true;
            source.Publish(new(null));
            var invalidated = !GetDictionary(source).Contains(AllListenersKey);
            source.Publish(new(string.Empty));
            var rebuilt = GetDictionary(source)[AllListenersKey];
            GC.KeepAlive(first);
            GC.KeepAlive(removed);
            GC.KeepAlive(added);
            return (Calls: string.Join(",", calls), invalidated, Rebuilt: rebuilt is not null && !ReferenceEquals(original, rebuilt));
        });
        await Assert.That(result.Calls).IsEqualTo("first,removed,first,removed,first,added");
        await Assert.That(result.invalidated).IsTrue();
        await Assert.That(result.Rebuilt).IsTrue();
    }

    /// <summary>Checks a nested all-property notification publishes its newer proposal and the outer notification leaves it intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedAllPropertyDeliveryPublishesOnlyTheCurrentProposal()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var calls = new List<string>();
            var nested = false;
            object? nestedCache = null;
            object? outerProposal = null;
            EventHandler<PropertyChangedEventArgs> first = (_, _) =>
            {
                calls.Add(nested ? "nested-first" : "outer-first");
                if (nested)
                {
                    return;
                }

                outerProposal = GetProposal(source);
                nested = true;
                source.Publish(new(null));
                nestedCache = GetDictionary(source)[AllListenersKey];
                nested = false;
            };
            EventHandler<PropertyChangedEventArgs> second = (_, _) => calls.Add(nested ? "nested-second" : "outer-second");
            PropertyChangedEventManager.AddHandler(source, first, PropertyName);
            PropertyChangedEventManager.AddHandler(source, second, PropertyName);
            source.Publish(new(string.Empty));
            var cache = GetDictionary(source)[AllListenersKey];
            var proposalCleared = GetProposal(source) is null;
            GC.KeepAlive(first);
            GC.KeepAlive(second);
            return (Calls: string.Join(",", calls), Current: cache is not null && ReferenceEquals(cache, nestedCache),
                Replaced: outerProposal is not null && !ReferenceEquals(cache, outerProposal), proposalCleared);
        });
        await Assert.That(result.Calls).IsEqualTo("outer-first,nested-first,nested-second,outer-second");
        await Assert.That(result.Current).IsTrue();
        await Assert.That(result.Replaced).IsTrue();
        await Assert.That(result.proposalCleared).IsTrue();
    }

    /// <summary>Checks callback failures preserve exception identity, release active aggregate use and prevent publication.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AggregateCallbackFailureReleasesUseAndDoesNotPublishTheCache()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var expected = new InvalidOperationException("Expected property callback failure.");
            EventHandler<PropertyChangedEventArgs> throwing = (_, _) => throw expected;
            var retained = new Listener();
            PropertyChangedEventManager.AddHandler(source, throwing, PropertyName);
            PropertyChangedEventManager.AddHandler(source, retained.Receive, PropertyName);
            var observed = Capture(() => source.Publish(new(null)));
            var interrupted = retained.Calls;
            var unpublished = !GetDictionary(source).Contains(AllListenersKey);
            var proposal = GetProposal(source)!;
            var released = (int)proposal.GetType().BaseType!.GetField("_users", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(proposal)! == 0;
            PropertyChangedEventManager.RemoveHandler(source, throwing, PropertyName);
            source.Publish(new(string.Empty));
            GC.KeepAlive(throwing);
            return (SameError: ReferenceEquals(expected, observed), interrupted, unpublished, released, retained.Calls);
        });
        await Assert.That(result.SameError).IsTrue();
        await Assert.That(result.interrupted).IsEqualTo(0);
        await Assert.That(result.unpublished).IsTrue();
        await Assert.That(result.released).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks the source dictionary exists before its event add accessor can synchronously publish.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EventAddAccessorObservesAnInstalledEmptyDictionary()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var retained = new Listener();
            var emptyInstalled = false;
            source.OnAdd = () =>
            {
                emptyInstalled = GetDictionary(source).Count == 0;
                source.Publish(new(null));
            };
            PropertyChangedEventManager.AddHandler(source, retained.Receive, PropertyName);
            var earlyCalls = retained.Calls;
            var invalidated = !GetDictionary(source).Contains(AllListenersKey);
            source.Publish(new(PropertyName));
            return (emptyInstalled, earlyCalls, invalidated, retained.Calls);
        });
        await Assert.That(result.emptyInstalled).IsTrue();
        await Assert.That(result.earlyCalls).IsEqualTo(0);
        await Assert.That(result.invalidated).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks the source's final remove accessor runs after its bucket is removed and before its dictionary is detached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EventRemoveAccessorCanRaiseAgainstTheStillInstalledEmptyDictionary()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var retained = new Listener();
            var emptyInstalled = false;
            PropertyChangedEventManager.AddHandler(source, retained.Receive, PropertyName);
            source.OnRemove = () =>
            {
                emptyInstalled = GetDictionary(source).Count == 0;
                source.Publish(new(null));
            };
            PropertyChangedEventManager.RemoveHandler(source, retained.Receive, PropertyName);
            return (emptyInstalled, retained.Calls, source.Removes, source.Subscribers);
        });
        await Assert.That(result.emptyInstalled).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(0);
        await Assert.That(result.Removes).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks an aggregate's dependent delegate lifetime survives removal of the delegate's original property bucket.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AggregateRetainsADelegateAfterItsOriginalBucketIsRemoved()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var retained = new Listener();
            var changed = false;
            WeakReference? handler = null;
            var delegateSurvived = false;
            EventHandler<PropertyChangedEventArgs> first = (_, _) =>
            {
                if (changed)
                {
                    return;
                }

                changed = true;
                RemoveRetainedHandler(source, retained);
                Collect();
                delegateSurvived = handler!.IsAlive;
            };
            PropertyChangedEventManager.AddHandler(source, first, PropertyName);
            handler = AddRetainedHandler(source, retained);
            source.Publish(new(null));
            var firstCalls = retained.Calls;
            var abandoned = !GetDictionary(source).Contains(AllListenersKey);
            source.Publish(new(null));
            GC.KeepAlive(first);
            GC.KeepAlive(retained);
            return (delegateSurvived, firstCalls, abandoned, retained.Calls);
        });
        await Assert.That(result.delegateSurvived).IsTrue();
        await Assert.That(result.firstCalls).IsEqualTo(1);
        await Assert.That(result.abandoned).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>Checks cleanup clones an active property bucket before purging a dead target from it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PurgeDuringSpecificDeliveryReplacesOnlyTheStoredBucket()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var calls = 0;
            var attempted = false;
            var reportedDirt = false;
            EventHandler<PropertyChangedEventArgs> first = (_, _) =>
            {
                calls++;
                if (attempted)
                {
                    return;
                }

                attempted = true;
                reportedDirt = Purge(source);
            };
            PropertyChangedEventManager.AddHandler(source, first, PropertyName);
            var collectible = AddCollectibleHandler(source);
            Collect();
            var original = GetDictionary(source)[PropertyName];
            source.Publish(new(PropertyName));
            var current = GetDictionary(source)[PropertyName]!;
            var count = (int)current.GetType().GetProperty("Count")!.GetValue(current)!;
            source.Publish(new(PropertyName));
            GC.KeepAlive(first);
            var originalCount = (int)original!.GetType().GetProperty("Count")!.GetValue(original)!;
            return (collectible.IsAlive, reportedDirt, Replaced: !ReferenceEquals(original, current), originalCount, count, calls);
        });
        const int expectedCalls = 2;
        const int originalEntries = 2;
        await Assert.That(result.IsAlive).IsFalse();
        await Assert.That(result.reportedDirt).IsFalse();
        await Assert.That(result.Replaced).IsTrue();
        await Assert.That(result.originalCount).IsEqualTo(originalEntries);
        await Assert.That(result.count).IsEqualTo(1);
        await Assert.That(result.calls).IsEqualTo(expectedCalls);
    }

    /// <summary>Checks shutdown detaches a source whose aggregate has already been cached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownDetachesASourceWithAPublishedAggregate()
    {
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var retained = new Listener();
            PropertyChangedEventManager.AddHandler(source, retained.Receive, PropertyName);
            PropertyChangedEventManager.AddHandler(source, retained.Receive, OtherPropertyName);
            source.Publish(new(null));
            var cached = GetDictionary(source).Contains(AllListenersKey);
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            source.Publish(new(null));
            return (cached, retained.Calls, source.Removes, source.Subscribers);
        });
        const int expectedCalls = 2;
        await Assert.That(result.cached).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(expectedCalls);
        await Assert.That(result.Removes).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Reads the source's protected manager data without changing the registration state.</summary>
    /// <param name="source">The subscribed source.</param>
    /// <returns>The installed property dictionary.</returns>
    private static IDictionary GetDictionary(PropertySource source) =>
        (IDictionary)typeof(WeakEventManager).GetProperty("Item", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source.Manager, [source])!;

    /// <summary>Reads the pending aggregate identity used by the pinned manager's publication protocol.</summary>
    /// <param name="source">The subscribed source.</param>
    /// <returns>The pending aggregate, if any.</returns>
    private static object? GetProposal(PropertySource source) =>
        typeof(PropertyChangedEventManager).GetField("_proposedAllListenersList", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source.Manager);

    /// <summary>Invokes protected cleanup under the same write lock used by table cleanup.</summary>
    /// <param name="source">The subscribed source.</param>
    /// <returns>Whether dead registrations were removed.</returns>
    private static bool Purge(PropertySource source)
    {
        var manager = source.Manager;
        using var writeLock = (IDisposable)typeof(WeakEventManager).GetProperty("WriteLock", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(manager)!;
        return (bool)typeof(PropertyChangedEventManager).GetMethod(nameof(Purge), BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(manager, [source, GetDictionary(source), false])!;
    }

    /// <summary>Captures a synchronous callback failure without wrapping its identity.</summary>
    /// <param name="action">The operation to observe.</param>
    /// <returns>The observed failure, or null.</returns>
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

    /// <summary>Runs each scenario on a physical dispatcher owner and always shuts its table down.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="action">The synchronous scenario.</param>
    /// <returns>The completed observations.</returns>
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

    /// <summary>Registers a target while keeping its ephemeral delegate outside the collecting frame.</summary>
    /// <param name="source">The subscribed source.</param>
    /// <param name="retained">The externally retained target.</param>
    /// <returns>The weak delegate identity.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddRetainedHandler(PropertySource source, Listener retained)
    {
        EventHandler<PropertyChangedEventArgs> handler = retained.Receive;
        PropertyChangedEventManager.AddHandler(source, handler, OtherPropertyName);
        return new(handler);
    }

    /// <summary>Removes a registration without leaving its temporary comparison delegate in the collecting frame.</summary>
    /// <param name="source">The subscribed source.</param>
    /// <param name="retained">The externally retained target.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RemoveRetainedHandler(PropertySource source, Listener retained) =>
        PropertyChangedEventManager.RemoveHandler(source, retained.Receive, OtherPropertyName);

    /// <summary>Registers a disposable target outside the collecting stack frame.</summary>
    /// <param name="source">The subscribed source.</param>
    /// <returns>The weak target identity.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleHandler(PropertySource source)
    {
        var listener = new Listener();
        PropertyChangedEventManager.AddHandler(source, listener.Receive, PropertyName);
        return new(listener);
    }

    /// <summary>Collects weak registrations while their real source and retained targets remain live.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Weak event aggregate and purge regressions require collection while real sources and selected handler targets stay alive.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Publishes property notifications with reentrant accessors and observable subscription boundaries.</summary>
    private sealed class PropertySource : INotifyPropertyChanged
    {
        /// <summary>Stores the physical event registrations.</summary>
        private PropertyChangedEventHandler? _propertyChanged;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _propertyChanged += value;
                OnAdd?.Invoke();
            }

            remove
            {
                Removes++;
                OnRemove?.Invoke();
                _propertyChanged -= value;
            }
        }

        /// <summary>Gets the manager currently subscribed to the source.</summary>
        internal object Manager => _propertyChanged!.Target!;

        /// <summary>Gets or sets the callback run after event subscription.</summary>
        internal Action? OnAdd { get; set; }

        /// <summary>Gets or sets the callback run before event unsubscription.</summary>
        internal Action? OnRemove { get; set; }

        /// <summary>Gets the number of event removals.</summary>
        internal int Removes { get; private set; }

        /// <summary>Gets the number of physical subscriptions.</summary>
        internal int Subscribers => _propertyChanged?.GetInvocationList().Length ?? 0;

        /// <summary>Publishes an original property notification.</summary>
        /// <param name="args">The event arguments.</param>
        internal void Publish(PropertyChangedEventArgs args) => _propertyChanged?.Invoke(this, args);
    }

    /// <summary>Provides an independently retained instance-method target.</summary>
    private sealed class Listener
    {
        /// <summary>Gets the received notification count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Records one typed notification.</summary>
        /// <param name="sender">The original source.</param>
        /// <param name="args">The original arguments.</param>
        internal void Receive(object? sender, PropertyChangedEventArgs args) => Calls++;
    }
}
