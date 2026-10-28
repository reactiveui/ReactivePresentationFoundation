// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native WPF comparer failure recovery during a live-sorted edit commit.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveCommitExceptionTests
{
    /// <summary>The second row initial key.</summary>
    private const int SecondKey = 2;

    /// <summary>The third row initial key.</summary>
    private const int ThirdKey = 3;

    /// <summary>The second row updated key.</summary>
    private const int UpdatedSecondKey = 4;

    /// <summary>The third row updated key.</summary>
    private const int UpdatedThirdKey = 6;

    /// <summary>Checks that a failed comparison preserves later live moves and currency.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingCommitComparerPreservesSubsequentLiveSortNotifications()
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        var trace = await completion.Task;
        await Assert.That(trace).IsEqualTo(
            "failed:InvalidOperationException|A(1),B(2),C(3)|current=A@0|edit=False/null|ends=1\n" +
            "Move:1>2|A(1),C(3),B(4)|current=A@0|edit=False/null|ends=1\n" +
            "B:pumped|A(1),C(3),B(4)|current=A@0|edit=False/null|ends=1\n" +
            "retry|A(1),C(3),B(4)|current=A@0|edit=False/null|ends=1\n" +
            "Move:1>2|A(1),B(4),C(6)|current=A@0|edit=False/null|ends=1\n" +
            "C:pumped|A(1),B(4),C(6)|current=A@0|edit=False/null|ends=1");
    }

    /// <summary>Captures both stable and collection-callback state without pumping before B changes.</summary>
    /// <returns>The collection and transaction trace.</returns>
    private static string Observe()
    {
        var first = new Row("A", 1);
        var second = new Row("B", SecondKey);
        var third = new Row("C", ThirdKey);
        var comparer = new ThrowOnceComparer();
        var view = new ListCollectionView(new ObservableCollection<Row> { first, second, third }) { CustomSort = comparer };
        view.LiveSortingProperties.Add(nameof(Row.Key));
        view.IsLiveSorting = true;
        _ = view.MoveCurrentTo(first);
        var trace = new List<string>();
        string Snapshot()
        {
            var rows = new List<string>();
            foreach (Row row in view)
            {
                rows.Add(row.ToString());
            }

            return $"{string.Join(",", rows)}|current={((Row?)view.CurrentItem)?.Name}@{view.CurrentPosition}|" +
                $"edit={view.IsEditingItem}/{((Row?)view.CurrentEditItem)?.Name ?? "null"}|ends={first.EndCount}";
        }
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => trace.Add($"{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}|{Snapshot()}");
        view.EditItem(first);
        comparer.ThrowNext = true;
        var failure = "none";
        try
        {
            view.CommitEdit();
        }
        catch (InvalidOperationException error)
        {
            failure = error.GetType().Name;
        }

        trace.Add($"failed:{failure}|{Snapshot()}");
        second.Key = UpdatedSecondKey;
        Pump();
        trace.Add($"B:pumped|{Snapshot()}");
        view.CommitEdit();
        trace.Add($"retry|{Snapshot()}");
        third.Key = UpdatedThirdKey;
        Pump();
        trace.Add($"C:pumped|{Snapshot()}");
        return string.Join("\n", trace);
    }

    /// <summary>Drains deferred live shaping.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>A custom comparer that recovers after one failure.</summary>
    private sealed class ThrowOnceComparer : IComparer
    {
        /// <summary>Gets or sets whether the next comparison fails.</summary>
        public bool ThrowNext { get; set; }

        /// <inheritdoc/>
        public int Compare(object? x, object? y)
        {
            if (ThrowNext)
            {
                ThrowNext = false;
                throw new InvalidOperationException("Comparer failed once.");
            }

            return ((Row)x!).Key.CompareTo(((Row)y!).Key);
        }
    }

    /// <summary>An observable editable source row.</summary>
    /// <param name="name">The row identity.</param>
    /// <param name="key">The initial sort key.</param>
    private sealed class Row(string name, int key) : INotifyPropertyChanged, IEditableObject
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the row identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the number of committed edits.</summary>
        public int EndCount { get; private set; }

        /// <summary>Gets or sets the live sort key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Key)));
            }
        } = key;

        /// <inheritdoc/>
        public void BeginEdit() { }

        /// <inheritdoc/>
        public void EndEdit() => EndCount++;

        /// <inheritdoc/>
        public void CancelEdit() { }

        /// <inheritdoc/>
        public override string ToString() => $"{Name}({Key})";
    }
}
