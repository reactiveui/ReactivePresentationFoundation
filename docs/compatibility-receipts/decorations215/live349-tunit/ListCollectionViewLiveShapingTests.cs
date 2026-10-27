// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks live-shaping behavior against native ListCollectionView observations.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveShapingTests
{
    /// <summary>The second sample value.</summary>
    private const int SecondValue = 2;

    /// <summary>The third sample value and filtering threshold.</summary>
    private const int ThirdValue = 3;

    /// <summary>The first updated sample value.</summary>
    private const int UpdatedValue = 4;

    /// <summary>The second updated sample value.</summary>
    private const int LaterValue = 5;

    /// <summary>Capabilities, defaults, null rejection, and change notifications match WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveShapingConfigurationHasWpfDefaultsAndNotifications()
    {
        var view = new ListCollectionView(new ArrayList());
        var live = view;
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
        var second = new Row("b", SecondValue);
        var third = new Row("c", ThirdValue);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, second, third });
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        ((ICollectionViewLiveShaping)view).IsLiveSorting = true;
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => events.Add($"{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}");
        first.Value = UpdatedValue;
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
        var view = new ListCollectionView(new ObservableCollection<Row> { first, new("b", SecondValue) });
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        var live = view;
        live.LiveSortingProperties.Add(nameof(Row.Name));
        live.IsLiveSorting = true;
        first.Value = ThirdValue;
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
        var second = new Row("b", ThirdValue);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, second }) { Filter = static item => ((Row)item).Value < ThirdValue };
        var live = view;
        live.IsLiveFiltering = true;
        first.Value = UpdatedValue;
        Pump();
        var withoutPath = Names(view);
        live.LiveFilteringProperties.Add(nameof(Row.Value));
        second.Value = 0;
        var immediate = Names(view);
        Pump();
        var included = Names(view);
        first.Value = LaterValue;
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
        var view = new ListCollectionView(new ObservableCollection<Row> { first, new("b", SecondValue), new("c", ThirdValue) });
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Value)));
        ((ICollectionViewLiveShaping)view).IsLiveGrouping = true;
        first.Value = UpdatedValue;
        var immediate = Groups(view);
        Pump();
        var pumped = Groups(view);

        await Assert.That(immediate).IsEqualTo("1:a;2:b;3:c");
        await Assert.That(pumped).IsEqualTo("4:a;2:b;3:c");
    }

    /// <summary>New groups from one multi-membership item follow the returned name order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveGroupingPreservesNewMembershipOrder()
    {
        var row = new MultiRow();
        var view = new ListCollectionView(new ObservableCollection<MultiRow> { row });
        view.GroupDescriptions.Add(new MultiGroup());
        var live = (ICollectionViewLiveShaping)view;
        live.LiveGroupingProperties.Add(nameof(MultiRow.Names));
        live.IsLiveGrouping = true;
        row.SetNames("A", "B");
        Pump();
        var groups = new List<string>();
        foreach (CollectionViewGroup group in view.Groups)
        {
            groups.Add((string)group.Name);
        }

        await Assert.That(string.Join(',', groups)).IsEqualTo("A,B");
    }

    /// <summary>Both occurrences of a shared object participate in live sorting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSortingMovesEachDuplicateReference()
    {
        var shared = new Row("a", 1);
        var view = new ListCollectionView(new ObservableCollection<Row> { shared, shared, new("b", SecondValue), new("c", ThirdValue) });
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        var live = view;
        live.LiveSortingProperties.Add(nameof(Row.Value));
        live.IsLiveSorting = true;
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => events.Add($"{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}");
        shared.Value = UpdatedValue;
        Pump();
        var names = Names(view);
        var publishedEvents = string.Join(",", events);

        await Assert.That(names).IsEqualTo("b,c,a,a");
        await Assert.That(publishedEvents).IsEqualTo("Move:0>3,Move:0>2");
    }

    /// <summary>Same-value notifications preserve the order of equal sorting keys.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSortingKeepsEqualItemsInPlaceAfterSameValueNotification()
    {
        var first = new Row("a", 1);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, new("b", 1), new("c", SecondValue) });
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        ((ICollectionViewLiveShaping)view).IsLiveSorting = true;
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => events.Add(e.Action.ToString());
        first.Value = 1;
        Pump();

        await Assert.That(Names(view)).IsEqualTo("a,b,c");
        await Assert.That(events.Count).IsEqualTo(0);
    }

    /// <summary>A changed item crossing another key enters an equal-key block as native WPF does.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSortingMovesIntoEqualKeyBlock()
    {
        var moving = new Row("x", 1);
        var view = new ListCollectionView(new ObservableCollection<Row>
        {
            moving, new("a", ThirdValue), new("m", SecondValue), new("b", ThirdValue), new("c", ThirdValue),
        });
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        ((ICollectionViewLiveShaping)view).IsLiveSorting = true;
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => events.Add($"{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}");
        moving.Value = ThirdValue;
        Pump();

        await Assert.That(Names(view)).IsEqualTo("m,x,a,b,c");
        await Assert.That(string.Join(',', events)).IsEqualTo("Move:0>1");
    }

    /// <summary>A live sort must not apply an unrelated pending filter change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveSortingDoesNotApplyDisabledLiveFiltering()
    {
        var first = new Dual("a", 1);
        var view = new ListCollectionView(new ObservableCollection<Dual> { first, new("b", SecondValue), new("c", ThirdValue) })
        {
            Filter = static item => ((Dual)item).Visible,
        };
        view.SortDescriptions.Add(new(nameof(Dual.Key), ListSortDirection.Ascending));
        ((ICollectionViewLiveShaping)view).IsLiveSorting = true;
        first.Visible = false;
        first.Key = UpdatedValue;
        Pump();
        await Assert.That(Ids(view)).IsEqualTo("b,c,a");
    }

    /// <summary>A live filter must not apply an unrelated pending sort change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveFilteringDoesNotApplyDisabledLiveSorting()
    {
        var first = new Dual("a", 1);
        var second = new Dual("b", SecondValue);
        var view = new ListCollectionView(new ObservableCollection<Dual> { first, second, new("c", ThirdValue) })
        {
            Filter = static item => ((Dual)item).Visible,
        };
        view.SortDescriptions.Add(new(nameof(Dual.Key), ListSortDirection.Ascending));
        var live = view;
        live.LiveFilteringProperties.Add(nameof(Dual.Visible));
        live.IsLiveFiltering = true;
        first.Key = UpdatedValue;
        second.Visible = false;
        Pump();
        await Assert.That(Ids(view)).IsEqualTo("a,c");
    }

    /// <summary>Formats row names in view order.</summary>
    /// <param name="view">The view to enumerate.</param>
    /// <returns>The comma-separated names.</returns>
    private static string Names(IEnumerable view)
    {
        var names = new List<string>();
        foreach (Row row in view)
        {
            names.Add(row.Name);
        }

        return string.Join(",", names);
    }

    /// <summary>Formats dual-row identifiers in view order.</summary>
    /// <param name="view">The view to enumerate.</param>
    /// <returns>The comma-separated identifiers.</returns>
    private static string Ids(IEnumerable view)
    {
        var ids = new List<string>();
        foreach (Dual item in view)
        {
            ids.Add(item.Id);
        }

        return string.Join(',', ids);
    }

    /// <summary>Formats groups and their member names in view order.</summary>
    /// <param name="view">The grouped view.</param>
    /// <returns>The semicolon-separated groups.</returns>
    private static string Groups(ListCollectionView view)
    {
        var groups = new List<string>();
        foreach (var entry in view.Groups)
        {
            var group = (CollectionViewGroup)entry;
            groups.Add($"{group.Name}:{Names(group.Items)}");
        }

        return string.Join(";", groups);
    }

    /// <summary>Processes pending dispatcher work.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Captures an exception raised by an action.</summary>
    /// <param name="action">The action to execute.</param>
    /// <returns>The thrown exception, or null.</returns>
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

    /// <summary>A row that can belong to multiple groups.</summary>
    private sealed class MultiRow : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the current group names.</summary>
        public string[] Names { get; private set; } = ["old"];

        /// <summary>Replaces the group names and notifies live shaping.</summary>
        /// <param name="names">The new names.</param>
        public void SetNames(params string[] names)
        {
            Names = names;
            PropertyChanged?.Invoke(this, new(nameof(Names)));
        }
    }

    /// <summary>Groups an item once for each name it supplies.</summary>
    private sealed class MultiGroup : GroupDescription
    {
        /// <inheritdoc />
        public override object GroupNameFromItem(object item, int level, CultureInfo culture) => ((MultiRow)item).Names;
    }

    /// <summary>A row with independent sorting and filtering properties.</summary>
    /// <param name="id">The row identifier.</param>
    /// <param name="key">The initial sorting key.</param>
    private sealed class Dual(string id, int key) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the row identifier.</summary>
        public string Id { get; } = id;

        /// <summary>Gets or sets the sorting key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Key)));
            }
        } = key;

        /// <summary>Gets or sets whether the row is visible.</summary>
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

    /// <summary>A row with a name and observable value.</summary>
    /// <param name="name">The row name.</param>
    /// <param name="value">The initial value.</param>
    private sealed class Row(string name, int value) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the row name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the observable value.</summary>
        public int Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        } = value;
    }
}
