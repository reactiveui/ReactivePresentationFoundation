// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native WPF cancellation timing for alternate list sources.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveGroupingSourceTests
{
    /// <summary>The source count with a repeated occurrence.</summary>
    private const int DuplicateSourceCount = 3;

    /// <summary>The source count without a repeated occurrence.</summary>
    private const int OrdinarySourceCount = 2;

    /// <summary>Checks cancellation preserves accepted keys until deferred grouping runs.</summary>
    /// <param name="synchronized">Whether the observable source uses synchronization.</param>
    /// <param name="duplicate">Whether the changed object occurs twice.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CancelNewPreservesUnrelatedPendingGrouping(bool synchronized, bool duplicate)
    {
        var first = new Row("a", "A");
        var changed = new Row("b", "B");
        IList source = synchronized ? new ObservableCollection<Row>() : new ArrayList();
        _ = source.Add(first);
        _ = source.Add(changed);
        if (duplicate)
        {
            _ = source.Add(changed);
        }

        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, new());
        }

        try
        {
            var view = new ListCollectionView(source);
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
            view.LiveGroupingProperties.Add(nameof(Row.Group));
            view.IsLiveGrouping = true;
            _ = view.AddNewItem(new Row("n", "A"));
            changed.Group = "C";
            var events = new List<string>();
            ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => events.Add(Describe(args));
            view.CancelNew();
            var members = duplicate ? "b,b" : "b";
            await Assert.That(Snapshot(view)).IsEqualTo($"A:a;B:{members}");
            await Assert.That(string.Join(";", events)).IsEqualTo(duplicate ? "Remove:n:3>-1" : "Remove:n:2>-1");
            await Assert.That(view.IsAddingNew).IsFalse();
            await Assert.That(source.Count).IsEqualTo(duplicate ? DuplicateSourceCount : OrdinarySourceCount);
            Pump();
            await Assert.That(Snapshot(view)).IsEqualTo($"A:a;C:{members}");
        }
        finally
        {
            if (synchronized)
            {
                BindingOperations.DisableCollectionSynchronization(source);
            }
        }
    }

    /// <summary>Records grouped identities in accepted order.</summary>
    /// <param name="view">The view to inspect.</param>
    /// <returns>The membership snapshot.</returns>
    private static string Snapshot(ListCollectionView view)
    {
        var groups = new List<string>();
        foreach (var entry in view.Groups!)
        {
            var group = (CollectionViewGroup)entry;
            var members = new List<string>();
            foreach (var item in group.Items)
            {
                var row = (Row)item;
                members.Add(row.Name);
            }

            groups.Add($"{group.Name}:{string.Join(",", members)}");
        }

        return string.Join(";", groups);
    }

    /// <summary>Records cancellation notification data.</summary>
    /// <param name="args">The notification.</param>
    /// <returns>The notification snapshot.</returns>
    private static string Describe(NotifyCollectionChangedEventArgs args) =>
        $"{args.Action}:{(args.OldItems?[0] as Row)?.Name}:{args.OldStartingIndex}>{args.NewStartingIndex}";

    /// <summary>Drains deferred grouping callbacks.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>A row with an observable grouping key.</summary>
    /// <param name="name">The stable identity.</param>
    /// <param name="group">The initial grouping key.</param>
    private sealed class Row(string name, string group) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the grouping key.</summary>
        public string Group
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Group)));
            }
        } = group;
    }
}
