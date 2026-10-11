// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises property cleanup and table removal through both memory compatibility paths.</summary>
[NotInParallel]
public sealed class PropertyChangedEventManagerSwitchTests
{
    /// <summary>The deadline for each physical owner.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The ordinary property used by active deliveries.</summary>
    private const string PropertyName = "Name";

    /// <summary>The canonical aggregate cache key.</summary>
    private const string AllListenersKey = "<All Listeners>";

    /// <summary>Checks a clone that only omits previously dead entries is discarded by improved cleanup.</summary>
    /// <param name="enabled">Whether memory improvements are enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnchangedActiveCloneKeepsTheSelectedStoredSnapshot(bool enabled)
    {
        const int initialListenerCount = 2;
        const int publishedNotificationCount = 2;
        using var state = new SwitchState(enabled);
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var calls = 0;
            var attempted = false;
            var dirt = false;
            EventHandler<PropertyChangedEventArgs> first = (_, _) =>
            {
                calls++;
                if (attempted)
                {
                    return;
                }

                attempted = true;
                dirt = PurgeProperty(source);
            };
            PropertyChangedEventManager.AddHandler(source, first, PropertyName);
            var dead = AddCollectibleProperty(source, PropertyName);
            Collect();
            var original = GetDictionary(source)[PropertyName]!;
            source.Publish(PropertyName);
            var current = GetDictionary(source)[PropertyName]!;
            source.Publish(PropertyName);
            var originalCount = Count(original);
            var currentCount = Count(current);
            _ = PurgeProperty(source);
            PropertyChangedEventManager.RemoveHandler(source, first, PropertyName);
            GC.KeepAlive(first);
            return (dead.IsAlive, dirt, Same: ReferenceEquals(original, current), originalCount, currentCount, calls, source.Subscribers);
        });
        await Assert.That(result.IsAlive).IsFalse();
        await Assert.That(result.dirt).IsFalse();
        await Assert.That(result.Same).IsEqualTo(enabled);
        await Assert.That(result.originalCount).IsEqualTo(initialListenerCount);
        await Assert.That(result.currentCount).IsEqualTo(enabled ? initialListenerCount : 1);
        await Assert.That(result.calls).IsEqualTo(publishedNotificationCount);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks a target collected after cloning produces a changed clone without mutating active delivery.</summary>
    /// <param name="enabled">Whether memory improvements are enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChangedActiveCloneIsInstalledAfterCleanup(bool enabled)
    {
        const int initialListenerCount = 2;
        const int publishedNotificationCount = 3;
        using var state = new SwitchState(enabled);
        var result = await OnOwner(static () =>
        {
            var source = new PropertySource();
            var retained = new Retention();
            var calls = 0;
            var armed = false;
            var dirt = false;
            EventHandler<PropertyChangedEventArgs> first = (_, _) =>
            {
                calls++;
                if (!armed)
                {
                    return;
                }

                armed = false;
                dirt = PurgeProperty(source);
            };
            PropertyChangedEventManager.AddHandler(source, first, PropertyName);
            var dictionary = GetDictionary(source);
            var setup = ProbeManager.CreateControlledList(first, retained);
            dictionary[PropertyName] = setup.List;
            source.Publish(null);
            var cached = dictionary.Contains(AllListenersKey);
            armed = true;
            source.Publish(PropertyName);
            var current = dictionary[PropertyName]!;
            var invalidated = !dictionary.Contains(AllListenersKey);
            source.Publish(PropertyName);
            var originalCount = Count(setup.List);
            var currentCount = Count(current);
            PropertyChangedEventManager.RemoveHandler(source, first, PropertyName);
            GC.KeepAlive(first);
            return (setup.Target.IsAlive, dirt, cached, invalidated, Replaced: !ReferenceEquals(setup.List, current),
                OriginalCount: originalCount, CurrentCount: currentCount, calls, source.Subscribers);
        });
        await Assert.That(result.IsAlive).IsFalse();
        await Assert.That(result.dirt).IsTrue();
        await Assert.That(result.cached).IsTrue();
        await Assert.That(result.invalidated).IsTrue();
        await Assert.That(result.Replaced).IsTrue();
        await Assert.That(result.OriginalCount).IsEqualTo(initialListenerCount);
        await Assert.That(result.CurrentCount).IsEqualTo(1);
        await Assert.That(result.calls).IsEqualTo(publishedNotificationCount);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks direct dictionary enumeration removes many empty buckets and invalidates a published aggregate.</summary>
    /// <param name="enabled">Whether memory improvements are enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeadPropertyBucketsAreRemovedBeforeFinalSourceDetach(bool enabled)
    {
        const int publishedNotificationCount = 2;
        using var state = new SwitchState(enabled);
        var result = await OnOwner(static () =>
        {
            const int deadBucketCount = 12;
            var source = new PropertySource();
            var retained = new Listener();
            PropertyChangedEventManager.AddHandler(source, retained.ReceiveProperty, PropertyName);
            var dead = new List<WeakReference>();
            for (var index = 0; index < deadBucketCount; index++)
            {
                dead.Add(AddCollectibleProperty(source, $"Dead{index}"));
            }

            source.Publish(null);
            var dictionary = GetDictionary(source);
            var cached = dictionary.Contains(AllListenersKey);
            Collect();
            var allDead = true;
            foreach (var target in dead)
            {
                allDead &= !target.IsAlive;
            }

            var dirt = PurgeProperty(source);
            var remaining = dictionary.Count;
            var invalidated = !dictionary.Contains(AllListenersKey);
            source.Publish(PropertyName);
            PropertyChangedEventManager.RemoveHandler(source, retained.ReceiveProperty, PropertyName);
            return (allDead, cached, dirt, remaining, invalidated, retained.Calls, source.Removes, source.Subscribers);
        });
        await Assert.That(result.allDead).IsTrue();
        await Assert.That(result.cached).IsTrue();
        await Assert.That(result.dirt).IsTrue();
        await Assert.That(result.remaining).IsEqualTo(1);
        await Assert.That(result.invalidated).IsTrue();
        await Assert.That(result.Calls).IsEqualTo(publishedNotificationCount);
        await Assert.That(result.Removes).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks callback removals remain deliverable until improved table enumeration finishes.</summary>
    /// <param name="enabled">Whether memory improvements are enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TableCallbacksObserveDeferredRemovalAcrossManagers(bool enabled)
    {
        const int managerCount = 2;
        using var state = new SwitchState(enabled);
        var result = await OnOwner(static () =>
        {
            var first = new ProbeManager { RemoveDuringPurge = true };
            var second = new ProbeManager { RemoveDuringPurge = true };
            var firstSource = new Source();
            var secondSource = new Source();
            var firstListener = new Listener();
            var secondListener = new Listener();
            first.Add(firstSource, firstListener);
            second.Add(secondSource, secondListener);
            var dirt = PurgeTable(first);
            var removed = !first.Contains(firstSource) && !second.Contains(secondSource);
            GC.KeepAlive(firstListener);
            GC.KeepAlive(secondListener);
            return (dirt, removed, first.VisibleAfterRemove, SecondVisible: second.VisibleAfterRemove, Calls: firstListener.Calls + secondListener.Calls,
                Visits: first.PurgeCalls + second.PurgeCalls, Subscribers: firstSource.Subscribers + secondSource.Subscribers);
        });
        await Assert.That(result.dirt).IsTrue();
        await Assert.That(result.removed).IsTrue();
        await Assert.That(result.VisibleAfterRemove).IsEqualTo(enabled);
        await Assert.That(result.SecondVisible).IsEqualTo(enabled);
        await Assert.That(result.Calls).IsEqualTo(enabled ? managerCount : 0);
        await Assert.That(result.Visits).IsEqualTo(managerCount);
        await Assert.That(result.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks weak source reclamation removes records while retaining other managers and live delivery.</summary>
    /// <param name="enabled">Whether memory improvements are enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeadSourcesArePurgedWithoutLosingLiveManagerRecords(bool enabled)
    {
        const int initialRecordCount = 3;
        const int liveManagerCount = 2;
        using var state = new SwitchState(enabled);
        var result = await OnOwner(static () =>
        {
            var first = new ProbeManager();
            var second = new ProbeManager();
            var source = new Source();
            var retained = new Listener();
            first.Add(source, retained);
            second.Add(source, retained);
            var dead = AddCollectibleSource(first, retained);
            Collect();
            var before = TableCount(first);
            _ = PurgeTable(first);
            source.Publish();
            var after = TableCount(first);
            var live = first.Contains(source) && second.Contains(source);
            GC.KeepAlive(retained);
            return (dead.IsAlive, before, after, live, first.DeadSources, retained.Calls, source.Subscribers);
        });
        await Assert.That(result.IsAlive).IsFalse();
        await Assert.That(result.before).IsEqualTo(initialRecordCount);
        await Assert.That(result.after).IsEqualTo(liveManagerCount);
        await Assert.That(result.live).IsTrue();
        await Assert.That(result.DeadSources).IsEqualTo(1);
        await Assert.That(result.Calls).IsEqualTo(liveManagerCount);
        await Assert.That(result.Subscribers).IsEqualTo(liveManagerCount);
    }

    /// <summary>Checks canonical callback failures preserve the improved purge state until explicitly reset.</summary>
    /// <param name="enabled">Whether memory improvements are enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallbackFailurePreservesCanonicalDeferredRemovalState(bool enabled)
    {
        using var state = new SwitchState(enabled);
        var result = await OnOwner(static () =>
        {
            var manager = new ProbeManager { FailDuringPurge = true };
            var source = new Source();
            var retained = new Listener();
            manager.Add(source, retained);
            var table = GetTable(manager);
            var inPurge = table.GetType().GetField("_inPurge", BindingFlags.Instance | BindingFlags.NonPublic)!;
            try
            {
                Exception? observed = null;
                try
                {
                    _ = PurgeTable(manager);
                }
                catch (TargetInvocationException error)
                {
                    observed = error.InnerException;
                }

                var active = (bool)inPurge.GetValue(table)!;
                manager.RemoveRecord(source);
                var visible = manager.Contains(source);
                source.Publish();
                GC.KeepAlive(retained);
                return (SameError: ReferenceEquals(observed, manager.Failure), active, visible, retained.Calls);
            }
            finally
            {
                manager.FailDuringPurge = false;
                inPurge.SetValue(table, false);
                ((IList)table.GetType().GetField("_toRemove", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(table)!).Clear();
                manager.Detach(source);
                manager.RemoveRecord(source);
            }
        });
        await Assert.That(result.SameError).IsTrue();
        await Assert.That(result.active).IsEqualTo(enabled);
        await Assert.That(result.visible).IsEqualTo(enabled);
        await Assert.That(result.Calls).IsEqualTo(enabled ? 1 : 0);
    }

    /// <summary>Checks overwriting a source record during purge follows the selected table enumeration semantics.</summary>
    /// <param name="enabled">Whether memory improvements are enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TableCallbackOverwriteUsesTheSelectedEnumerationSemantics(bool enabled)
    {
        using var state = new SwitchState(enabled);
        var result = await OnOwner(static () =>
        {
            var manager = new ProbeManager { OverwriteDuringPurge = true };
            var source = new Source();
            var retained = new Listener();
            manager.Add(source, retained);
            var table = GetTable(manager);
            var inPurge = table.GetType().GetField("_inPurge", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var completed = false;
            var dirt = false;
            Exception? observed = null;
            try
            {
                try
                {
                    dirt = PurgeTable(manager);
                    completed = true;
                }
                catch (TargetInvocationException error)
                {
                    observed = error.InnerException;
                }

                return (completed, dirt, ErrorType: observed?.GetType(), Active: (bool)inPurge.GetValue(table)!,
                    Overwritten: manager.DataWasReplaced(source), manager.PurgeCalls);
            }
            finally
            {
                manager.OverwriteDuringPurge = false;
                inPurge.SetValue(table, false);
                ((IList)table.GetType().GetField("_toRemove", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(table)!).Clear();
                manager.Detach(source);
                manager.RemoveRecord(source);
                GC.KeepAlive(retained);
            }
        });
        await Assert.That(result.completed).IsEqualTo(!enabled);
        await Assert.That(result.dirt).IsEqualTo(!enabled);
        await Assert.That(result.ErrorType).IsEqualTo(enabled ? typeof(InvalidOperationException) : null);
        await Assert.That(result.Active).IsEqualTo(enabled);
        await Assert.That(result.Overwritten).IsTrue();
        await Assert.That(result.PurgeCalls).IsEqualTo(1);
    }

    /// <summary>Gets protected source data from its real subscribed manager.</summary>
    /// <param name="source">The registered source.</param>
    /// <returns>The installed property buckets.</returns>
    private static IDictionary GetDictionary(PropertySource source) =>
        (IDictionary)typeof(WeakEventManager).GetProperty("Item", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source.Manager, [source])!;

    /// <summary>Invokes property cleanup under its real writer lock.</summary>
    /// <param name="source">The registered source.</param>
    /// <returns>Whether cleanup reports removed registrations.</returns>
    private static bool PurgeProperty(PropertySource source)
    {
        var manager = source.Manager;
        using var writeLock = (IDisposable)typeof(WeakEventManager).GetProperty("WriteLock", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(manager)!;
        var data = typeof(WeakEventManager).GetProperty("Item", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(manager, [source]);
        return data is not null && (bool)typeof(PropertyChangedEventManager).GetMethod("Purge", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(manager, [source, data, false])!;
    }

    /// <summary>Gets the table captured by a real manager.</summary>
    /// <param name="manager">The owner manager.</param>
    /// <returns>The captured registry.</returns>
    private static object GetTable(WeakEventManager manager) => typeof(WeakEventManager).GetField("_table", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(manager)!;

    /// <summary>Invokes an ordinary cleanup pass with the table's own writer lock.</summary>
    /// <param name="manager">A manager on the physical owner.</param>
    /// <returns>Whether any manager reported removed registrations.</returns>
    private static bool PurgeTable(WeakEventManager manager)
    {
        var table = GetTable(manager);
        return (bool)table.GetType().GetMethod("Purge", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(table, [false])!;
    }

    /// <summary>Reads registry size to verify weak source records are reclaimed.</summary>
    /// <param name="manager">A manager on the physical owner.</param>
    /// <returns>The number of source records.</returns>
    private static int TableCount(WeakEventManager manager)
    {
        var table = GetTable(manager);
        return ((IDictionary)table.GetType().GetField("_data", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(table)!).Count;
    }

    /// <summary>Reads the original listener list's public count.</summary>
    /// <param name="list">The stored list.</param>
    /// <returns>The number of entries.</returns>
    private static int Count(object list) => (int)list.GetType().GetProperty(nameof(Count))!.GetValue(list)!;

    /// <summary>Creates a collectible property target outside the collecting frame.</summary>
    /// <param name="source">The live source.</param>
    /// <param name="propertyName">The target bucket.</param>
    /// <returns>The weak target identity.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleProperty(PropertySource source, string propertyName)
    {
        var target = new Listener();
        PropertyChangedEventManager.AddHandler(source, target.ReceiveProperty, propertyName);
        return new(target);
    }

    /// <summary>Creates a weakly registered source outside the collecting frame.</summary>
    /// <param name="manager">The retained manager.</param>
    /// <param name="listener">The retained listener.</param>
    /// <returns>The weak source identity.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddCollectibleSource(ProbeManager manager, Listener listener)
    {
        var source = new Source();
        manager.Add(source, listener);
        return new(source);
    }

    /// <summary>Collects weak controls while retaining the real owner and live subscriptions.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Weak event memory switch regressions require explicit collection of targets and sources while their positive controls remain live.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Runs a scenario on a physical owner and always shuts its table down.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="action">The synchronous scenario.</param>
    /// <returns>The scenario observations.</returns>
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
        T observations = default!;
        ExceptionDispatchInfo? failure = null;
        try
        {
            observations = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }

        if (!owner.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            var timeout = new TimeoutException("The memory switch test owner did not finish.");
            if (failure is not null)
            {
                throw new AggregateException(failure.SourceException, timeout);
            }

            throw timeout;
        }

        failure?.Throw();
        return observations;
    }

    /// <summary>Restores the exact prior cache and effective AppContext state after each serialized scenario.</summary>
    private sealed class SwitchState : IDisposable
    {
        /// <summary>The exact runtime compatibility switch name.</summary>
        private const string SwitchName = "Switch.MS.Internal.EnableWeakEventMemoryImprovements";

        /// <summary>The private cached compatibility value.</summary>
        private readonly FieldInfo _cache = typeof(WeakEventManager).GetNestedType("CompatibilitySwitches", BindingFlags.NonPublic)!
            .GetField("_enableWeakEventMemoryImprovements", BindingFlags.Static | BindingFlags.NonPublic)!;

        /// <summary>The original integer cache state.</summary>
        private readonly int _previousCache;

        /// <summary>The original effective AppContext value.</summary>
        private readonly bool _previousValue;

        /// <summary>Initializes a new instance of the <see cref="SwitchState"/> class.</summary>
        /// <param name="enabled">The compatibility mode for this scenario.</param>
        internal SwitchState(bool enabled)
        {
            _previousCache = (int)_cache.GetValue(null)!;
            _previousValue = AppContext.TryGetSwitch(SwitchName, out var previous) && previous;
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, enabled);
            _cache.SetValue(null, 0);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, _previousValue);
            _cache.SetValue(null, _previousCache);
        }
    }

    /// <summary>Publishes original property notifications with observable physical detachment.</summary>
    private sealed class PropertySource : INotifyPropertyChanged
    {
        /// <summary>The physical event subscription.</summary>
        private PropertyChangedEventHandler? _changed;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _changed += value;
            remove
            {
                Removes++;
                _changed -= value;
            }
        }

        /// <summary>Gets the manager attached to this source.</summary>
        internal object Manager => _changed!.Target!;

        /// <summary>Gets physical detachments.</summary>
        internal int Removes { get; private set; }

        /// <summary>Gets remaining physical subscriptions.</summary>
        internal int Subscribers => _changed?.GetInvocationList().Length ?? 0;

        /// <summary>Publishes a property notification.</summary>
        /// <param name="propertyName">The original property name.</param>
        internal void Publish(string? propertyName) => _changed?.Invoke(this, new(propertyName));
    }

    /// <summary>Provides an ordinary event for real table lookup and delivery observations.</summary>
    private sealed class Source
    {
        /// <summary>The physical source event.</summary>
        internal event EventHandler? Raised;

        /// <summary>Gets remaining physical subscriptions.</summary>
        internal int Subscribers => Raised?.GetInvocationList().Length ?? 0;

        /// <summary>Publishes through the registered manager.</summary>
        internal void Publish() => Raised?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Records real typed and legacy listener deliveries.</summary>
    private sealed class Listener : IWeakEventListener
    {
        /// <summary>Gets the received notification count.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            Calls++;
            return true;
        }

        /// <summary>Records a typed property notification.</summary>
        /// <param name="sender">The original source.</param>
        /// <param name="args">The original event arguments.</param>
        internal void ReceiveProperty(object? sender, PropertyChangedEventArgs args) => Calls++;
    }

    /// <summary>Retains one target until the list clone has copied its live registration.</summary>
    private sealed class Retention
    {
        /// <summary>Gets or sets the controlled strong target reference.</summary>
        internal Listener? Target { get; set; } = new();
    }

    /// <summary>Uses protected manager operations while exposing real callback observations.</summary>
    private sealed class ProbeManager : WeakEventManager
    {
        /// <summary>Gets or sets whether ordinary cleanup removes its current live record.</summary>
        internal bool RemoveDuringPurge { get; set; }

        /// <summary>Gets or sets whether ordinary cleanup throws its sentinel failure.</summary>
        internal bool FailDuringPurge { get; set; }

        /// <summary>Gets or sets whether ordinary cleanup replaces the current live source data.</summary>
        internal bool OverwriteDuringPurge { get; set; }

        /// <summary>Gets the replacement installed through the protected source-data indexer.</summary>
        internal object? ReplacementData { get; private set; }

        /// <summary>Gets the sentinel callback failure.</summary>
        internal Exception Failure { get; } = new InvalidOperationException("Expected memory switch cleanup failure.");

        /// <summary>Gets whether removal left callback delivery data visible.</summary>
        internal bool VisibleAfterRemove { get; private set; }

        /// <summary>Gets ordinary cleanup callback count.</summary>
        internal int PurgeCalls { get; private set; }

        /// <summary>Gets cleanup callbacks whose weak source was collected.</summary>
        internal int DeadSources { get; private set; }

        /// <summary>Creates a typed list whose clone releases its last retained target after copying.</summary>
        /// <param name="first">The retained delivery callback.</param>
        /// <param name="retained">The controlled target holder.</param>
        /// <returns>The list and weak target identity.</returns>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static (object List, WeakReference Target) CreateControlledList(EventHandler<PropertyChangedEventArgs> first, Retention retained)
        {
            var list = new ControlledList(retained);
            list.AddHandler(first);
            list.AddHandler(new EventHandler<PropertyChangedEventArgs>(retained.Target!.ReceiveProperty));
            return (list, new(retained.Target));
        }

        /// <summary>Registers a retained listener on a real event.</summary>
        /// <param name="source">The live source.</param>
        /// <param name="listener">The retained target.</param>
        internal void Add(Source source, Listener listener) => ProtectedAddListener(source, listener);

        /// <summary>Checks data through the real protected table lookup.</summary>
        /// <param name="source">The live source.</param>
        /// <returns>Whether the source record remains visible.</returns>
        internal bool Contains(Source source) => this[source] is not null;

        /// <summary>Checks that callback replacement remains installed in the protected source-data table.</summary>
        /// <param name="source">The source whose data was overwritten.</param>
        /// <returns>Whether the replacement remains stored.</returns>
        internal bool DataWasReplaced(Source source) => ReferenceEquals(this[source], ReplacementData);

        /// <summary>Requests record removal through the real protected operation.</summary>
        /// <param name="source">The live source.</param>
        internal void RemoveRecord(Source source) => Remove(source);

        /// <summary>Detaches the physical test event.</summary>
        /// <param name="source">The live source.</param>
        internal void Detach(Source source) => StopListening(source);

        /// <inheritdoc/>
        protected override void StartListening(object source) => ((Source)source).Raised += OnRaised;

        /// <inheritdoc/>
        protected override void StopListening(object source) => ((Source)source).Raised -= OnRaised;

        /// <inheritdoc/>
        protected override bool Purge(object source, object data, bool purgeAll)
        {
            if (purgeAll)
            {
                return base.Purge(source, data, true);
            }

            PurgeCalls++;
            if (source is null)
            {
                DeadSources++;
            }

            if (FailDuringPurge)
            {
                throw Failure;
            }

            if (OverwriteDuringPurge && source is Source overwritten)
            {
                ReplacementData = new();
                this[overwritten] = ReplacementData;
                return true;
            }

            if (RemoveDuringPurge && source is Source live)
            {
                Remove(live);
                VisibleAfterRemove = this[live] is not null;
                live.Publish();
                StopListening(live);
                return true;
            }

            return base.Purge(source, data, false);
        }

        /// <summary>Delivers through the table lookup under test.</summary>
        /// <param name="sender">The original source.</param>
        /// <param name="args">The original event arguments.</param>
        private void OnRaised(object? sender, EventArgs args) => DeliverEvent(sender!, args);

        /// <summary>Injects collection after a real typed clone has copied the live target.</summary>
        private sealed class ControlledList : ListenerList<PropertyChangedEventArgs>
        {
            /// <summary>The target holder released at the clone boundary.</summary>
            private readonly Retention _retained;

            /// <summary>Initializes a new instance of the <see cref="ControlledList"/> class.</summary>
            /// <param name="retained">The controlled target holder.</param>
            internal ControlledList(Retention retained) => _retained = retained;

            /// <inheritdoc/>
            public override ListenerList Clone()
            {
                var clone = base.Clone();
                _retained.Target = null;
                Collect();
                return clone;
            }
        }
    }
}
