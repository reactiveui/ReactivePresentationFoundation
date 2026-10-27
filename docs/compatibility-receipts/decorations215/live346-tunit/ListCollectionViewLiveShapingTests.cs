// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks live-shaping behavior against native ListCollectionView observations.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveShapingTests
{
    /// <summary>Capabilities, defaults, null rejection, and change notifications match WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveShapingConfigurationHasWpfDefaultsAndNotifications()
    {
        var view = new ListCollectionView(new ArrayList());
        var live = (ICollectionViewLiveShaping)view;
        var initial = (live.CanChangeLiveSorting, live.CanChangeLiveFiltering, live.CanChangeLiveGrouping,
            live.IsLiveSorting, live.IsLiveFiltering, live.IsLiveGrouping);
        var sorting = live.LiveSortingProperties;
        var filtering = live.LiveFilteringProperties;
        var grouping = live.LiveGroupingProperties;
        var changes = new List<string?>();
        ((INotifyPropertyChanged)view).PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        var sortError = Capture(() => live.IsLiveSorting = null);
        var filterError = Capture(() => live.IsLiveFiltering = null);
        var groupError = Capture(() => live.IsLiveGrouping = null);
        live.IsLiveSorting = true;
        live.IsLiveSorting = true;
        live.IsLiveSorting = false;
        live.IsLiveFiltering = true;
        live.IsLiveFiltering = true;
        live.IsLiveFiltering = false;
        live.IsLiveGrouping = true;
        live.IsLiveGrouping = true;
        live.IsLiveGrouping = false;

        await Assert.That(initial).IsEqualTo((true, true, true, (bool?)false, (bool?)false, (bool?)false));
        await Assert.That((object)sorting).IsSameReferenceAs((object)live.LiveSortingProperties);
        await Assert.That(ReferenceEquals(sorting, filtering)).IsFalse();
        await Assert.That(ReferenceEquals(filtering, grouping)).IsFalse();
        await Assert.That(sorting.Count + filtering.Count + grouping.Count).IsEqualTo(0);
        await Assert.That(sortError).IsTypeOf<ArgumentNullException>();
        await Assert.That(filterError).IsTypeOf<ArgumentNullException>();
        await Assert.That(groupError).IsTypeOf<ArgumentNullException>();
        await Assert.That(string.Join(",", changes)).IsEqualTo("IsLiveSorting,IsLiveSorting,IsLiveFiltering,IsLiveFiltering,IsLiveGrouping,IsLiveGrouping");
    }

    /// <summary>Sorting is deferred and infers sort paths when no explicit path is supplied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSortingMovesChangedItemAfterDispatcherPump()
    {
        var first = new Row("a", 1);
        var second = new Row("b", 2);
        var third = new Row("c", 3);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, second, third });
        view.SortDescriptions.Add(new SortDescription(nameof(Row.Value), ListSortDirection.Ascending));
        ((ICollectionViewLiveShaping)view).IsLiveSorting = true;
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => events.Add($"{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}");
        first.Value = 4;
        var immediate = Names(view);
        var immediateEvents = events.Count;
        Pump();
        var pumped = Names(view);
        var publishedEvents = string.Join(",", events);

        await Assert.That(immediate).IsEqualTo("a,b,c");
        await Assert.That(immediateEvents).IsEqualTo(0);
        await Assert.That(pumped).IsEqualTo("b,c,a");
        await Assert.That(publishedEvents).IsEqualTo("Move:0>2");
    }

    /// <summary>An explicit unrelated sort path prevents a Value change from reshaping the view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSortingHonorsExplicitPropertyPaths()
    {
        var first = new Row("a", 1);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, new("b", 2) });
        view.SortDescriptions.Add(new SortDescription(nameof(Row.Value), ListSortDirection.Ascending));
        var live = (ICollectionViewLiveShaping)view;
        live.LiveSortingProperties.Add(nameof(Row.Name));
        live.IsLiveSorting = true;
        first.Value = 3;
        Pump();
        var names = Names(view);

        await Assert.That(names).IsEqualTo("a,b");
    }

    /// <summary>Filtering requires explicit paths and rechecks excluded items when they change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveFilteringRequiresExplicitPathsAndTracksExcludedItems()
    {
        var first = new Row("a", 1);
        var second = new Row("b", 3);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, second }) { Filter = item => ((Row)item).Value < 3 };
        var live = (ICollectionViewLiveShaping)view;
        live.IsLiveFiltering = true;
        first.Value = 4;
        Pump();
        var withoutPath = Names(view);
        live.LiveFilteringProperties.Add(nameof(Row.Value));
        second.Value = 0;
        var immediate = Names(view);
        Pump();
        var included = Names(view);
        first.Value = 5;
        Pump();
        var removed = Names(view);

        await Assert.That(withoutPath).IsEqualTo("a");
        await Assert.That(immediate).IsEqualTo(string.Empty);
        await Assert.That(included).IsEqualTo("b");
        await Assert.That(removed).IsEqualTo("b");
    }

    /// <summary>Grouping infers its property path and moves membership on the dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveGroupingUpdatesMembershipAfterDispatcherPump()
    {
        var first = new Row("a", 1);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, new("b", 2), new("c", 3) });
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Value)));
        ((ICollectionViewLiveShaping)view).IsLiveGrouping = true;
        first.Value = 4;
        var immediate = Groups(view);
        Pump();
        var pumped = Groups(view);

        await Assert.That(immediate).IsEqualTo("1:a;2:b;3:c");
        await Assert.That(pumped).IsEqualTo("4:a;2:b;3:c");
    }

    /// <summary>Both occurrences of a shared object participate in live sorting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSortingMovesEachDuplicateReference()
    {
        var shared = new Row("a", 1);
        var view = new ListCollectionView(new ObservableCollection<Row> { shared, shared, new("b", 2), new("c", 3) });
        view.SortDescriptions.Add(new SortDescription(nameof(Row.Value), ListSortDirection.Ascending));
        var live = (ICollectionViewLiveShaping)view;
        live.LiveSortingProperties.Add(nameof(Row.Value));
        live.IsLiveSorting = true;
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => events.Add($"{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}");
        shared.Value = 4;
        Pump();
        var names = Names(view);
        var publishedEvents = string.Join(",", events);

        await Assert.That(names).IsEqualTo("b,c,a,a");
        await Assert.That(publishedEvents).IsEqualTo("Move:0>3,Move:0>2");
    }

    /// <summary>A live sort must not apply an unrelated pending filter change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSortingDoesNotApplyDisabledLiveFiltering()
    {
        var first = new Dual("a", 1);
        var view = new ListCollectionView(new ObservableCollection<Dual> { first, new("b", 2), new("c", 3) })
        {
            Filter = static item => ((Dual)item).Visible,
        };
        view.SortDescriptions.Add(new SortDescription(nameof(Dual.Key), ListSortDirection.Ascending));
        ((ICollectionViewLiveShaping)view).IsLiveSorting = true;
        first.Visible = false;
        first.Key = 4;
        Pump();
        await Assert.That(string.Join(',', ((IEnumerable)view).Cast<Dual>().Select(static item => item.Id))).IsEqualTo("b,c,a");
    }

    /// <summary>A live filter must not apply an unrelated pending sort change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveFilteringDoesNotApplyDisabledLiveSorting()
    {
        var first = new Dual("a", 1);
        var second = new Dual("b", 2);
        var view = new ListCollectionView(new ObservableCollection<Dual> { first, second, new("c", 3) })
        {
            Filter = static item => ((Dual)item).Visible,
        };
        view.SortDescriptions.Add(new SortDescription(nameof(Dual.Key), ListSortDirection.Ascending));
        var live = (ICollectionViewLiveShaping)view;
        live.LiveFilteringProperties.Add(nameof(Dual.Visible));
        live.IsLiveFiltering = true;
        first.Key = 4;
        second.Visible = false;
        Pump();
        await Assert.That(string.Join(',', ((IEnumerable)view).Cast<Dual>().Select(static item => item.Id))).IsEqualTo("a,c");
    }

    private static string Names(IEnumerable view) => string.Join(",", view.Cast<Row>().Select(static row => row.Name));

    private static string Groups(ListCollectionView view) => string.Join(";", view.Groups.Cast<CollectionViewGroup>()
        .Select(static group => $"{group.Name}:{string.Join(',', group.Items.Cast<Row>().Select(static row => row.Name))}"));

    private static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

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

    private sealed class Dual(string id, int key) : INotifyPropertyChanged
    {
        private int _key = key;
        private bool _visible = true;
        public event PropertyChangedEventHandler? PropertyChanged;
        public string Id { get; } = id;
        public int Key
        {
            get => _key;
            set { _key = value; PropertyChanged?.Invoke(this, new(nameof(Key))); }
        }

        public bool Visible
        {
            get => _visible;
            set { _visible = value; PropertyChanged?.Invoke(this, new(nameof(Visible))); }
        }
    }

    private sealed class Row(string name, int value) : INotifyPropertyChanged
    {
        private int _value = value;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name { get; } = name;

        public int Value
        {
            get => _value;
            set
            {
                _value = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        }
    }
}
