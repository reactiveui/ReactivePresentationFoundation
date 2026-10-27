// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native WPF notification offsets while a grouped view has a pending new item.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveGroupingPendingOffsetTests
{
    /// <summary>Checks live grouping and filtering notifications include the placeholder and pending item offsets.</summary>
    /// <param name="filtering">Whether to admit a filtered row instead of changing its group.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PendingNewAtBeginningUsesNativeEventIndices(bool filtering)
    {
        var first = new Row("a", "A", true);
        var changed = new Row("b", "B", !filtering);
        var pending = new Row("n", "N", true);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, changed });
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        view.LiveGroupingProperties.Add(nameof(Row.Group));
        view.IsLiveGrouping = true;
        if (filtering)
        {
            view.Filter = static item => ((Row)item).Included;
            view.LiveFilteringProperties.Add(nameof(Row.Included));
            view.IsLiveFiltering = true;
        }

        view.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtBeginning;
        _ = view.AddNewItem(pending);
        var before = Snapshot(view);
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => events.Add(Describe(view, args));
        if (filtering)
        {
            changed.Included = true;
        }
        else
        {
            changed.Group = "A";
        }

        Pump();
        await Assert.That(before).IsEqualTo(filtering ? "PH,n,a|current=n@1" : "PH,n,a,b|current=n@1");
        await Assert.That(string.Join("\n", events)).IsEqualTo(filtering
            ? "Add:b:-1>3|PH,n,a,b|current=n@1"
            : "Add:b:-1>3|PH,n,a,b,b|current=n@1\nRemove:b:4>-1|PH,n,a,b|current=n@1");
        await Assert.That(Snapshot(view)).IsEqualTo("PH,n,a,b|current=n@1");
        await Assert.That(view.IsAddingNew).IsTrue();
        await Assert.That(view.CurrentAddItem).IsSameReferenceAs(pending);
    }

    /// <summary>Records an event together with the view state visible in its callback.</summary>
    /// <param name="view">The observed view.</param>
    /// <param name="args">The collection notification.</param>
    /// <returns>The native probe's event snapshot.</returns>
    private static string Describe(ListCollectionView view, NotifyCollectionChangedEventArgs args) =>
        $"{args.Action}:{Name(args.NewItems?[0] ?? args.OldItems?[0])}:{args.OldStartingIndex}>{args.NewStartingIndex}|{Snapshot(view)}";

    /// <summary>Records flat order and currency.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The flat items and current item.</returns>
    private static string Snapshot(ListCollectionView view)
    {
        var names = new List<string>();
        foreach (var item in view)
        {
            names.Add(Name(item));
        }

        return $"{string.Join(",", names)}|current={Name(view.CurrentItem)}@{view.CurrentPosition}";
    }

    /// <summary>Gets a row or placeholder identity.</summary>
    /// <param name="item">The item to identify.</param>
    /// <returns>The native probe identity.</returns>
    private static string Name(object? item) =>
        ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "PH" : (item as Row)?.Name ?? "null";

    /// <summary>Runs deferred live shaping callbacks.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>A row with observable grouping and filter properties.</summary>
    /// <param name="name">The stable identity.</param>
    /// <param name="group">The initial group.</param>
    /// <param name="included">The initial filter result.</param>
    private sealed class Row(string name, string group, bool included) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable identity.</summary>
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

        /// <summary>Gets or sets the filter result.</summary>
        public bool Included
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Included)));
            }
        } = included;
    }
}
