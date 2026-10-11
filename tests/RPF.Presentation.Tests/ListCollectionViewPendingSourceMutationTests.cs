// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native source mutation behavior during an active add transaction.</summary>
[NotInParallel]
public sealed class ListCollectionViewPendingSourceMutationTests
{
    /// <summary>Fixed native WPF source mutation observations.</summary>
    private static readonly (string Shape, NewItemPlaceholderPosition Placeholder, string Operation, string Expected)[] NativeCases =
    [
        ("sort", NewItemPlaceholderPosition.None, "move-first",
            "sort/None/move-first events=[] "
            + "view=[a,b,c,pending] src=[a,b,c,pending] "
            + "pending=True/pending current=c@2 "
            + "ex=none"),
        ("sort", NewItemPlaceholderPosition.None, "move-pending",
            "sort/None/move-pending events=[] "
            + "view=[a,b,c,pending] src=[pending,c,a,b] "
            + "pending=True/pending current=c@2 "
            + "ex=none"),
        ("sort", NewItemPlaceholderPosition.None, "replace-first",
            "sort/None/replace-first events=[Replace:2>2:c>d] "
            + "view=[a,b,d,pending] src=[d,a,b,pending] "
            + "pending=True/pending current=d@2 "
            + "ex=none"),
        ("sort", NewItemPlaceholderPosition.None, "replace-pending",
            "sort/None/replace-pending events=[] "
            + "view=[a,b,c,pending] src=[c,a,b,z] "
            + "pending=True/pending current=c@2 "
            + "ex=ArgumentOutOfRangeException:Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index')"),
        ("sort", NewItemPlaceholderPosition.AtBeginning, "move-first",
            "sort/AtBeginning/move-first events=[] "
            + "view=[PH,pending,a,b,c] src=[a,b,c,pending] "
            + "pending=True/pending current=c@4 "
            + "ex=none"),
        ("sort", NewItemPlaceholderPosition.AtBeginning, "move-pending",
            "sort/AtBeginning/move-pending events=[] "
            + "view=[PH,pending,a,b,c] src=[pending,c,a,b] "
            + "pending=True/pending current=c@4 "
            + "ex=none"),
        ("sort", NewItemPlaceholderPosition.AtBeginning, "replace-first",
            "sort/AtBeginning/replace-first events=[Replace:4>4:c>d] "
            + "view=[PH,pending,a,b,d] src=[d,a,b,pending] "
            + "pending=True/pending current=d@4 "
            + "ex=none"),
        ("sort", NewItemPlaceholderPosition.AtBeginning, "replace-pending",
            "sort/AtBeginning/replace-pending events=[] "
            + "view=[PH,pending,a,b,c] src=[c,a,b,z] "
            + "pending=True/pending current=c@4 "
            + "ex=ArgumentOutOfRangeException:Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index')"),
        ("sort", NewItemPlaceholderPosition.AtEnd, "move-first",
            "sort/AtEnd/move-first events=[] "
            + "view=[a,b,c,pending,PH] src=[a,b,c,pending] "
            + "pending=True/pending current=c@2 "
            + "ex=none"),
        ("sort", NewItemPlaceholderPosition.AtEnd, "move-pending",
            "sort/AtEnd/move-pending events=[] "
            + "view=[a,b,c,pending,PH] src=[pending,c,a,b] "
            + "pending=True/pending current=c@2 "
            + "ex=none"),
        ("sort", NewItemPlaceholderPosition.AtEnd, "replace-first",
            "sort/AtEnd/replace-first events=[Replace:2>2:c>d] "
            + "view=[a,b,d,pending,PH] src=[d,a,b,pending] "
            + "pending=True/pending current=d@2 "
            + "ex=none"),
        ("sort", NewItemPlaceholderPosition.AtEnd, "replace-pending",
            "sort/AtEnd/replace-pending events=[] "
            + "view=[a,b,c,pending,PH] src=[c,a,b,z] "
            + "pending=True/pending current=c@2 "
            + "ex=ArgumentOutOfRangeException:Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index')"),
        ("group", NewItemPlaceholderPosition.None, "move-first",
            "group/None/move-first events=[Move:0>1:c>c] "
            + "view=[a,c,b,pending] src=[a,b,c,pending] "
            + "pending=True/pending current=c@0 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.None, "move-pending",
            "group/None/move-pending events=[] "
            + "view=[c,a,b,pending] src=[pending,c,a,b] "
            + "pending=True/pending current=c@0 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.None, "replace-first",
            "group/None/replace-first events=[Remove:0>-1:c>;Add:-1>1:>d] "
            + "view=[a,d,b,pending] src=[d,a,b,pending] "
            + "pending=True/pending current=a@0 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.None, "replace-pending",
            "group/None/replace-pending events=[Remove:3>-1:pending>;Add:-1>2:>z] "
            + "view=[c,a,z,b] src=[c,a,b,z] "
            + "pending=True/pending current=c@0 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.AtBeginning, "move-first",
            "group/AtBeginning/move-first events=[Move:2>3:c>c] "
            + "view=[PH,pending,a,c,b] src=[a,b,c,pending] "
            + "pending=True/pending current=c@2 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.AtBeginning, "move-pending",
            "group/AtBeginning/move-pending events=[Remove:1>-1:pending>;Add:-1>1:>pending] "
            + "view=[PH,pending,c,a,b] src=[pending,c,a,b] "
            + "pending=True/pending current=c@2 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.AtBeginning, "replace-first",
            "group/AtBeginning/replace-first events=[Remove:2>-1:c>;Add:-1>3:>d] "
            + "view=[PH,pending,a,d,b] src=[d,a,b,pending] "
            + "pending=True/pending current=a@2 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.AtBeginning, "replace-pending",
            "group/AtBeginning/replace-pending events=[Remove:1>-1:pending>;Add:-1>4:>z] "
            + "view=[PH,c,a,b,z] src=[c,a,b,z] "
            + "pending=True/pending current=c@1 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.AtEnd, "move-first",
            "group/AtEnd/move-first events=[Move:0>1:c>c] "
            + "view=[a,c,b,pending,PH] src=[a,b,c,pending] "
            + "pending=True/pending current=c@0 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.AtEnd, "move-pending",
            "group/AtEnd/move-pending events=[] "
            + "view=[c,a,b,pending,PH] src=[pending,c,a,b] "
            + "pending=True/pending current=c@0 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.AtEnd, "replace-first",
            "group/AtEnd/replace-first events=[Remove:0>-1:c>;Add:-1>1:>d] "
            + "view=[a,d,b,pending,PH] src=[d,a,b,pending] "
            + "pending=True/pending current=a@0 "
            + "ex=none"),
        ("group", NewItemPlaceholderPosition.AtEnd, "replace-pending",
            "group/AtEnd/replace-pending events=[Remove:3>-1:pending>;Add:-1>2:>z] "
            + "view=[c,a,z,b,PH] src=[c,a,b,z] "
            + "pending=True/pending current=c@0 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.None, "move-first",
            "both/None/move-first events=[] "
            + "view=[a,c,b,pending] src=[a,b,c,pending] "
            + "pending=True/pending current=c@1 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.None, "move-pending",
            "both/None/move-pending events=[] "
            + "view=[a,c,b,pending] src=[pending,c,a,b] "
            + "pending=True/pending current=c@1 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.None, "replace-first",
            "both/None/replace-first events=[Remove:1>-1:c>;Add:-1>2:>d] "
            + "view=[a,b,d,pending] src=[d,a,b,pending] "
            + "pending=True/pending current=b@1 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.None, "replace-pending",
            "both/None/replace-pending events=[] "
            + "view=[a,c,b,pending] src=[c,a,b,z] "
            + "pending=True/pending current=c@1 "
            + "ex=ArgumentOutOfRangeException:Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index')"),
        ("both", NewItemPlaceholderPosition.AtBeginning, "move-first",
            "both/AtBeginning/move-first events=[] "
            + "view=[PH,pending,a,c,b] src=[a,b,c,pending] "
            + "pending=True/pending current=c@3 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.AtBeginning, "move-pending",
            "both/AtBeginning/move-pending events=[] "
            + "view=[PH,pending,a,c,b] src=[pending,c,a,b] "
            + "pending=True/pending current=c@3 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.AtBeginning, "replace-first",
            "both/AtBeginning/replace-first events=[Remove:3>-1:c>;Add:-1>4:>d] "
            + "view=[PH,pending,a,b,d] src=[d,a,b,pending] "
            + "pending=True/pending current=b@3 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.AtBeginning, "replace-pending",
            "both/AtBeginning/replace-pending events=[Remove:1>-1:pending>;Add:-1>4:>z] "
            + "view=[PH,a,c,b,z] src=[c,a,b,z] "
            + "pending=True/pending current=c@2 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.AtEnd, "move-first",
            "both/AtEnd/move-first events=[] "
            + "view=[a,c,b,pending,PH] src=[a,b,c,pending] "
            + "pending=True/pending current=c@1 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.AtEnd, "move-pending",
            "both/AtEnd/move-pending events=[] "
            + "view=[a,c,b,pending,PH] src=[pending,c,a,b] "
            + "pending=True/pending current=c@1 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.AtEnd, "replace-first",
            "both/AtEnd/replace-first events=[Remove:1>-1:c>;Add:-1>2:>d] "
            + "view=[a,b,d,pending,PH] src=[d,a,b,pending] "
            + "pending=True/pending current=b@1 "
            + "ex=none"),
        ("both", NewItemPlaceholderPosition.AtEnd, "replace-pending",
            "both/AtEnd/replace-pending events=[] "
            + "view=[a,c,b,pending,PH] src=[c,a,b,z] "
            + "pending=True/pending current=c@1 "
            + "ex=ArgumentOutOfRangeException:Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index')"),
    ];

    /// <summary>Gets the native source mutation matrix.</summary>
    /// <returns>The shaping, placeholder, mutation and expected observation cases.</returns>
    public static IEnumerable<(string Shape, NewItemPlaceholderPosition Placeholder, string Operation, string Expected)> Cases() => NativeCases;

    /// <summary>Matches native shaped view events, currency and pending state.</summary>
    /// <param name="shape">The sort and group configuration.</param>
    /// <param name="placeholder">The placeholder location.</param>
    /// <param name="operation">The source mutation.</param>
    /// <param name="expected">The native observation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task PendingSourceMutationMatchesNative(string shape, NewItemPlaceholderPosition placeholder, string operation, string expected)
    {
        var source = new ObservableCollection<Row>
        {
            new() { Name = "c", Group = "G" },
            new() { Name = "a", Group = "G" },
            new() { Name = "b", Group = "H" },
        };
        ListCollectionView view = new(source);
        if (shape != "group")
        {
            view.SortDescriptions.Add(new(nameof(Row.Name), ListSortDirection.Ascending));
        }

        if (shape != "sort")
        {
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        }

        view.NewItemPlaceholderPosition = placeholder;
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => events.Add(
            $"{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}:{Names(args.OldItems)}>{Names(args.NewItems)}");
        var pending = view.AddNew();
        _ = view.MoveCurrentTo(source[0]);
        events.Clear();
        var exception = Mutate(source, operation);

        var actual = $"{shape}/{placeholder}/{operation} events=[{string.Join(';', events)}] view=[{Names(view)}] src=[{Names(source)}] "
            + $"pending={view.IsAddingNew}/{Name(view.CurrentAddItem)} current={Name(view.CurrentItem)}@{view.CurrentPosition} ex={exception}";
        await Assert.That(actual).IsEqualTo(expected);
        await Assert.That(view.CurrentAddItem).IsSameReferenceAs(pending);
        await Assert.That(view.IsAddingNew).IsTrue();
    }

    /// <summary>Applies a source mutation and records native index failures.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="operation">The mutation identity.</param>
    /// <returns>The exception observation.</returns>
    private static string Mutate(ObservableCollection<Row> source, string operation)
    {
        var exception = "none";
        const int ordinaryDestination = 2;
        const int pendingIndex = 3;
        try
        {
            if (operation == "move-first")
            {
                source.Move(0, ordinaryDestination);
            }
            else if (operation == "move-pending")
            {
                source.Move(pendingIndex, 0);
            }
            else if (operation == "replace-first")
            {
                source[0] = new Row { Name = "d", Group = "H" };
            }
            else if (operation == "replace-pending")
            {
                source[pendingIndex] = new Row { Name = "z", Group = "Z" };
            }
        }
        catch (ArgumentOutOfRangeException error)
        {
            exception = $"{error.GetType().Name}:{error.Message.Replace('\n', ' ')}";
        }

        return exception;
    }

    /// <summary>Records the identities of collection items.</summary>
    /// <param name="items">The observed items.</param>
    /// <returns>The comma separated identities.</returns>
    private static string Names(IEnumerable? items)
    {
        var names = new List<string>();
        if (items is not null)
        {
            foreach (var item in items)
            {
                names.Add(Name(item));
            }
        }

        return string.Join(',', names);
    }

    /// <summary>Gets a row or placeholder identity.</summary>
    /// <param name="item">The observed item.</param>
    /// <returns>The stable identity.</returns>
    private static string Name(object? item) =>
        ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "PH" : (item as Row)?.Name ?? "null";

    /// <summary>A source row with mutable shaping keys.</summary>
    private sealed class Row
    {
        /// <summary>Gets or sets the sort key.</summary>
        public string Name { get; set; } = "pending";

        /// <summary>Gets or sets the group key.</summary>
        public string Group { get; set; } = "P";
    }
}
