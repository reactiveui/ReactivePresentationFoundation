// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Text;

namespace RPF.Presentation.Tests;

/// <summary>Native live347 callback states, including transient duplicate appearances.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveGroupingCallbackTests
{
    /// <summary>The existing destination group key.</summary>
    private const int ExistingGroupKey = 2;

    /// <summary>The initial projected item count.</summary>
    private const int InitialCount = 3;

    /// <summary>The new destination group key.</summary>
    private const int NewGroupKey = 4;

    /// <summary>The transient count containing both appearances.</summary>
    private const int DuplicateCount = 4;

    /// <summary>The current position after the temporary addition.</summary>
    private const int ShiftedCurrentPosition = 2;

    /// <summary>The marker for an intermediate invalid indexed read.</summary>
    private const string OutOfRange = "out-of-range";

    /// <summary>Regrouping publishes each intermediate count, index and currency state.</summary>
    /// <param name="destination">The destination group key.</param>
    /// <param name="otherCurrent">Whether the unchanged second row is current.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(4, false)]
    [Arguments(4, true)]
    [Arguments(2, false)]
    [Arguments(2, true)]
    public async Task RegroupingCallbacksMatchNativeStates(int destination, bool otherCurrent)
    {
        var first = new Row("a", 1);
        var second = new Row("b", ExistingGroupKey);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, second, new("c", InitialCount) });
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Key)));
        ((ICollectionViewLiveShaping)view).IsLiveGrouping = true;
        _ = view.MoveCurrentTo(otherCurrent ? second : first);
        var trace = new List<string>();
        WatchCallbacks(view, trace);
        first.Key = destination;
        var immediate = string.Join("\n", trace);
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);

        var expected = CreateExpectedTrace(destination, otherCurrent);
        var position = otherCurrent ? 1 : 0;

        await Assert.That(immediate).IsEqualTo(string.Empty);
        await Assert.That(string.Join("\n", trace)).IsEqualTo(string.Join("\n", expected));
        await Assert.That(view.Count).IsEqualTo(InitialCount);
        await Assert.That(view.CurrentPosition).IsEqualTo(position);
        await Assert.That(view.CurrentItem).IsSameReferenceAs(otherCurrent ? second : first);
    }

    /// <summary>Records hierarchy, view and currency callbacks.</summary>
    /// <param name="view">The grouped view.</param>
    /// <param name="trace">The callback state log.</param>
    private static void WatchCallbacks(ListCollectionView view, List<string> trace)
    {
        var watched = new HashSet<CollectionViewGroup>();

        void Record(string label) => RecordState(view, trace, label);

        void Watch(CollectionViewGroup group)
        {
            if (!watched.Add(group))
            {
                return;
            }

            ((INotifyPropertyChanged)group).PropertyChanged += (_, e) => Record($"g{group.Name}.{e.PropertyName}");
            ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, e) => Record($"g{group.Name}.{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}");
        }

        foreach (var item in view.Groups!)
        {
            Watch((CollectionViewGroup)item);
        }

        ((INotifyCollectionChanged)view.Groups!).CollectionChanged += (_, e) =>
        {
            if (e.NewItems is not null)
            {
                foreach (var item in e.NewItems)
                {
                    Watch((CollectionViewGroup)item);
                }
            }

            Record($"groups.{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}");
        };
        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => Record($"view.{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}");
        ((INotifyPropertyChanged)view).PropertyChanged += (_, e) => Record($"view.{e.PropertyName}");
        view.CurrentChanging += (_, _) => Record("CurrentChanging");
        view.CurrentChanged += (_, _) => Record("CurrentChanged");
    }

    /// <summary>Records the state visible from one callback.</summary>
    /// <param name="view">The grouped view.</param>
    /// <param name="trace">The callback state log.</param>
    /// <param name="label">The callback label.</param>
    private static void RecordState(ListCollectionView view, List<string> trace, string label)
    {
        var indexed = ReadIndexedNames(view);
        var enumerated = new StringBuilder();
        foreach (var item in view)
        {
            _ = enumerated.Append(((Row)item).Name);
        }

        trace.Add($"{label}|{view.Count}|{view.CurrentPosition}|{((Row)view.CurrentItem!).Name}|{indexed}|{enumerated}");
    }

    /// <summary>Reads indexed item names, recording transient invalid access.</summary>
    /// <param name="view">The grouped view.</param>
    /// <returns>The indexed names or an out-of-range marker.</returns>
    private static string ReadIndexedNames(ListCollectionView view)
    {
        var indexed = new StringBuilder();
        try
        {
            for (var index = 0; index < view.Count; index++)
            {
                _ = indexed.Append(((Row)view.GetItemAt(index)).Name);
            }
        }
        catch (ArgumentOutOfRangeException)
        {
            return OutOfRange;
        }

        return indexed.ToString();
    }

    /// <summary>Creates the native trace for one destination and current item.</summary>
    /// <param name="destination">The destination group key.</param>
    /// <param name="otherCurrent">Whether the unchanged item is current.</param>
    /// <returns>The expected callback state log.</returns>
    private static List<string> CreateExpectedTrace(int destination, bool otherCurrent)
    {
        var expected = new List<string>();
        var position = otherCurrent ? 1 : 0;
        var current = otherCurrent ? "b" : "a";
        void Expect(string label, int count, int at, string indexed, string enumerated) =>
            expected.Add($"{label}|{count}|{at}|{current}|{indexed}|{enumerated}");
        if (destination == NewGroupKey)
        {
            Expect("groups.Add:-1>1", InitialCount, position, "abc", "abc");
        }

        Expect($"g{destination}.ItemCount", InitialCount, position, OutOfRange, "abc");
        Expect($"g{destination}.Add:-1>0", DuplicateCount, position, "aabc", "aabc");
        position = otherCurrent ? ShiftedCurrentPosition : 0;
        Expect("view.Add:-1>1", DuplicateCount, position, "aabc", "aabc");
        Expect("view.Count", DuplicateCount, position, "aabc", "aabc");
        Expect("g1.ItemCount", DuplicateCount, position, OutOfRange, "aabc");
        Expect("g1.ItemCount", InitialCount, position, "abc", "aabc");
        Expect("g1.Reset:-1>-1", InitialCount, position, "abc", "abc");
        Expect("groups.Remove:0>-1", InitialCount, position, "abc", "abc");
        position = otherCurrent ? 1 : 0;
        Expect("view.Remove:0>-1", InitialCount, position, "abc", "abc");
        Expect("view.Count", InitialCount, position, "abc", "abc");

        return expected;
    }

    /// <summary>An observable group key with stable display identity.</summary>
    /// <param name="name">The identity used in callback snapshots.</param>
    /// <param name="key">The initial group key.</param>
    private sealed class Row(string name, int key) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the observable key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Key)));
            }
        } = key;
    }
}
