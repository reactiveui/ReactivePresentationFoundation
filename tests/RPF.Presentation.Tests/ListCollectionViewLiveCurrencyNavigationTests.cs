// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks native item and position navigation after a silent live-list rebuild.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveCurrencyNavigationTests
{
    /// <summary>Checks stale currency, placeholder refusal, cancellation and native notification order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigationMatchesNativeLiveRebuildCurrencyReceipt()
    {
        var actual = Observe();
        const string expected =
            "stale=b@1 slot=c\n" +
            "same-item=True:b@1:\n" +
            "same-position=True:c@1:changing:b@1|changed:c@1|P:CurrentPosition:c@1|P:CurrentItem:c@1\n" +
            "same-position-again=True:c@1:\n" +
            "move-a=True:a@0:changing:c@1|changed:a@0|P:CurrentPosition:a@0|P:CurrentItem:a@0\n" +
            "leading-placeholder=True:a@1:\n" +
            "placeholder-item=True:a@1:\n" +
            "trailing-placeholder=True:a@0:\n" +
            "after-last=False:null@4:changing:a@0|changed:null@4|P:IsCurrentAfterLast:null@4|P:CurrentPosition:null@4|P:CurrentItem:null@4\n" +
            "before-first=False:null@-1:changing:null@4|changed:null@-1|P:IsCurrentAfterLast:null@-1|" +
            "P:IsCurrentBeforeFirst:null@-1|P:CurrentPosition:null@-1|P:CurrentItem:null@-1\n" +
            "first-row=True:a@0:changing:null@-1|changed:a@0|P:IsCurrentBeforeFirst:a@0|P:CurrentPosition:a@0|P:CurrentItem:a@0\n" +
            "cancel-move=True:a@0:changing:a@0";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Records owner-thread behavior before awaiting assertions.</summary>
    /// <returns>The native WPF 10/11 navigation receipt.</returns>
    private static string Observe()
    {
        const int secondKey = 2;
        const int thirdKey = 3;
        const int changedKey = 4;
        var first = new Row("a", 1);
        var second = new Row("b", secondKey);
        var third = new Row("c", thirdKey);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, second, third });
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        _ = view.MoveCurrentTo(second);
        second.Key = changedKey;
        view.IsLiveSorting = true;
        var events = new List<string>();
        var cancel = false;
        view.CurrentChanging += (_, args) =>
        {
            events.Add($"changing:{Snapshot(view)}");
            args.Cancel = cancel;
        };
        view.CurrentChanged += (_, _) => events.Add($"changed:{Snapshot(view)}");
        ((INotifyPropertyChanged)view).PropertyChanged += (_, args) => events.Add($"P:{args.PropertyName}:{Snapshot(view)}");
        var trace = new List<string> { $"stale={Snapshot(view)} slot={((Row)view.GetItemAt(1)).Name}" };
        void Record(string name, Func<bool> action)
        {
            var result = action();
            trace.Add($"{name}={result}:{Snapshot(view)}:{string.Join("|", events)}");
            events.Clear();
        }

        Record("same-item", () => view.MoveCurrentTo(second));
        Record("same-position", () => view.MoveCurrentToPosition(1));
        Record("same-position-again", () => view.MoveCurrentToPosition(1));
        Record("move-a", () => view.MoveCurrentTo(first));
        view.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtBeginning;
        events.Clear();
        Record("leading-placeholder", () => view.MoveCurrentToPosition(0));
        Record("placeholder-item", () => view.MoveCurrentTo(CollectionView.NewItemPlaceholder));
        view.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtEnd;
        events.Clear();
        Record("trailing-placeholder", () => view.MoveCurrentToPosition(view.Count - 1));
        Record("after-last", () => view.MoveCurrentToPosition(view.Count));
        Record("before-first", () => view.MoveCurrentToPosition(-1));
        Record("first-row", () => view.MoveCurrentToPosition(0));
        cancel = true;
        Record("cancel-move", () => view.MoveCurrentTo(third));
        return string.Join("\n", trace);
    }

    /// <summary>Captures the item and numeric currency independently.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The current item identity and position.</returns>
    private static string Snapshot(ListCollectionView view) => $"{(view.CurrentItem as Row)?.Name ?? "null"}@{view.CurrentPosition}";

    /// <summary>A mutable sort-key row whose key changes before observation starts.</summary>
    /// <param name="name">The stable item identity.</param>
    /// <param name="key">The initial sort key.</param>
    private sealed class Row(string name, int key)
    {
        /// <summary>Gets the stable row identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the mutable sort key.</summary>
        public int Key { get; set; } = key;
    }
}
