// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks native sparse and dense live-sort callback reentry behavior.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveUngroupedSortReentryTests
{
    /// <summary>Checks dirty-list enumeration and dense insertion-pass callback boundaries.</summary>
    /// <param name="dense">Whether all occurrences start dirty.</param>
    /// <param name="callback">The item or channel changed by the first move callback.</param>
    /// <param name="expectedException">Whether native sparse dirty enumeration fails.</param>
    /// <param name="expectedEvents">The native collection event trace.</param>
    /// <param name="expectedOrder">The native final occurrence order.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "pending", false, "Move:0>3:b,c,d,a|Move:0>3:c,d,a,b|Move:0>2:d,a,c,b", "d,a,c,b")]
    [Arguments(false, "clean", true, "Move:0>3:b,c,d,a", "b,c,d,a")]
    [Arguments(false, "current", true, "Move:0>3:b,c,d,a", "b,c,d,a")]
    [Arguments(false, "filter", false, "Move:0>3:b,c,d,a|Move:0>3:c,d,a,b|Move:0>3:d,a,b,c|Remove:0>-1:a,b,c", "a,b,c")]
    [Arguments(true, "pending", false, "Move:1>0:b,a,c,d|Move:2>0:c,b,a,d", "c,b,a,d")]
    [Arguments(true, "current", false, "Move:1>0:b,a,c,d|Move:2>0:c,b,a,d|Move:3>0:d,c,b,a", "d,c,b,a")]
    [Arguments(true, "settled", false, "Move:1>0:b,a,c,d|Move:2>0:c,b,a,d|Move:3>0:d,c,b,a", "d,c,b,a")]
    [Arguments(true, "filter", false, "Move:1>0:b,a,c,d|Move:2>0:c,b,a,d|Move:3>0:d,c,b,a|Remove:0>-1:c,b,a", "c,b,a")]
    public async Task SortMoveCallbackMatchesNative(
        bool dense,
        string callback,
        bool expectedException,
        string expectedEvents,
        string expectedOrder)
    {
        const int rowCount = 4;
        const int firstDirtyKey = 10;
        var rows = new Row[rowCount];
        for (var index = 0; index < rowCount; index++)
        {
            rows[index] = new(((char)('a' + index)).ToString(), index);
        }

        var view = new ListCollectionView(new ObservableCollection<Row>(rows));
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        if (callback == "filter")
        {
            view.Filter = static item => ((Row)item).Included;
            view.LiveFilteringProperties.Add(nameof(Row.Included));
            view.IsLiveFiltering = true;
        }

        var events = new List<string>();
        RegisterCallback(view, rows, events, callback, dense);

        for (var index = 0; index < (dense ? rowCount : rowCount - 1); index++)
        {
            rows[index].Key = firstDirtyKey + (dense ? rowCount - 1 - index : index);
        }

        var beforePump = Names(view);
        var eventsBeforePump = events.Count;
        var exception = CapturePumpException();
        var afterPump = Names(view);
        var eventsAfterPump = string.Join('|', events);
        var secondException = CapturePumpException();

        await Assert.That(beforePump).IsEqualTo("a,b,c,d");
        await Assert.That(eventsBeforePump).IsEqualTo(0);
        await Assert.That(exception is InvalidOperationException).IsEqualTo(expectedException);
        await Assert.That(exception is null || exception is InvalidOperationException).IsTrue();
        await Assert.That(afterPump).IsEqualTo(expectedOrder);
        await Assert.That(eventsAfterPump).IsEqualTo(expectedEvents);
        await Assert.That(secondException is null).IsTrue();
        await Assert.That(Names(view)).IsEqualTo(expectedOrder);
        await Assert.That(string.Join('|', events)).IsEqualTo(expectedEvents);
        await Assert.That(view.IsLiveSorting).IsTrue();
    }

    /// <summary>Records collection changes and performs the first callback mutation.</summary>
    /// <param name="view">The observed view.</param>
    /// <param name="rows">The source rows.</param>
    /// <param name="events">The recorded event trace.</param>
    /// <param name="callback">The item or channel to mutate.</param>
    /// <param name="dense">Whether all occurrences start dirty.</param>
    private static void RegisterCallback(ListCollectionView view, Row[] rows, List<string> events, string callback, bool dense)
    {
        const int callbackKey = 21;
        var changed = false;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, change) =>
        {
            events.Add($"{change.Action}:{change.OldStartingIndex}>{change.NewStartingIndex}:{Names(view)}");
            if (changed)
            {
                return;
            }

            changed = true;
            if (callback == "filter")
            {
                rows[^1].Included = false;
            }
            else
            {
                var target = callback switch
                {
                    "pending" => dense ? rows[^1] : rows[1],
                    "clean" => rows[^1],
                    "current" => dense ? rows[1] : rows[0],
                    _ => rows[0],
                };
                target.Key = callbackKey;
            }
        };
    }

    /// <summary>Formats visible row identities.</summary>
    /// <param name="items">The observed view.</param>
    /// <returns>The comma-separated row names.</returns>
    private static string Names(IEnumerable items)
    {
        var names = new List<string>();
        foreach (Row row in items)
        {
            names.Add(row.Name);
        }

        return string.Join(',', names);
    }

    /// <summary>Runs queued live changes and captures their dispatcher failure.</summary>
    /// <returns>The failure, if any.</returns>
    private static Exception? CapturePumpException()
    {
        try
        {
            var frame = new DispatcherFrame();
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>An item with independently observed sorting and filtering channels.</summary>
    /// <param name="name">The stable row identity.</param>
    /// <param name="key">The initial sort key.</param>
    private sealed class Row(string name, int key) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable row identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the observed sort key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Key)));
            }
        } = key;

        /// <summary>Gets or sets the observed filter decision.</summary>
        public bool Included
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Included)));
            }
        } = true;
    }
}
