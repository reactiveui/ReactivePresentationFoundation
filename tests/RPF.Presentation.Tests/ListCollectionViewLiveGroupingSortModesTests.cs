// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks native live364 grouped-sort reentry across live-shaping modes.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveGroupingSortModesTests
{
    /// <summary>Checks the deferred batch, paired events, and state after two dispatcher pumps.</summary>
    /// <param name="mode">The reentrant mutation scenario.</param>
    /// <param name="expectedEvents">The native event sequence.</param>
    /// <param name="expectedState">The final flattened and grouped membership.</param>
    /// <param name="throws">Whether the first pump fails.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("mixed-group", "G:Move:0>3:a|View:Move:0>3:a|View:Add:-1>4:b|G:Remove:0>-1:b|View:Remove:0>-1:b", "c,d,a,b|G:c,d,a;H:b", false)]
    [Arguments("mixed-filter", "G:Move:0>3:a|View:Move:0>3:a|G:Remove:0>-1:b|View:Remove:0>-1:b", "c,d,a|G:c,d,a", false)]
    [Arguments("multi", "G:Move:0>3:a|View:Move:0>3:a|H:Move:0>3:a|View:Move:4>7:a", "b,c,d,a,b,c,d,a|G:b,c,d,a;H:b,c,d,a", true)]
    [Arguments("dense", "G:Move:0>1:a|View:Move:0>1:a", "b,a,c,d|G:b,a,c,d", true)]
    [Arguments("dense-existing", "G:Move:0>1:a|View:Move:0>1:a|G:Move:3>2:d|View:Move:3>2:d", "b,a,d,c|G:b,a,d,c", false)]
    public async Task ReentrantMutationMatchesNative(string mode, string expectedEvents, string expectedState, bool throws)
    {
        const int secondKey = 2;
        const int thirdKey = 3;
        const int fourthKey = 4;
        const int movedKey = 5;
        const int denseKey = 6;
        var a = new Row("a", 1);
        var b = new Row("b", secondKey);
        var c = new Row("c", thirdKey);
        var d = new Row("d", fourthKey);
        var view = new ListCollectionView(new ObservableCollection<Row> { a, b, c, d });
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        view.GroupDescriptions.Add(mode == "multi" ? new MultiGroup() : new PropertyGroupDescription(nameof(Row.Group)));
        view.IsLiveSorting = true;
        if (mode is "mixed-group" or "mixed-filter")
        {
            view.IsLiveGrouping = true;
            view.Filter = static item => ((Row)item).Visible;
            view.LiveFilteringProperties.Add(nameof(Row.Visible));
            view.IsLiveFiltering = true;
        }

        var events = new List<string>();
        ObserveGroups(view, mode, b, c, events);
        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => events.Add(Describe("View", e));
        a.Key = movedKey;
        if (mode is "dense" or "dense-existing")
        {
            c.Key = 0;
            d.Key = denseKey;
        }

        var before = Snapshot(view);
        var beforeEvents = events.Count;
        var exception = CapturePumpException();
        var after = Snapshot(view);
        var afterEvents = string.Join('|', events);
        var secondException = CapturePumpException();

        var initial = mode == "multi" ? "a,b,c,d,a,b,c,d|G:a,b,c,d;H:a,b,c,d" : "a,b,c,d|G:a,b,c,d";
        await Assert.That(before).IsEqualTo(initial);
        await Assert.That(beforeEvents).IsEqualTo(0);
        await Assert.That(exception is InvalidOperationException).IsEqualTo(throws);
        await Assert.That(after).IsEqualTo(expectedState);
        await Assert.That(afterEvents).IsEqualTo(expectedEvents);
        await Assert.That(secondException).IsNull();
        await Assert.That(Snapshot(view)).IsEqualTo(expectedState);
        await Assert.That(string.Join('|', events)).IsEqualTo(expectedEvents);
    }

    /// <summary>Observes group changes and performs the first reentrant mutation.</summary>
    /// <param name="view">The observed view.</param>
    /// <param name="mode">The reentrant mutation scenario.</param>
    /// <param name="b">The row mutated by most scenarios.</param>
    /// <param name="c">The row mutated in the dense-existing scenario.</param>
    /// <param name="events">The recorded event descriptions.</param>
    private static void ObserveGroups(ListCollectionView view, string mode, Row b, Row c, List<string> events)
    {
        var changed = false;
        foreach (var entry in view.Groups!)
        {
            var group = (CollectionViewGroup)entry;
            ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, e) =>
            {
                events.Add(Describe((string)group.Name, e));
                if (changed || e.Action != NotifyCollectionChangedAction.Move)
                {
                    return;
                }

                changed = true;
                MutateReentrantly(mode, b, c);
            };
        }
    }

    /// <summary>Applies the mutation associated with the observed move.</summary>
    /// <param name="mode">The reentrant mutation scenario.</param>
    /// <param name="b">The row mutated by most scenarios.</param>
    /// <param name="c">The row mutated in the dense-existing scenario.</param>
    private static void MutateReentrantly(string mode, Row b, Row c)
    {
        const int reentrantKey = 7;
        if (mode == "mixed-group")
        {
            b.Group = "H";
            return;
        }

        if (mode == "mixed-filter")
        {
            b.Visible = false;
            return;
        }

        if (mode == "dense-existing")
        {
            c.Key = reentrantKey;
            return;
        }

        b.Key = reentrantKey;
    }

    /// <summary>Formats an event's source, action, indices, and row.</summary>
    /// <param name="source">The notification source.</param>
    /// <param name="e">The collection change.</param>
    /// <returns>The event description.</returns>
    private static string Describe(string source, NotifyCollectionChangedEventArgs e) =>
        $"{source}:{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}:{Names(e.NewItems ?? e.OldItems!)}";

    /// <summary>Formats flattened and grouped membership.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The membership snapshot.</returns>
    private static string Snapshot(ListCollectionView view)
    {
        var groups = new List<string>();
        foreach (var entry in view.Groups!)
        {
            var group = (CollectionViewGroup)entry;
            groups.Add($"{group.Name}:{Names(group.Items)}");
        }

        return $"{Names(view)}|{string.Join(';', groups)}";
    }

    /// <summary>Formats row identities in order.</summary>
    /// <param name="items">The rows.</param>
    /// <returns>The comma-separated names.</returns>
    private static string Names(IEnumerable items)
    {
        var names = new List<string>();
        foreach (Row item in items)
        {
            names.Add(item.Name);
        }

        return string.Join(',', names);
    }

    /// <summary>Processes dispatcher work and captures any failure.</summary>
    /// <returns>The exception, if any.</returns>
    private static Exception? CapturePumpException()
    {
        try
        {
            var frame = new DispatcherFrame();
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    /// <summary>Places each row in both groups.</summary>
    private sealed class MultiGroup : GroupDescription
    {
        /// <inheritdoc />
        public override object GroupNameFromItem(object item, int level, CultureInfo culture) => new[] { "G", "H" };
    }

    /// <summary>An observable row in the native probe.</summary>
    /// <param name="name">The stable identity.</param>
    /// <param name="key">The initial sort key.</param>
    private sealed class Row(string name, int key) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the sort key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Key)));
            }
        } = key;

        /// <summary>Gets or sets the group.</summary>
        public string Group
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Group)));
            }
        } = "G";

        /// <summary>Gets or sets a value indicating whether the row passes the filter.</summary>
        public bool Visible
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Visible)));
            }
        } = true;
    }
}
