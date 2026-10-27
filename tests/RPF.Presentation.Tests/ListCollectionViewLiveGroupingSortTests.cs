// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks grouped live sorting against the native WPF live356 traces.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveGroupingSortTests
{
    /// <summary>The second row's initial sort key.</summary>
    private const int SecondKey = 2;

    /// <summary>The third row's initial sort key.</summary>
    private const int ThirdKey = 3;

    /// <summary>The fourth row's initial sort key.</summary>
    private const int FourthKey = 4;

    /// <summary>The sort key that moves the first row.</summary>
    private const int MovedKey = 5;

    /// <summary>The scenario with the second row as the current item.</summary>
    private const string CurrentOtherScenario = "current-other";

    /// <summary>Checks deferred movement, callback state, and retained currency.</summary>
    /// <param name="scenario">The native probe scenario.</param>
    /// <param name="initial">Initial group membership.</param>
    /// <param name="expected">Final group membership.</param>
    /// <param name="expectedEvents">Ordered group and view callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("same-leaf", "A:a,b;B:c,d", "A:b,a;B:c,d", "GroupA:Move:0>1:b,a,c,d:0:a|View:Move:0>1:b,a,c,d:0:a")]
    [Arguments("cross-leaf", "A:a;B:b,c,d", "A:a;B:b,c,d", "")]
    [Arguments(CurrentOtherScenario, "A:a,b;B:c,d", "A:b,a;B:c,d", "GroupA:Move:0>1:b,a,c,d:1:b|View:Move:0>1:b,a,c,d:1:b")]
    [Arguments("duplicate", "A:a,a,b;B:c,d", "A:b,a,a;B:c,d", "GroupA:Move:0>2:a,b,a,c,d:0:a|View:Move:0>2:a,b,a,c,d:0:a|GroupA:Move:0>1:b,a,a,c,d:0:a|View:Move:0>1:b,a,a,c,d:0:a")]
    [Arguments("multi", "A:a,b;B:a,b,c,d", "A:b,a;B:b,c,d,a", "GroupA:Move:0>1:b,a,a,b,c,d:0:a|View:Move:0>1:b,a,a,b,c,d:0:a|GroupB:Move:0>3:b,a,b,c,d,a:0:a|View:Move:2>5:b,a,b,c,d,a:0:a")]
    [Arguments("retained", "A:a,b;B:c,d", "A:b,a;B:c,d", "GroupA:Move:0>1:b,a,c,d:0:a|View:Move:0>1:b,a,c,d:0:a")]
    [Arguments("two-sort", "A:a,b;B:c,d", "A:b,a;B:c,d", "GroupA:Move:0>1:b,a,c,d:0:a|View:Move:0>1:b,a,c,d:0:a")]
    [Arguments("filter", "A:a,b;B:c", "A:b,a;B:c", "GroupA:Move:0>1:b,a,c:0:a|View:Move:0>1:b,a,c:0:a")]
    public async Task GroupedLiveSortingMatchesNativeCallbacks(string scenario, string initial, string expected, string expectedEvents)
    {
        var (view, a, b) = CreateView(scenario);
        _ = view.MoveCurrentTo(scenario == CurrentOtherScenario ? b : a);
        var events = new List<string>();
        foreach (object entry in view.Groups)
        {
            var group = (CollectionViewGroup)entry;
            ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, e) =>
                events.Add(Describe($"Group{group.Name}", e, view));
        }

        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => events.Add(Describe("View", e, view));
        view.CurrentChanging += (_, _) => events.Add("CurrentChanging");
        view.CurrentChanged += (_, _) => events.Add("CurrentChanged");
        ((INotifyPropertyChanged)view).PropertyChanged += (_, e) => events.Add($"Property:{e.PropertyName}");

        if (scenario == "retained")
        {
            a.Group = "B";
        }

        a.Key = scenario == "two-sort" ? SecondKey : MovedKey;
        var immediate = Groups(view);
        var immediateEventCount = events.Count;
        Pump();

        await Assert.That(immediate).IsEqualTo(initial);
        await Assert.That(immediateEventCount).IsEqualTo(0);
        await Assert.That(Groups(view)).IsEqualTo(expected);
        await Assert.That(string.Join('|', events)).IsEqualTo(expectedEvents);
        await Assert.That(view.CurrentPosition).IsEqualTo(scenario == CurrentOtherScenario ? 1 : 0);
        await Assert.That(view.CurrentItem).IsSameReferenceAs(scenario == CurrentOtherScenario ? b : a);
    }

    /// <summary>Checks flat move indices with a leading placeholder and an active new item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GroupedLiveSortIncludesPlaceholderAndNewItemInViewIndices()
    {
        var a = new Row("a", 1, "A", 0);
        var pending = new Row("n", FourthKey, "A", 0);
        var view = new ListCollectionView(new ObservableCollection<Row>
        {
            a, new("b", SecondKey, "A", 0), new("c", ThirdKey, "B", 0),
        });
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        ((ICollectionViewLiveShaping)view).IsLiveSorting = true;
        view.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtBeginning;
        _ = view.AddNewItem(pending);
        var events = new List<string>();
        foreach (var entry in view.Groups)
        {
            if (entry is CollectionViewGroup group)
            {
                ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, e) => events.Add(Describe($"Group{group.Name}", e, view));
            }
        }

        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => events.Add(Describe("View", e, view));
        a.Key = MovedKey;
        var immediate = Names(view);
        Pump();

        await Assert.That(immediate).IsEqualTo("placeholder,n,a,b,c");
        await Assert.That(Names(view)).IsEqualTo("placeholder,n,b,a,c");
        await Assert.That(string.Join('|', events)).IsEqualTo("GroupA:Move:0>1:placeholder,n,b,a,c:1:n|View:Move:2>3:placeholder,n,b,a,c:1:n");
        await Assert.That(view.CurrentPosition).IsEqualTo(1);
        await Assert.That(view.CurrentItem).IsSameReferenceAs(pending);
        await Assert.That(view.IsAddingNew).IsTrue();
    }

    /// <summary>Creates the rows and view for a native probe scenario.</summary>
    /// <param name="scenario">The native probe scenario.</param>
    /// <returns>The configured view and its first two rows.</returns>
    private static (ListCollectionView View, Row A, Row B) CreateView(string scenario)
    {
        var a = new Row("a", 1, "A", SecondKey);
        var b = new Row("b", SecondKey, scenario == "cross-leaf" ? "B" : "A", 1);
        var c = new Row("c", ThirdKey, "B", 0);
        var d = new Row("d", FourthKey, "B", 0);
        if (scenario == "multi")
        {
            a.Group = new[] { "A", "B" };
            b.Group = new[] { "A", "B" };
        }

        var source = new ObservableCollection<Row> { a, b, c, d };
        if (scenario == "duplicate")
        {
            source.Insert(1, a);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        if (scenario == "two-sort")
        {
            view.SortDescriptions.Add(new(nameof(Row.Secondary), ListSortDirection.Ascending));
        }

        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        ((ICollectionViewLiveShaping)view).IsLiveSorting = true;
        if (scenario == "filter")
        {
            view.Filter = static item => ((Row)item).Key < FourthKey;
            ((ICollectionViewLiveShaping)view).IsLiveFiltering = false;
        }

        return (view, a, b);
    }

    /// <summary>Formats a notification and the view state visible inside its callback.</summary>
    /// <param name="source">The notification source.</param>
    /// <param name="e">The collection change.</param>
    /// <param name="view">The grouped view.</param>
    /// <returns>The callback snapshot.</returns>
    private static string Describe(string source, NotifyCollectionChangedEventArgs e, ListCollectionView view) =>
        $"{source}:{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}:{Names(view)}:{view.CurrentPosition}:{((Row)view.CurrentItem).Id}";

    /// <summary>Formats group membership in display order.</summary>
    /// <param name="view">The grouped view.</param>
    /// <returns>The group snapshot.</returns>
    private static string Groups(ListCollectionView view)
    {
        var groups = new List<string>();
        foreach (object entry in view.Groups)
        {
            var group = (CollectionViewGroup)entry;
            groups.Add($"{group.Name}:{Names(group.Items)}");
        }

        return string.Join(';', groups);
    }

    /// <summary>Formats item identities in enumeration order.</summary>
    /// <param name="items">The items to enumerate.</param>
    /// <returns>The item identifiers.</returns>
    private static string Names(IEnumerable items)
    {
        var names = new List<string>();
        foreach (var item in items)
        {
            names.Add(ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "placeholder" : ((Row)item).Id);
        }

        return string.Join(',', names);
    }

    /// <summary>Processes pending live-shaping work.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>A row with an observable sort key and independently retained group membership.</summary>
    /// <param name="id">The stable identifier.</param>
    /// <param name="key">The initial primary sort key.</param>
    /// <param name="group">The initial group name or names.</param>
    /// <param name="secondary">The secondary sort key.</param>
    private sealed class Row(string id, int key, object group, int secondary) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable identifier.</summary>
        public string Id { get; } = id;

        /// <summary>Gets or sets the group name or names.</summary>
        public object Group { get; set; } = group;

        /// <summary>Gets the secondary sort key.</summary>
        public int Secondary { get; } = secondary;

        /// <summary>Gets or sets the observable primary sort key.</summary>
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
