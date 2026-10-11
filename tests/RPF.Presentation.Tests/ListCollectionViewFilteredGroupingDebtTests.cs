// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native live372 filtered edit transactions with queued live-group changes.</summary>
[NotInParallel]
public sealed class ListCollectionViewFilteredGroupingDebtTests
{
    /// <summary>The unrelated row's original rank.</summary>
    private const int UnrelatedRank = 2;

    /// <summary>The final source row's original rank.</summary>
    private const int LastRank = 3;

    /// <summary>The pending new row's original rank.</summary>
    private const int PendingRank = 4;

    /// <summary>The unrelated dirty row's new rank.</summary>
    private const int DirtyRank = -5;

    /// <summary>Checks the native commit and deferred publication for a rejected edit.</summary>
    /// <param name="scenario">The native configuration.</param>
    /// <param name="stages">The native stage snapshots.</param>
    /// <param name="events">The native event sequence.</param>
    /// <param name="callbacks">The native callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(
        "edit|accept=False|sort=False|ph=None|pump=False|live=True|hidden=False|",
        "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2|tx=False/True\nflat=c,b|groups=A:[c];B:[b]|count=2|current=b@1|tx=False/False\nflat=a,b,c|groups=D:[a];C:[b];A:[c]|count=3|current=b@3|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@0>@-1;P:Count;ROOT:Add:-1>0;GP:D:ItemCount;GI:D:Add:-1>0;V:Add:@-1>a@0;P:Count;ROOT:Add:-1>1;GP:C:ItemCount;GI:C:Add:-1>0;V:Add:@-1>b@1;P:Count;GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:3>-1;V:Remove:b@3>@-1;P:Count",
        "V:Remove:a@0>@-1|flat=c,b|groups=A:[c];B:[b]|count=2|current=b@1|tx=False/False\nV:Add:@-1>a@0|flat=a,c,b|groups=D:[a];A:[c];B:[b]|count=3|current=b@2|tx=False/False\nV:Add:@-1>b@1|flat=a,b,c,b|groups=D:[a];C:[b];A:[c];B:[b]|count=4|current=b@3|tx=False/False\nV:Remove:b@3>@-1|flat=a,b,c|groups=D:[a];C:[b];A:[c]|count=3|current=b@3|tx=False/False")]
    [Arguments(
        "edit|accept=False|sort=False|ph=AtBeginning|pump=False|live=True|hidden=False|",
        "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3|tx=False/True\nflat=PH,c,b|groups=PH;A:[c];B:[b]|count=3|current=b@2|tx=False/False\nflat=PH,a,b,c|groups=PH;D:[a];C:[b];A:[c]|count=4|current=b@4|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@1>@-1;P:Count;ROOT:Add:-1>1;GP:D:ItemCount;GI:D:Add:-1>0;V:Add:@-1>a@1;P:Count;ROOT:Add:-1>2;GP:C:ItemCount;GI:C:Add:-1>0;V:Add:@-1>b@2;P:Count;GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:4>-1;V:Remove:b@4>@-1;P:Count",
        "V:Remove:a@1>@-1|flat=PH,c,b|groups=PH;A:[c];B:[b]|count=3|current=b@2|tx=False/False\nV:Add:@-1>a@1|flat=PH,a,c,b|groups=PH;D:[a];A:[c];B:[b]|count=4|current=b@3|tx=False/False\nV:Add:@-1>b@2|flat=PH,a,b,c,b|groups=PH;D:[a];C:[b];A:[c];B:[b]|count=5|current=b@4|tx=False/False\nV:Remove:b@4>@-1|flat=PH,a,b,c|groups=PH;D:[a];C:[b];A:[c]|count=4|current=b@4|tx=False/False")]
    [Arguments(
        "edit|accept=False|sort=False|ph=AtEnd|pump=False|live=True|hidden=False|",
        "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2|tx=False/True\nflat=c,b,PH|groups=A:[c];B:[b];PH|count=3|current=b@1|tx=False/False\nflat=a,b,c,PH|groups=D:[a];C:[b];A:[c];PH|count=4|current=b@3|tx=False/False",
        "P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove;GP:A:ItemCount;GI:A:Remove:0>-1;V:Remove:a@0>@-1;P:Count;ROOT:Add:-1>0;GP:D:ItemCount;GI:D:Add:-1>0;V:Add:@-1>a@0;P:Count;ROOT:Add:-1>1;GP:C:ItemCount;GI:C:Add:-1>0;V:Add:@-1>b@1;P:Count;GP:B:ItemCount;GP:B:ItemCount;GI:B:Reset:-1>-1;ROOT:Remove:3>-1;V:Remove:b@3>@-1;P:Count",
        "V:Remove:a@0>@-1|flat=c,b,PH|groups=A:[c];B:[b];PH|count=3|current=b@1|tx=False/False\nV:Add:@-1>a@0|flat=a,c,b,PH|groups=D:[a];A:[c];B:[b];PH|count=4|current=b@2|tx=False/False\nV:Add:@-1>b@1|flat=a,b,c,b,PH|groups=D:[a];C:[b];A:[c];B:[b];PH|count=5|current=b@3|tx=False/False\nV:Remove:b@3>@-1|flat=a,b,c,PH|groups=D:[a];C:[b];A:[c];PH|count=4|current=b@3|tx=False/False")]
    public Task RejectedEditPublishesQueuedGroupingDebt(string scenario, string stages, string events, string callbacks) =>
        Verify(new(scenario), "edit|accept=False|sort=False|", stages, events, callbacks);

    /// <summary>Checks the native failure after a hidden row becomes accepted during an edit.</summary>
    /// <param name="sorted">Whether rank sorting is active.</param>
    /// <param name="position">The placeholder position.</param>
    /// <param name="pumpFirst">Whether queued grouping is processed before commit.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, NewItemPlaceholderPosition.None, false)]
    [Arguments(false, NewItemPlaceholderPosition.None, true)]
    [Arguments(false, NewItemPlaceholderPosition.AtBeginning, false)]
    [Arguments(false, NewItemPlaceholderPosition.AtBeginning, true)]
    [Arguments(false, NewItemPlaceholderPosition.AtEnd, false)]
    [Arguments(false, NewItemPlaceholderPosition.AtEnd, true)]
    [Arguments(true, NewItemPlaceholderPosition.None, false)]
    [Arguments(true, NewItemPlaceholderPosition.None, true)]
    [Arguments(true, NewItemPlaceholderPosition.AtBeginning, false)]
    [Arguments(true, NewItemPlaceholderPosition.AtBeginning, true)]
    [Arguments(true, NewItemPlaceholderPosition.AtEnd, false)]
    [Arguments(true, NewItemPlaceholderPosition.AtEnd, true)]
    public async Task HiddenEditAcceptedWithLiveGroupingThrows(bool sorted, NewItemPlaceholderPosition position, bool pumpFirst)
    {
        var first = new Row("a", "A", 1, false);
        var second = new Row("b", "B", UnrelatedRank);
        var filterCalls = new List<string>();
        var view = CreateView(first, second, filterCalls, sorted, position, true);
        var observer = new Observer(view);
        view.EditItem(first);
        first.Group = "D";
        first.Rank = 0;
        first.Accepted = true;
        second.Group = "C";
        second.Rank = DirtyRank;
        second.Accepted = false;
        if (pumpFirst)
        {
            Pump();
        }

        filterCalls.Clear();
        observer.Capturing = true;
        var error = CaptureCommitError(view);
        var snapshot = Snapshot(view);
        observer.Capturing = false;
        Pump();
        var placeholder = position == NewItemPlaceholderPosition.AtBeginning ? "PH;" : string.Empty;
        var suffix = position == NewItemPlaceholderPosition.AtEnd ? ";PH" : string.Empty;
        var flatPrefix = position == NewItemPlaceholderPosition.AtBeginning ? "PH," : string.Empty;
        var flatSuffix = position == NewItemPlaceholderPosition.AtEnd ? ",PH" : string.Empty;
        var offset = position == NewItemPlaceholderPosition.AtBeginning ? 1 : 0;
        var group = pumpFirst ? "C" : "B";
        await Assert.That(error).IsNotNull();
        await Assert.That(error!.ParamName).IsEqualTo("index");
        await Assert.That(error.ActualValue).IsEqualTo(-1);
        var count = position == NewItemPlaceholderPosition.None ? UnrelatedRank : LastRank;
        await Assert.That(snapshot).IsEqualTo(
            $"flat={flatPrefix}b,c{flatSuffix}|groups={placeholder}{group}:[b];A:[c]{suffix}|count={count}|current=b@{offset}|tx=False/False");
        await Assert.That(string.Join(";", observer.Events)).IsEqualTo("P:CurrentEditItem;P:IsEditingItem;P:CanCancelEdit;P:CanAddNew;P:CanAddNewItem;P:CanRemove");
        await Assert.That(string.Join(",", filterCalls)).IsEqualTo("a");
        await Assert.That(observer.Callbacks.Count).IsEqualTo(0);
    }

    /// <summary>Captures the native failure while preserving the state at the throw site.</summary>
    /// <param name="view">The view with an active edit.</param>
    /// <returns>The thrown exception, or null if commit succeeds.</returns>
    private static ArgumentOutOfRangeException? CaptureCommitError(ListCollectionView view)
    {
        try
        {
            view.CommitEdit();
            return null;
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return exception;
        }
    }

    /// <summary>Runs and checks the native observation contract.</summary>
    /// <param name="configuration">The native transaction configuration.</param>
    /// <param name="expectedPrefix">The required transaction identity prefix.</param>
    /// <param name="expectedStages">The native stage snapshots.</param>
    /// <param name="expectedEvents">The native notification timeline.</param>
    /// <param name="expectedCallbacks">The native collection callback snapshots.</param>
    /// <returns>The assertion task.</returns>
    private static async Task Verify(Configuration configuration, string expectedPrefix, string expectedStages, string expectedEvents, string expectedCallbacks)
    {
        await Assert.That(configuration.MatchesPrefix(expectedPrefix)).IsTrue();
        var first = new Row("a", "A", 1, !configuration.Hidden);
        var second = new Row("b", "B", UnrelatedRank);
        var pending = new Row("n", "A", PendingRank);
        var filterCalls = new List<string>();
        var view = CreateView(first, second, filterCalls, configuration.Sorted, configuration.Position, configuration.Live);
        var observer = new Observer(view);
        StartTransaction(view, first, second, pending, configuration);
        var stages = new List<string> { Snapshot(view) };
        if (configuration.PumpFirst)
        {
            Pump();
            stages.Add(Snapshot(view));
        }

        filterCalls.Clear();
        observer.Capturing = true;
        if (configuration.Adding)
        {
            view.CommitNew();
        }
        else
        {
            view.CommitEdit();
        }

        stages.Add(Snapshot(view));
        Pump();
        stages.Add(Snapshot(view));
        observer.Capturing = false;
        await Assert.That(string.Join("\n", stages)).IsEqualTo(expectedStages);
        await Assert.That(string.Join(";", observer.Events)).IsEqualTo(expectedEvents);
        await Assert.That(string.Join("\n", observer.Callbacks)).IsEqualTo(expectedCallbacks);
        await Assert.That(string.Join(",", filterCalls)).IsEqualTo(configuration.Adding ? "n" : "a");
        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(view.IsEditingItem).IsFalse();
    }

    /// <summary>Starts the selected transaction and changes the edited and unrelated rows.</summary>
    /// <param name="view">The observed view.</param>
    /// <param name="first">The editable source row.</param>
    /// <param name="second">The unrelated dirty row.</param>
    /// <param name="pending">The pending new row.</param>
    /// <param name="configuration">The transaction configuration.</param>
    private static void StartTransaction(ListCollectionView view, Row first, Row second, Row pending, Configuration configuration)
    {
        if (configuration.Adding)
        {
            _ = view.AddNewItem(pending);
        }
        else
        {
            view.EditItem(first);
        }

        var transactionRow = configuration.Adding ? pending : first;
        transactionRow.Group = "D";
        transactionRow.Rank = 0;
        transactionRow.Accepted = configuration.Accepted;
        second.Group = "C";
        second.Rank = DirtyRank;
        second.Accepted = false;
    }

    /// <summary>Creates the filtered native probe's source and disables live sorting and filtering.</summary>
    /// <param name="first">The transaction row.</param>
    /// <param name="second">The unrelated dirty row.</param>
    /// <param name="filterCalls">The predicate evaluation log.</param>
    /// <param name="sorted">Whether to sort by rank.</param>
    /// <param name="position">The placeholder position.</param>
    /// <param name="live">Whether to enable live grouping.</param>
    /// <returns>The configured grouped view.</returns>
    private static ListCollectionView CreateView(
        Row first,
        Row second,
        List<string> filterCalls,
        bool sorted,
        NewItemPlaceholderPosition position,
        bool live)
    {
        var view = new ListCollectionView(new ObservableCollection<Row> { first, second, new("c", "A", LastRank) });
        view.Filter = item =>
        {
            filterCalls.Add(Name(item));
            return ((Row)item).Accepted;
        };
        if (sorted)
        {
            view.SortDescriptions.Add(new(nameof(Row.Rank), ListSortDirection.Ascending));
        }

        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        view.LiveGroupingProperties.Add(nameof(Row.Group));
        view.IsLiveGrouping = live;
        view.IsLiveSorting = false;
        view.IsLiveFiltering = false;
        view.NewItemPlaceholderPosition = position;
        _ = view.MoveCurrentTo(second);
        return view;
    }

    /// <summary>Records flattened order, root appearances, count, currency and transaction state.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The matching native snapshot.</returns>
    private static string Snapshot(ListCollectionView view)
    {
        var flat = new List<string>();
        foreach (var item in view)
        {
            flat.Add(Name(item));
        }

        var groups = new List<string>();
        foreach (var item in view.Groups!)
        {
            if (item is CollectionViewGroup group)
            {
                var members = new List<string>();
                foreach (var member in group.Items)
                {
                    members.Add(Name(member));
                }

                groups.Add($"{group.Name}:[{string.Join(",", members)}]");
            }
            else
            {
                groups.Add(Name(item));
            }
        }

        return $"flat={string.Join(",", flat)}|groups={string.Join(";", groups)}|count={view.Count}|current={Name(view.CurrentItem)}@{view.CurrentPosition}|tx={view.IsAddingNew}/{view.IsEditingItem}";
    }

    /// <summary>Gets a stable identity for a row, placeholder or absent current item.</summary>
    /// <param name="item">The item to describe.</param>
    /// <returns>The native trace identity.</returns>
    private static string Name(object? item) =>
        ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "PH" : (item as Row)?.Name ?? "null";

    /// <summary>Drains deferred live grouping work.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Records narrow group and view publication, including callback-visible currency.</summary>
    private sealed class Observer
    {
        /// <summary>The observed view.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The group objects already subscribed.</summary>
        private readonly HashSet<CollectionViewGroup> _hooked = [];

        /// <summary>Initializes a new instance of the <see cref="Observer"/> class.</summary>
        /// <param name="view">The observed view.</param>
        public Observer(ListCollectionView view)
        {
            _view = view;
            HookGroups(view.Groups!);

            ((INotifyCollectionChanged)view.Groups).CollectionChanged += (_, args) =>
            {
                Log($"ROOT:{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}");
                if (args.NewItems is null)
                {
                    return;
                }

                HookGroups(args.NewItems);
            };
            ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
            {
                var description = $"V:{args.Action}:{Names(args.OldItems)}@{args.OldStartingIndex}>{Names(args.NewItems)}@{args.NewStartingIndex}";
                Log(description);
                if (!Capturing)
                {
                    return;
                }

                Callbacks.Add($"{description}|{Snapshot(_view)}");
            };
            view.CurrentChanging += (_, args) => Log($"CurrentChanging:{args.IsCancelable}");
            view.CurrentChanged += (_, _) => Log("CurrentChanged");
            ((INotifyPropertyChanged)view).PropertyChanged += (_, args) => Log($"P:{args.PropertyName}");
        }

        /// <summary>Gets or sets a value indicating whether commit and deferred callbacks are captured.</summary>
        public bool Capturing { get; set; }

        /// <summary>Gets the ordered event descriptions.</summary>
        public List<string> Events { get; } = [];

        /// <summary>Gets the collection callback snapshots.</summary>
        public List<string> Callbacks { get; } = [];

        /// <summary>Records identities in a collection notification.</summary>
        /// <param name="items">The notification's items.</param>
        /// <returns>The comma-separated identities or an empty string.</returns>
        private static string Names(System.Collections.IList? items)
        {
            if (items is null)
            {
                return string.Empty;
            }

            var names = new List<string>();
            foreach (var item in items)
            {
                names.Add(Name(item));
            }

            return string.Join(",", names);
        }

        /// <summary>Subscribes all group objects in a root collection.</summary>
        /// <param name="items">The root collection or newly published items.</param>
        private void HookGroups(System.Collections.IEnumerable items)
        {
            foreach (var item in items)
            {
                if (item is CollectionViewGroup group)
                {
                    Hook(group);
                }
            }
        }

        /// <summary>Subscribes a group before its first leaf appearance is published.</summary>
        /// <param name="group">The group to observe.</param>
        private void Hook(CollectionViewGroup group)
        {
            if (!_hooked.Add(group))
            {
                return;
            }

            ((INotifyPropertyChanged)group).PropertyChanged += (_, args) => Log($"GP:{group.Name}:{args.PropertyName}");
            ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, args) =>
                Log($"GI:{group.Name}:{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}");
        }

        /// <summary>Records one notification while capturing.</summary>
        /// <param name="description">The native notification description.</param>
        private void Log(string description)
        {
            if (!Capturing)
            {
                return;
            }

            Events.Add(description);
        }
    }

    /// <summary>Reads the native case identity without deriving expected observations.</summary>
    /// <param name="scenario">The serialized native case identity.</param>
    private sealed class Configuration(string scenario)
    {
        /// <summary>Gets a value indicating whether the transaction adds a row.</summary>
        public bool Adding => scenario.StartsWith("new|", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether the transaction passes the filter.</summary>
        public bool Accepted => scenario.Contains("|accept=True|", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether sorting is enabled.</summary>
        public bool Sorted => scenario.Contains("|sort=True|", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether to dispatch before commit.</summary>
        public bool PumpFirst => scenario.Contains("|pump=True|", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether live grouping is enabled.</summary>
        public bool Live => scenario.Contains("|live=True|", StringComparison.Ordinal);

        /// <summary>Gets a value indicating whether the edited row initially fails the filter.</summary>
        public bool Hidden => scenario.Contains("|hidden=True|", StringComparison.Ordinal);

        /// <summary>Gets the placeholder position.</summary>
        public NewItemPlaceholderPosition Position
        {
            get
            {
                if (scenario.Contains("|ph=AtBeginning|", StringComparison.Ordinal))
                {
                    return NewItemPlaceholderPosition.AtBeginning;
                }

                return scenario.Contains("|ph=AtEnd|", StringComparison.Ordinal)
                    ? NewItemPlaceholderPosition.AtEnd
                    : NewItemPlaceholderPosition.None;
            }
        }

        /// <summary>Checks the transaction cohort identity.</summary>
        /// <param name="prefix">The required native identity prefix.</param>
        /// <returns>Whether this native configuration belongs to the expected cohort.</returns>
        public bool MatchesPrefix(string prefix) => scenario.StartsWith(prefix, StringComparison.Ordinal);
    }

    /// <summary>An observable editable row matching the native receipt fixture.</summary>
    /// <param name="name">The stable row identity.</param>
    /// <param name="group">The initial group.</param>
    /// <param name="rank">The initial rank.</param>
    /// <param name="accepted">Whether the predicate initially accepts the row.</param>
    private sealed class Row(string name, string group, int rank, bool accepted = true) : INotifyPropertyChanged, IEditableObject
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable row identity.</summary>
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

        /// <summary>Gets or sets the sort key.</summary>
        public int Rank
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Rank)));
            }
        } = rank;

        /// <summary>Gets or sets a value indicating whether the filter accepts the row.</summary>
        public bool Accepted
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Accepted)));
            }
        } = accepted;

        /// <inheritdoc />
        public void BeginEdit()
        {
        }

        /// <inheritdoc />
        public void EndEdit()
        {
        }

        /// <inheritdoc />
        public void CancelEdit()
        {
        }
    }
}
