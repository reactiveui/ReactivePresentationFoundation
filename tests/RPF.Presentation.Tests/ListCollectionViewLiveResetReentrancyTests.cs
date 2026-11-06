// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks native reset behavior during live observer removal.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class ListCollectionViewLiveResetReentrancyTests
{
    /// <summary>The second row's value and the original item count.</summary>
    private const int SecondValue = 2;

    /// <summary>The nested row's sort value.</summary>
    private const int ThirdValue = 3;

    /// <summary>Checks the old live list, currency, and nested source changes during reset.</summary>
    /// <param name="synchronized">Whether the source has a synchronization registration.</param>
    /// <param name="action">The action taken by the first removal callback.</param>
    /// <param name="expected">The native sequence of callback and collection states.</param>
    /// <param name="error">The native exception type, if any.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "none", "a:2:-1:0:1;b:2:-1:0:0;Reset:0:-1", "")]
    [Arguments(true, "none", "a:2:-1:0:1;b:2:-1:0:0;Reset:0:-1", "")]
    [Arguments(false, "detach", "a:2:-1:0:1;b:2:-1:0:0", "NullReferenceException")]
    [Arguments(true, "detach", "a:2:-1:0:1;b:2:-1:0:0;Reset:0:-1", "")]
    [Arguments(false, "refresh", "a:2:-1:0:1;b:2:-1:0:0;Reset:0:-1;Reset:0:-1", "")]
    [Arguments(true, "refresh", "a:2:-1:0:1;b:2:-1:0:0;Reset:0:-1;Reset:0:-1", "")]
    [Arguments(false, "add", "a:2:-1:0:1;Add:3:-1;b:3:-1:0:0;Reset:1:0", "")]
    [Arguments(true, "add", "a:2:-1:0:1;Add:3:-1;b:3:-1:0:0;Reset:1:0", "")]
    [Arguments(false, "throw", "a:2:-1:0:1", "InvalidOperationException")]
    [Arguments(true, "throw", "a:2:-1:0:1", "InvalidOperationException")]
    public async Task ResetRetiresObserversInNativeOrder(bool synchronized, string action, string expected, string error)
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var source = new ObservableCollection<Row> { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        var log = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => log.Add($"{args.Action}:{view.Count}:{view.CurrentPosition}");
        var calls = 0;
        void Removed(Row row)
        {
            log.Add($"{row.Name}:{view.Count}:{view.CurrentPosition}:{first.Subscribers}:{second.Subscribers}");
            calls++;
            if (calls != 1)
            {
                return;
            }

            PerformNestedAction(action, view, source);
        }

        first.Removed = Removed;
        second.Removed = Removed;
        Exception? failure = null;
        try
        {
            source.Clear();
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            first.Removed = null;
            second.Removed = null;
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }

        await Assert.That(failure?.GetType().Name ?? string.Empty).IsEqualTo(error);
        await Assert.That(string.Join(';', log)).IsEqualTo(expected);
        await Assert.That(view.Count).IsEqualTo(ExpectedCount(action));
        await Assert.That(second.Subscribers).IsEqualTo(action == "throw" ? 1 : 0);
    }

    /// <summary>A refresh keeps the old current reference when an equal replacement is found.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetKeepsEqualCurrentItemReference()
    {
        var original = new Row("a", 1);
        var replacement = new Row("a", 1);
        var source = new ResettableRows { original };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        source.ReplaceAndReset(replacement);
        await Assert.That(ReferenceEquals(view.CurrentItem, original)).IsTrue();
        await Assert.That(ReferenceEquals(view.GetItemAt(0), replacement)).IsTrue();
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
    }

    /// <summary>An empty live list still publishes the refresh currency cycle on reset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyResetPublishesCurrencyCycle()
    {
        var source = new ObservableCollection<Row>();
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        var events = new List<string>();
        view.CurrentChanging += (_, _) => events.Add("changing");
        view.CurrentChanged += (_, _) => events.Add("changed");
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => events.Add(args.Action.ToString());
        source.Clear();
        await Assert.That(string.Join(';', events)).IsEqualTo("changing;Reset;changed");
    }

    /// <summary>Runs the operation requested by the first removal callback.</summary>
    /// <param name="action">The operation name.</param>
    /// <param name="view">The view being refreshed.</param>
    /// <param name="source">The source collection.</param>
    private static void PerformNestedAction(string action, ListCollectionView view, ObservableCollection<Row> source)
    {
        if (action == "detach")
        {
            view.DetachFromSourceCollection();
        }
        else if (action == "refresh")
        {
            view.Refresh();
        }
        else if (action == "add")
        {
            source.Add(new("c", ThirdValue));
        }
        else if (action == "throw")
        {
            throw new InvalidOperationException("callback");
        }
    }

    /// <summary>Gets the native final view size for a nested operation.</summary>
    /// <param name="action">The operation name.</param>
    /// <returns>The expected size.</returns>
    private static int ExpectedCount(string action) => action switch { "throw" => SecondValue, "add" => 1, _ => 0 };

    /// <summary>Replaces one item and raises a source reset.</summary>
    private sealed class ResettableRows : ObservableCollection<Row>
    {
        /// <summary>Replaces the first item before notifying listeners of a reset.</summary>
        /// <param name="row">The replacement.</param>
        public void ReplaceAndReset(Row row)
        {
            Items[0] = row;
            OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
        }
    }

    /// <summary>Reports property observer removal to the test.</summary>
    /// <param name="name">The row identifier.</param>
    /// <param name="value">The sorting value.</param>
    private sealed class Row(string name, int value) : INotifyPropertyChanged
    {
        /// <summary>The installed handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _handlers += value;
            remove
            {
                _handlers -= value;
                Removed?.Invoke(this);
            }
        }

        /// <summary>Gets the row identifier.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the sorting value.</summary>
        public int Value { get; } = value;

        /// <summary>Gets the number of installed handlers.</summary>
        public int Subscribers => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets the removal callback.</summary>
        public Action<Row>? Removed { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is Row row && Name == row.Name;

        /// <inheritdoc/>
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Name);
    }
}
