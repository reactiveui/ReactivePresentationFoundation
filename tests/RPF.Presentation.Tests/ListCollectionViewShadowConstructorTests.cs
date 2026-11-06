// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks representative constructor selection during queued cross-thread changes.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class ListCollectionViewShadowConstructorTests
{
    /// <summary>Bounds worker completion.</summary>
    private static readonly TimeSpan WorkerTimeout = TimeSpan.FromSeconds(5);

    /// <summary>AddNew chooses the old shadow's constructor before draining a queued replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AddNewUsesConstructorFromShadowBeforePendingReplacement()
    {
        var gate = new object();
        var source = new ObservableCollection<object> { new ListCollectionViewItemConstructorParityTests.Constructible() };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        try
        {
            var failure = RunWorker(() =>
            {
                lock (gate)
                {
                    source[0] = new ListCollectionViewItemConstructorParityTests.NoDefault(0);
                }
            });
            var added = view.AddNew();
            view.CancelNew();
            view.Dispatcher.Pump();
            await Assert.That(failure).IsNull();
            await Assert.That(added).IsTypeOf<ListCollectionViewItemConstructorParityTests.Constructible>();
            await Assert.That(source.Count).IsEqualTo(1);
            await Assert.That(source[0]).IsTypeOf<ListCollectionViewItemConstructorParityTests.NoDefault>();
        }
        finally
        {
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }
    }

    /// <summary>Queued additions and removals do not change the representative until shadow replay.</summary>
    /// <param name="add">Whether a worker adds rather than removes the item.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CapabilityUsesShadowBeforeQueuedChange(bool add)
    {
        var gate = new object();
        var source = new ObservableCollection<object>();
        if (!add)
        {
            source.Add(new ListCollectionViewItemConstructorParityTests.Constructible());
        }

        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        try
        {
            var failure = RunWorker(() =>
            {
                lock (gate)
                {
                    if (add)
                    {
                        source.Add(new ListCollectionViewItemConstructorParityTests.Constructible());
                    }
                    else
                    {
                        source.Clear();
                    }
                }
            });
            var before = view.CanAddNew;
            view.Dispatcher.Pump();
            var after = view.CanAddNew;
            await Assert.That(failure).IsNull();
            await Assert.That(before).IsEqualTo(!add);
            await Assert.That(after).IsTrue();
        }
        finally
        {
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }
    }

    /// <summary>Capability callbacks observe the previous shadow before replacement is replayed.</summary>
    /// <param name="observe">Whether the callback queries capability during notification.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CapabilityCallbackUsesOldShadowBeforeReplacement(bool observe)
    {
        var gate = new object();
        var source = new ObservableCollection<object> { new ListCollectionViewItemConstructorParityTests.Constructible() };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        bool? during = null;
        void OnPropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            _ = sender;
            during = args.PropertyName == nameof(ListCollectionView.CanAddNew) ? view.CanAddNew : during;
        }

        if (observe)
        {
            ((INotifyPropertyChanged)view).PropertyChanged += OnPropertyChanged;
        }

        try
        {
            var failure = RunWorker(() =>
            {
                lock (gate)
                {
                    source[0] = new ListCollectionViewItemConstructorParityTests.NoDefault(0);
                }
            });
            view.Dispatcher.Pump();
            var after = view.CanAddNew;
            await Assert.That(failure).IsNull();
            await Assert.That(during).IsEqualTo(observe ? true : null);
            await Assert.That(after).IsEqualTo(observe);
        }
        finally
        {
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }
    }

    /// <summary>Grouped views notify once before the old representative is replaced.</summary>
    /// <param name="observe">Whether the handler queries capability during the notification.</param>
    /// <param name="sorted">Whether the view also sorts its items.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, true)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(false, false)]
    public async Task GroupedCapabilityUsesOldShadowBeforeReplacement(bool observe, bool sorted)
    {
        var gate = new object();
        var source = new ObservableCollection<object> { new GroupRow() };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupRow.Group)));
        if (sorted)
        {
            view.CustomSort = Comparer<object>.Create(static (_, _) => 0);
        }

        bool? during = null;
        var calls = 0;
        void OnPropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            _ = sender;
            if (args.PropertyName != nameof(ListCollectionView.CanAddNew))
            {
                return;
            }

            calls++;
            during = observe ? view.CanAddNew : during;
        }

        ((INotifyPropertyChanged)view).PropertyChanged += OnPropertyChanged;
        try
        {
            var failure = RunWorker(() =>
            {
                lock (gate)
                {
                    source[0] = new GroupNoDefault(0);
                }
            });
            view.Dispatcher.Pump();
            var after = view.CanAddNew;
            await Assert.That(failure).IsNull();
            await Assert.That(calls).IsEqualTo(1);
            await Assert.That(during).IsEqualTo(observe ? true : null);
            await Assert.That(after).IsEqualTo(observe);
        }
        finally
        {
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }
    }

    /// <summary>Runs a source mutation on a physical worker thread.</summary>
    /// <param name="action">The mutation.</param>
    /// <returns>The captured failure, if any.</returns>
    private static Exception? RunWorker(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(WorkerTimeout))
        {
            throw new TimeoutException("The source worker did not finish.");
        }

        return failure;
    }

    /// <summary>A constructible representative with a stable grouping key.</summary>
    public sealed class GroupRow
    {
        /// <summary>Gets the grouping key.</summary>
        public string Group => "g";
    }

    /// <summary>A representative lacking a default constructor.</summary>
    /// <param name="value">The constructor argument.</param>
    public sealed class GroupNoDefault(int value)
    {
        /// <summary>Gets the constructor argument.</summary>
        public int Value { get; } = value;

        /// <summary>Gets the grouping key.</summary>
        public string Group => "g";
    }
}
