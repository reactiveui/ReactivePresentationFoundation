// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks native live-filter insertion into an empty accepted sort tree with special items.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveEmptySortInsertionTests
{
    /// <summary>Retains trailing decorations when filtering repeatedly empties the native sort list.</summary>
    /// <param name="position">The placeholder decoration position.</param>
    /// <param name="pending">Whether a pending new item is displayed outside the accepted tree.</param>
    /// <param name="expected">The native WPF 10/11 event and callback-order receipt.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(NewItemPlaceholderPosition.None, false, "Add:-1>0:a|Remove:0>-1:|Add:-1>0:a")]
    [Arguments(NewItemPlaceholderPosition.None, true, "Add:-1>0:a,n|Remove:0>-1:n|Add:-1>0:a,n")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, false, "Add:-1>1:PH,a|Remove:1>-1:PH|Add:-1>1:PH,a")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, false, "Add:-1>0:a,PH|Remove:0>-1:PH|Add:-1>0:a,PH")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, true, "Add:-1>0:a,n,PH|Remove:0>-1:n,PH|Add:-1>0:a,n,PH")]
    public async Task EmptyAcceptedTreeInsertsBeforeTrailingDecorations(NewItemPlaceholderPosition position, bool pending, string expected)
    {
        var row = new Row("a");
        var view = new ListCollectionView(new ObservableCollection<Row> { row });
        view.Filter = static item => ((Row)item).Included;
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        view.LiveFilteringProperties.Add(nameof(Row.Included));
        view.IsLiveFiltering = true;
        view.IsLiveSorting = true;
        view.NewItemPlaceholderPosition = position;
        if (pending)
        {
            _ = view.AddNewItem(new Row("n"));
        }

        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
            events.Add($"{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}:{Snapshot(view)}");
        foreach (var included in new[] { true, false, true })
        {
            row.Included = included;
            Pump();
        }

        var isAddingNew = view.IsAddingNew;
        await Assert.That(string.Join("|", events)).IsEqualTo(expected);
        await Assert.That(isAddingNew).IsEqualTo(pending);
    }

    /// <summary>Captures the order visible within each collection notification.</summary>
    /// <param name="view">The decorated view.</param>
    /// <returns>The row and special-item identities.</returns>
    private static string Snapshot(ListCollectionView view)
    {
        var names = new List<string>();
        foreach (var item in view)
        {
            names.Add(ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "PH" : ((Row)item).Name);
        }

        return string.Join(",", names);
    }

    /// <summary>Drains the queued live-filter batch.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>A filtered occurrence with a constant sort key.</summary>
    /// <param name="name">The source identity used in callback receipts.</param>
    private sealed class Row(string name) : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable row identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the constant sort key.</summary>
        public int Key => 1;

        /// <summary>Gets or sets whether the live filter admits the row.</summary>
        public bool Included
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Included)));
            }
        }
    }
}
