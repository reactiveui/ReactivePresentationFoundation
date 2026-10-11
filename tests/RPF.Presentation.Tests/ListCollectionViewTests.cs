// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the grouped hierarchy and flat leaf contracts of list collection views.</summary>
[NotInParallel]
public sealed class ListCollectionViewTests
{
    /// <summary>Stores the frequently used second count and rank.</summary>
    private const int Two = 2;

    /// <summary>Stores the frequently used third count and rank.</summary>
    private const int Three = 3;

    /// <summary>Stores the fourth rank.</summary>
    private const int Four = 4;

    /// <summary>Stores the first row name.</summary>
    private const string FirstName = "first";

    /// <summary>Stores the second row name.</summary>
    private const string SecondName = "second";

    /// <summary>Stores the northern region name.</summary>
    private const string NorthName = "north";

    /// <summary>Stores the southern region name.</summary>
    private const string SouthName = "south";

    /// <summary>Stores the explicit empty group name.</summary>
    private const string EmptyName = "empty";

    /// <summary>Stores the common two-row projection.</summary>
    private const string FirstSecondNames = "first,second";

    /// <summary>Grouping exposes nested groups while all list operations use ordered leaves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GroupDescriptionsMultipleLevelsExposeNestedGroupsAndFlatLeaves()
    {
        var first = new GroupedRow(FirstName, "A", NorthName, Two);
        var second = new GroupedRow(SecondName, "B", SouthName, 1);
        var third = new GroupedRow("third", "A", SouthName, 1);
        var view = new ListCollectionView(new ObservableCollection<GroupedRow> { first, second, third });
        using (view.DeferRefresh())
        {
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Category)));
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Region)));
        }

        var category = (CollectionViewGroup)view.Groups[0];
        var region = (CollectionViewGroup)category.Items[0];
        await Assert.That(view.CanGroup).IsTrue();
        await Assert.That(view.Groups.Count).IsEqualTo(Two);
        await Assert.That(category.Name).IsEqualTo("A");
        await Assert.That(category.IsBottomLevel).IsFalse();
        await Assert.That(category.ItemCount).IsEqualTo(Two);
        await Assert.That(region.Name).IsEqualTo(NorthName);
        await Assert.That(region.IsBottomLevel).IsTrue();
        await Assert.That(region.Items[0]).IsSameReferenceAs(first);
        await Assert.That(Names(view)).IsEqualTo("first,third,second");
        await Assert.That(view.GetItemAt(1)).IsSameReferenceAs(third);
        await Assert.That(view.IndexOf(second)).IsEqualTo(Two);
        await Assert.That(view.Count).IsEqualTo(Three);
    }

    /// <summary>Enumerable membership names repeat each item in the flat leaf projection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GroupNameFromItemMultipleMembershipsRepeatsLeafAppearances()
    {
        var shared = new GroupedRow("shared", "A", NorthName, 1, ["red", "blue"]);
        var single = new GroupedRow("single", "A", NorthName, Two, ["red"]);
        var omitted = new GroupedRow("omitted", "A", NorthName, Three, []);
        var view = new ListCollectionView(new ObservableCollection<GroupedRow> { shared, single, omitted });
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Memberships)));

        await Assert.That(Names(view)).IsEqualTo("shared,single,shared");
        await Assert.That(view.Count).IsEqualTo(Three);
        await Assert.That(((CollectionViewGroup)view.Groups[0]).ItemCount).IsEqualTo(Two);
        await Assert.That(((CollectionViewGroup)view.Groups[1]).ItemCount).IsEqualTo(1);
        await Assert.That(view.Contains(omitted)).IsFalse();
        _ = view.MoveCurrentToPosition(Two);
        await Assert.That(view.CurrentItem).IsSameReferenceAs(shared);
    }

    /// <summary>An enumerable domain key that is not ICollection remains one WPF group name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GroupNameFromItemEnumerableWithoutCollectionContractRemainsSingleName()
    {
        var row = new GroupedRow(FirstName, "A", NorthName, 1);
        var converter = new EnumerableNameConverter();
        var view = new ListCollectionView(new ObservableCollection<GroupedRow> { row });
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Category), converter));

        var group = (CollectionViewGroup)view.Groups[0];
        await Assert.That(view.Groups.Count).IsEqualTo(1);
        await Assert.That(group.Name).IsSameReferenceAs(converter.LastName);
        await Assert.That(group.Items[0]).IsSameReferenceAs(row);
        await Assert.That(view.Count).IsEqualTo(1);
    }

    /// <summary>Explicit names create empty nested groups and retain their configured ordering.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GroupNamesExplicitNamesPreserveEmptyGroupsAtEachLevel()
    {
        var categories = new PropertyGroupDescription(nameof(GroupedRow.Category));
        categories.GroupNames.Add(EmptyName);
        categories.GroupNames.Add("A");
        var regions = new PropertyGroupDescription(nameof(GroupedRow.Region));
        regions.GroupNames.Add(NorthName);
        var view = new ListCollectionView(new ObservableCollection<GroupedRow> { new(FirstName, "A", SouthName, 1) });
        using (view.DeferRefresh())
        {
            view.GroupDescriptions.Add(categories);
            view.GroupDescriptions.Add(regions);
        }

        var empty = (CollectionViewGroup)view.Groups[0];
        await Assert.That(empty.Name).IsEqualTo(EmptyName);
        await Assert.That(empty.ItemCount).IsEqualTo(0);
        await Assert.That(empty.IsBottomLevel).IsFalse();
        await Assert.That(empty.Items.Count).IsEqualTo(1);
        await Assert.That(((CollectionViewGroup)empty.Items[0]).ItemCount).IsEqualTo(0);
        await Assert.That(Names(view)).IsEqualTo(FirstName);
        await Assert.That(view.Count).IsEqualTo(1);
    }

    /// <summary>Group comparers order group objects while leaf comparers retain stable item order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CustomSortGroupAndLeafComparersOrderTheirRespectiveLevels()
    {
        var source = new ObservableCollection<GroupedRow>
        {
            new("a-last", "A", NorthName, Two),
            new("b-first", "B", NorthName, 1),
            new("a-first", "A", NorthName, 1),
            new("a-tie", "A", NorthName, 1),
        };
        var view = new ListCollectionView(source) { CustomSort = new RankComparer() };
        var description = new PropertyGroupDescription(nameof(GroupedRow.Category))
        {
            CustomSort = PropertyGroupDescription.CompareNameDescending,
        };
        view.GroupDescriptions.Add(description);

        await Assert.That(Names(view)).IsEqualTo("b-first,a-first,a-tie,a-last");
        await Assert.That(((CollectionViewGroup)view.Groups[0]).Name).IsEqualTo("B");

        description.SortDescriptions.Add(new(nameof(CollectionViewGroup.Name), ListSortDirection.Ascending));

        await Assert.That(description.CustomSort).IsNull();
        await Assert.That(Names(view)).IsEqualTo("a-first,a-tie,a-last,b-first");
    }

    /// <summary>NamesMatch controls membership and description property changes rebuild the hierarchy.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PropertyGroupDescriptionComparisonChangesRefreshMemberships()
    {
        var view = new ListCollectionView(new ObservableCollection<GroupedRow>
        {
            new("upper", "A", NorthName, 1),
            new("lower", "a", SouthName, Two),
        });
        var description = new PropertyGroupDescription(nameof(GroupedRow.Category));
        view.GroupDescriptions.Add(description);
        await Assert.That(view.Groups.Count).IsEqualTo(Two);

        description.StringComparison = StringComparison.OrdinalIgnoreCase;

        await Assert.That(view.Groups.Count).IsEqualTo(1);
        await Assert.That(((CollectionViewGroup)view.Groups[0]).ItemCount).IsEqualTo(Two);
        description.PropertyName = nameof(GroupedRow.Region);
        await Assert.That(view.Groups.Count).IsEqualTo(Two);
    }

    /// <summary>Mutations reconcile observable groups and preserve the selected source occurrence.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SourceMutationsGroupedViewUpdateStableGroupsAndCurrency()
    {
        var first = new GroupedRow(FirstName, "A", NorthName, 1);
        var second = new GroupedRow(SecondName, "A", SouthName, Two);
        var source = new ObservableCollection<GroupedRow> { first, second };
        var view = new ListCollectionView(source);
        var description = new PropertyGroupDescription(nameof(GroupedRow.Category));
        description.GroupNames.Add(EmptyName);
        view.GroupDescriptions.Add(description);
        var groups = view.Groups;
        var group = (CollectionViewGroup)groups[1];
        var items = group.Items;
        var groupChanges = 0;
        ((INotifyCollectionChanged)items).CollectionChanged += (_, _) => groupChanges++;
        _ = view.MoveCurrentTo(second);

        source.Add(new("third", "B", NorthName, Three));
        source[0] = new("replacement", "A", NorthName, 0);
        source.Move(1, 0);
        source.RemoveAt(1);

        await Assert.That(view.Groups).IsSameReferenceAs(groups);
        await Assert.That(view.Groups[1]).IsSameReferenceAs(group);
        await Assert.That(group.Items).IsSameReferenceAs(items);
        await Assert.That(Names(view)).IsEqualTo("second,third");
        await Assert.That(view.CurrentItem).IsSameReferenceAs(second);
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
        await Assert.That(groupChanges).IsGreaterThan(0);

        source.Clear();

        await Assert.That(view.Count).IsEqualTo(0);
        await Assert.That(view.Groups.Count).IsEqualTo(1);
        await Assert.That(((CollectionViewGroup)view.Groups[0]).Name).IsEqualTo(EmptyName);
        await Assert.That(view.IsCurrentBeforeFirst).IsTrue();
        await Assert.That(view.IsCurrentAfterLast).IsTrue();
    }

    /// <summary>A second membership occurrence retains its position when another source item is added.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrencyMultipleMembershipsPreservesSelectedAppearance()
    {
        var shared = new GroupedRow("shared", "A", NorthName, 1, ["red", "blue"]);
        var source = new ObservableCollection<GroupedRow> { shared };
        var view = new ListCollectionView(source);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Memberships)));
        _ = view.MoveCurrentToPosition(1);

        source.Add(new("added", "A", NorthName, Two, ["red"]));

        await Assert.That(view.CurrentItem).IsSameReferenceAs(shared);
        await Assert.That(view.CurrentPosition).IsEqualTo(Two);
        await Assert.That(Names(view)).IsEqualTo("shared,added,shared");
    }

    /// <summary>Grouping configuration, source changes and filtering coalesce in nested defer cycles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeferRefreshGroupChangesPublishOnceAtOuterBoundary()
    {
        var source = new ObservableCollection<GroupedRow> { new(FirstName, "A", NorthName, 1) };
        var view = new ListCollectionView(source);
        var resets = 0;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => resets += args.Action == NotifyCollectionChangedAction.Reset ? 1 : 0;
        using (view.DeferRefresh())
        {
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Category)));
            using (view.DeferRefresh())
            {
                source.Add(new(SecondName, "B", NorthName, Two));
                view.Filter = static item => ((GroupedRow)item).Category == "B";
            }

            await Assert.That(view.Groups).IsNull();
            await Assert.That(resets).IsEqualTo(0);
        }

        await Assert.That(resets).IsEqualTo(1);
        await Assert.That(Names(view)).IsEqualTo(SecondName);
        await Assert.That(((CollectionViewGroup)view.Groups[0]).Name).IsEqualTo("B");
        view.GroupDescriptions.Clear();
        await Assert.That(view.Groups).IsNull();
    }

    /// <summary>Selectors can choose different depths for separate parent groups.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GroupBySelectorParentSpecificDescriptionsAllowDifferentDepths()
    {
        var categories = new PropertyGroupDescription(nameof(GroupedRow.Category));
        var regions = new PropertyGroupDescription(nameof(GroupedRow.Region));
        var view = new ListCollectionView(new ObservableCollection<GroupedRow>
        {
            new("nested", "A", NorthName, 1),
            new("direct", "B", SouthName, Two),
        })
        {
            GroupBySelector = (parent, level) =>
            {
                if (level == 0)
                {
                    return categories;
                }

                return level == 1 && Equals(parent.Name, "A") ? regions : null!;
            },
            IsDataInGroupOrder = true,
        };

        var nested = (CollectionViewGroup)view.Groups[0];
        var direct = (CollectionViewGroup)view.Groups[1];
        await Assert.That(nested.IsBottomLevel).IsFalse();
        await Assert.That(((CollectionViewGroup)nested.Items[0]).Name).IsEqualTo(NorthName);
        await Assert.That(direct.IsBottomLevel).IsTrue();
        await Assert.That(Names(view)).IsEqualTo("nested,direct");
        regions.GroupNames.Add(EmptyName);
        await Assert.That(((CollectionViewGroup)view.Groups[0]).Items.Count).IsEqualTo(Two);
    }

    /// <summary>Explicit source initialization forwards the same descriptors and reacts to their changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CollectionViewSourceGroupDescriptionsForwardDuringInitialization()
    {
        var source = new ObservableCollection<GroupedRow>
        {
            new(FirstName, "A", NorthName, 1),
            new(SecondName, "B", NorthName, Two),
        };
        var configured = new CollectionViewSource();
        var initialization = (ISupportInitialize)configured;
        var description = new PropertyGroupDescription(nameof(GroupedRow.Category));
        initialization.BeginInit();
        configured.Source = source;
        configured.GroupDescriptions.Add(description);
        initialization.EndInit();

        await Assert.That(configured.View.GroupDescriptions[0]).IsSameReferenceAs(description);
        await Assert.That(configured.View.Groups.Count).IsEqualTo(Two);
        description.GroupNames.Add(EmptyName);
        await Assert.That(configured.View.Groups.Count).IsEqualTo(Three);
        configured.GroupDescriptions.Clear();
        await Assert.That(configured.View.Groups).IsNull();
    }

    /// <summary>Explicit refresh observes mutations from sources that do not raise collection notifications.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RefreshNonObservableSourceRebuildsGroupedProjection()
    {
        var source = new ArrayList { new GroupedRow(FirstName, "A", NorthName, 1) };
        var view = new ListCollectionView(source);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Category)));
        _ = source.Add(new GroupedRow(SecondName, "B", SouthName, Two));

        view.Refresh();

        await Assert.That(view.Count).IsEqualTo(Two);
        await Assert.That(view.Groups.Count).IsEqualTo(Two);
        await Assert.That(Names(view)).IsEqualTo(FirstSecondNames);
    }

    /// <summary>Moving or removing a group's first source item does not reorder existing groups.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SourceMutationsExistingGroupsRetainEstablishedGroupOrder()
    {
        var source = new ObservableCollection<GroupedRow>
        {
            new("a-first", "A", NorthName, 1),
            new("b", "B", NorthName, Two),
            new("a-last", "A", NorthName, Three),
        };
        var view = new ListCollectionView(source);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Category)));

        source.Move(0, Two);

        await Assert.That(Names(view)).IsEqualTo("a-last,a-first,b");
        await Assert.That(((CollectionViewGroup)view.Groups[0]).Name).IsEqualTo("A");
        source.Insert(0, new("c", "C", NorthName, Four));
        await Assert.That(Names(view)).IsEqualTo("c,a-last,a-first,b");

        view.Refresh();

        await Assert.That(Names(view)).IsEqualTo("c,b,a-last,a-first");
    }

    /// <summary>Group observers see the updated flat projection during source notifications.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GroupsCollectionNotificationsSeeCurrentFlatProjection()
    {
        var source = new ObservableCollection<GroupedRow> { new(FirstName, "A", NorthName, 1) };
        var view = new ListCollectionView(source);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Category)));
        var observedCount = -1;
        var observedNames = string.Empty;
        ((INotifyCollectionChanged)view.Groups).CollectionChanged += (_, _) =>
        {
            observedCount = view.Count;
            observedNames = Names(view);
        };

        source.Add(new(SecondName, "B", NorthName, Two));

        await Assert.That(observedCount).IsEqualTo(Two);
        await Assert.That(observedNames).IsEqualTo(FirstSecondNames);
    }

    /// <summary>Grouping changes requested by a group observer are serialized after publication.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GroupsReentrantDescriptionMutationDoesNotRestoreStaleHierarchy()
    {
        var source = new ObservableCollection<GroupedRow> { new(FirstName, "A", NorthName, 1) };
        var view = new ListCollectionView(source);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Category)));
        var group = (CollectionViewGroup)view.Groups[0];
        ((INotifyCollectionChanged)group.Items).CollectionChanged += ClearGrouping;

        source.Add(new(SecondName, "A", SouthName, Two));

        await Assert.That(view.Groups).IsNull();
        await Assert.That(view.GroupDescriptions.Count).IsEqualTo(0);
        await Assert.That(Names(view)).IsEqualTo(FirstSecondNames);
        await Assert.That(view.Count).IsEqualTo(Two);

        void ClearGrouping(object? sender, NotifyCollectionChangedEventArgs args)
        {
            _ = sender;
            _ = args;
            ((INotifyCollectionChanged)group.Items).CollectionChanged -= ClearGrouping;
            view.GroupDescriptions.Clear();
        }
    }

    /// <summary>Returns display names from the flat view projection.</summary>
    /// <param name="view">The view to enumerate.</param>
    /// <returns>The comma-separated leaf names.</returns>
    private static string Names(IEnumerable view)
    {
        var names = new List<string>();
        foreach (GroupedRow row in view)
        {
            names.Add(row.Name);
        }

        return string.Join(",", names);
    }

    /// <summary>Compares source rows by rank.</summary>
    private sealed class RankComparer : IComparer
    {
        /// <inheritdoc/>
        public int Compare(object? x, object? y) => ((GroupedRow)x!).Rank.CompareTo(((GroupedRow)y!).Rank);
    }

    /// <summary>Returns an enumerable key that deliberately does not implement ICollection.</summary>
    private sealed class EnumerableNameConverter : IValueConverter
    {
        /// <summary>Gets the last key returned to the grouping engine.</summary>
        internal object? LastName { get; private set; }

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            _ = value;
            _ = targetType;
            _ = parameter;
            _ = culture;
            LastName = Names();
            return LastName;
        }

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            _ = value;
            _ = targetType;
            _ = parameter;
            _ = culture;
            return DependencyProperty.UnsetValue;
        }

        /// <summary>Creates an iterator whose strings must not become separate group memberships.</summary>
        /// <returns>The enumerable domain key.</returns>
        private static IEnumerable<string> Names()
        {
            yield return "red";
            yield return "blue";
        }
    }

    /// <summary>Represents a grouped source item.</summary>
    /// <param name="Name">The display name.</param>
    /// <param name="Category">The first grouping dimension.</param>
    /// <param name="Region">The second grouping dimension.</param>
    /// <param name="Rank">The item sort key.</param>
    /// <param name="Memberships">The names for multiple memberships.</param>
    private sealed record GroupedRow(string Name, string Category, string Region, int Rank, string[]? Memberships = null);
}
