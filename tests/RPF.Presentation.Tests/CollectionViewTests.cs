// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies concrete collection-view projection, currency and configuration contracts.</summary>
[NotInParallel]
public sealed class CollectionViewTests
{
    /// <summary>Represents the first recurring test item name.</summary>
    private const string FirstName = "first";

    /// <summary>Represents the second recurring test item name.</summary>
    private const string SecondName = "second";

    /// <summary>Represents the third recurring test item name.</summary>
    private const string ThirdName = "third";

    /// <summary>Represents a two-item count, rank, or zero-based third position.</summary>
    private const int Two = 2;

    /// <summary>Represents a three-item count or third rank.</summary>
    private const int Three = 3;

    /// <summary>Filtering and multi-column sorting retain source order for equal keys.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListCollectionViewFiltersAndSortsStably()
    {
        var source = new ObservableCollection<Row>
        {
            new(SecondName, "A", Two),
            new(FirstName, "A", 1),
            new(ThirdName, "A", Two),
            new("excluded", "B", 0),
        };
        var view = new ListCollectionView(source)
        {
            Filter = static item => ((Row)item).Group == "A",
        };
        view.SortDescriptions.Add(new(nameof(Row.Rank), ListSortDirection.Ascending));

        var names = new List<string>();
        foreach (Row row in view)
        {
            names.Add(row.Name);
        }

        await Assert.That(string.Join(",", names)).IsEqualTo("first,second,third");
        await Assert.That(view.CanFilter).IsTrue();
        await Assert.That(view.CanSort).IsTrue();
        await Assert.That(view.CanGroup).IsTrue();
        await Assert.That(view.Groups).IsNull();
    }

    /// <summary>A custom comparer replaces declarative sorting and remains stable for comparer ties.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomSortReplacesSortDescriptions()
    {
        var source = new ObservableCollection<Row>
        {
            new(FirstName, "A", 1),
            new("longest", "A", Two),
            new(ThirdName, "A", Three),
        };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Rank), ListSortDirection.Descending));

        view.CustomSort = new RowNameLengthComparer();

        await Assert.That(view.SortDescriptions.Count).IsEqualTo(0);
        var names = new List<string>();
        foreach (Row row in view)
        {
            names.Add(row.Name);
        }

        await Assert.That(string.Join(",", names)).IsEqualTo("first,third,longest");
    }

    /// <summary>Source mutations project as the matching collection actions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceMutationsRemainObservableThroughProjection()
    {
        var first = new Row(FirstName, "A", 1);
        var second = new Row(SecondName, "A", Two);
        var source = new ObservableCollection<Row> { first, second };
        var view = new ListCollectionView(source);
        var actions = new List<NotifyCollectionChangedAction>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => actions.Add(args.Action);

        source.Add(new(ThirdName, "A", Three));
        source[1] = new("replacement", "A", Two);
        source.Move(Two, 0);
        source.RemoveAt(1);
        source.Clear();

        await Assert.That(string.Join(",", actions)).IsEqualTo("Add,Replace,Move,Remove,Reset");
        await Assert.That(view.IsEmpty).IsTrue();
        await Assert.That(view.IsCurrentBeforeFirst).IsTrue();
        await Assert.That(view.IsCurrentAfterLast).IsTrue();
    }

    /// <summary>Occurrence identities keep currency on the selected duplicate when an earlier duplicate is removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateOccurrencesPreserveCurrentIdentity()
    {
        var duplicate = new Row("duplicate", "A", 1);
        var source = new ObservableCollection<Row> { duplicate, new("middle", "A", Two), duplicate };
        var view = new ListCollectionView(source);
        _ = view.MoveCurrentToPosition(Two);

        source.RemoveAt(0);

        await Assert.That(view.CurrentItem).IsSameReferenceAs(duplicate);
        await Assert.That(view.CurrentPosition).IsEqualTo(1);
        await Assert.That(view.Count).IsEqualTo(Two);
    }

    /// <summary>Cancellation returns retained in-view currency; sentinel navigation returns false, as in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurrencyNavigationCanBeCanceledAndUsesSentinelPositions()
    {
        var view = new ListCollectionView(new ArrayList { FirstName, SecondName });
        var cancel = true;
        view.CurrentChanging += (_, args) => args.Cancel = cancel;

        var remainedInView = view.MoveCurrentToNext();
        var retainedItem = view.CurrentItem;
        var retainedPosition = view.CurrentPosition;
        cancel = false;
        var movedAfterLast = view.MoveCurrentToPosition(view.Count);
        var movedBeforeFirst = view.MoveCurrentToPosition(-1);

        await Assert.That(remainedInView).IsTrue();
        await Assert.That(retainedItem).IsEqualTo(FirstName);
        await Assert.That(retainedPosition).IsEqualTo(0);
        await Assert.That(movedAfterLast).IsFalse();
        await Assert.That(movedBeforeFirst).IsFalse();
        await Assert.That(view.CurrentPosition).IsEqualTo(-1);
        await Assert.That(view.IsCurrentBeforeFirst).IsTrue();
        await Assert.That(view.IsCurrentAfterLast).IsFalse();
    }

    /// <summary>Nested defer cycles coalesce projection changes until the outer token ends.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDeferRefreshCoalescesChanges()
    {
        var source = new ObservableCollection<Row>
        {
            new(FirstName, "A", Two),
            new(SecondName, "B", 1),
        };
        var view = new ListCollectionView(source);
        var resetCount = 0;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => resetCount += args.Action == NotifyCollectionChangedAction.Reset ? 1 : 0;

        using (view.DeferRefresh())
        {
            using (view.DeferRefresh())
            {
                view.Filter = static item => ((Row)item).Group == "A";
                view.SortDescriptions.Add(new(nameof(Row.Rank), ListSortDirection.Ascending));
                source.Add(new(ThirdName, "A", 0));
            }

            await Assert.That(() => view.Count).Throws<InvalidOperationException>();
            await Assert.That(resetCount).IsEqualTo(0);
        }

        await Assert.That(view.Count).IsEqualTo(Two);
        var names = new List<string>();
        foreach (Row row in view)
        {
            names.Add(row.Name);
        }

        await Assert.That(string.Join(",", names)).IsEqualTo("third,first");
        await Assert.That(resetCount).IsEqualTo(1);
    }

    /// <summary>Collection observers may synchronize currency while a new projection is being published.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurrencyCanMoveDuringProjectionNotification()
    {
        var source = new ObservableCollection<Row>
        {
            new(FirstName, "A", Two),
            new(SecondName, "B", 1),
        };
        var view = new ListCollectionView(source);
        ((INotifyCollectionChanged)view).CollectionChanged += (_, _) => _ = view.MoveCurrentToLast();

        source.Add(new(ThirdName, "C", 0));

        await Assert.That(view.CurrentPosition).IsEqualTo(Two);
        await Assert.That(((Row)view.CurrentItem).Name).IsEqualTo(ThirdName);
    }

    /// <summary>A failed projection callback drains a re-entrant source mutation before preserving the original failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProjectionFailureDrainsReentrantRefreshBeforeRethrow()
    {
        var source = new ObservableCollection<string> { FirstName, SecondName };
        var view = new CollectionView(source);
        var expected = new InvalidOperationException("Projection notification failed.");
        var secondary = new NotSupportedException("Drained projection notification failed.");
        var notificationCount = 0;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, _) =>
        {
            notificationCount++;
            if (notificationCount == Two)
            {
                source.Add(ThirdName);
                throw secondary;
            }

            if (notificationCount != 1)
            {
                return;
            }

            source.Clear();
            throw expected;
        };
        Exception? observed = null;

        try
        {
            source.RemoveAt(0);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(notificationCount).IsEqualTo(Three);
        await Assert.That(view.Count).IsEqualTo(1);
        await Assert.That(view.GetItemAt(0)).IsEqualTo(ThirdName);
        await Assert.That(view.IsEmpty).IsFalse();
        await Assert.That(view.NeedsRefresh).IsFalse();
    }

    /// <summary>A continuously re-entrant refresh callback terminates with an explicit unstable-cycle failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContinuouslyReentrantRefreshTerminatesWithUnstableCycleFailure()
    {
        const int MaximumReentrantRefreshPasses = 32;
        var source = new ObservableCollection<string> { FirstName };
        var view = new CollectionView(source);
        var notificationCount = 0;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, _) =>
        {
            notificationCount++;
            view.Refresh();
        };
        InvalidOperationException? observed = null;

        try
        {
            source.Add(SecondName);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        await Assert.That(observed).IsNotNull();
        await Assert.That(observed!.Message).IsEqualTo("Collection view refresh callbacks contain an unstable feedback cycle.");
        await Assert.That(notificationCount).IsEqualTo(MaximumReentrantRefreshPasses + 1);
        await Assert.That(view.Count).IsEqualTo(Two);
        await Assert.That(view.GetItemAt(1)).IsEqualTo(SecondName);
        await Assert.That(view.NeedsRefresh).IsTrue();
    }

    /// <summary>Default views share dispatcher identity while explicit sources own independent views.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultAndExplicitViewsHaveCanonicalIdentity()
    {
        var source = new ObservableCollection<Row> { new(FirstName, "A", 1) };
        var firstDefault = CollectionViewSource.GetDefaultView(source);
        var secondDefault = CollectionViewSource.GetDefaultView(source);
        var configured = new CollectionViewSource { Source = source };

        await Assert.That(secondDefault).IsSameReferenceAs(firstDefault);
        await Assert.That(CollectionViewSource.IsDefaultView(firstDefault)).IsTrue();
        await Assert.That(configured.View).IsNotSameReferenceAs(firstDefault);
        await Assert.That(CollectionViewSource.IsDefaultView(configured.View)).IsFalse();
        await Assert.That(CollectionViewSource.GetDefaultView(configured.View)).IsSameReferenceAs(configured.View);
    }

    /// <summary>A collection-view source batches initialization and forwards culture, filter and sort configuration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionViewSourceAppliesDeferredConfiguration()
    {
        var source = new ObservableCollection<Row>
        {
            new("excluded", "B", 0),
            new("last", "A", Two),
            new(FirstName, "A", 1),
        };
        var configured = new CollectionViewSource();
        var initialization = (ISupportInitialize)configured;
        initialization.BeginInit();
        configured.Source = source;
        configured.Culture = CultureInfo.GetCultureInfo("en-GB");
        configured.Filter += static (_, args) => args.Accepted = ((Row)args.Item).Group == "A";
        configured.SortDescriptions.Add(new(nameof(Row.Rank), ListSortDirection.Ascending));
        initialization.EndInit();

        var names = new List<string>();
        foreach (Row row in configured.View)
        {
            names.Add(row.Name);
        }

        await Assert.That(string.Join(",", names)).IsEqualTo("first,last");
        await Assert.That(configured.View.Culture.Name).IsEqualTo("en-GB");
        await Assert.That(configured.View.CurrentItem).IsSameReferenceAs(source[Two]);
    }

    /// <summary>An invalid source is rejected before the dependency-property value can change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionViewSourceRejectsInvalidSourceWithoutMutation()
    {
        var source = new ArrayList { FirstName };
        var configured = new CollectionViewSource { Source = source };
        var originalView = configured.View;

        await Assert.That(() => configured.Source = new()).Throws<ArgumentException>();
        await Assert.That(configured.Source).IsSameReferenceAs(source);
        await Assert.That(configured.View).IsSameReferenceAs(originalView);
    }

    /// <summary>Compares rows by name length.</summary>
    private sealed class RowNameLengthComparer : IComparer
    {
        /// <summary>Compares two row names by length.</summary>
        /// <param name="x">The first row.</param>
        /// <param name="y">The second row.</param>
        /// <returns>The name-length ordering.</returns>
        public int Compare(object? x, object? y)
            => ((Row)x!).Name.Length.CompareTo(((Row)y!).Name.Length);
    }

    /// <summary>Represents a sortable test row.</summary>
    /// <param name="Name">The display name.</param>
    /// <param name="Group">The filter group.</param>
    /// <param name="Rank">The sort rank.</param>
    private sealed record Row(string Name, string Group, int Rank);
}
