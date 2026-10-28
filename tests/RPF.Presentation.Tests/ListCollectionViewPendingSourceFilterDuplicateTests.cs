// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native grouped source filtering and duplicate history during pending adds.</summary>
[NotInParallel]
public sealed class ListCollectionViewPendingSourceFilterDuplicateTests
{
    /// <summary>Reevaluates source move filtering with a separate pending transaction.</summary>
    /// <param name="placeholder">The pending decoration.</param>
    /// <param name="enter">Whether the moved item enters filtering.</param>
    /// <param name="expected">The native event and final contents.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(NewItemPlaceholderPosition.None, false, "Remove:0>-1:c,b,pending|c,b,pending")]
    [Arguments(NewItemPlaceholderPosition.None, true, "Add:-1>2:b,c,a,pending|b,c,a,pending")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, false, "Remove:2>-1:PH,pending,c,b|PH,pending,c,b")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, true, "Add:-1>4:PH,pending,b,c,a|PH,pending,b,c,a")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, false, "Remove:0>-1:c,b,pending,PH|c,b,pending,PH")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, true, "Add:-1>2:b,c,a,pending,PH|b,c,a,pending,PH")]
    public async Task MoveReevaluatesFilter(NewItemPlaceholderPosition placeholder, bool enter, string expected)
    {
        var a = new Row { Name = "a", Group = "A", Included = !enter };
        ObservableCollection<Row> source = [a, new() { Name = "b", Group = "B" }, new() { Name = "c", Group = "A" }];
        var view = CreateView(source, placeholder);
        var pending = view.AddNewItem(new Row());
        var events = Observe(view);
        a.Included = enter;
        const int destination = 2;
        source.Move(0, destination);
        await Assert.That($"{string.Join(';', events)}|{Names(view)}").IsEqualTo(expected);
        await Assert.That(view.CurrentAddItem).IsSameReferenceAs(pending);
        await Assert.That(view.IsAddingNew).IsTrue();
    }

    /// <summary>Retains first-equal duplicate history through subsequent group admission.</summary>
    /// <param name="placeholder">The pending decoration.</param>
    /// <param name="expected">The native event and final contents.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(NewItemPlaceholderPosition.None, "Remove:0>-1:a,b,pending;Add:-1>0:r,a,b,pending;Add:-1>1:r,z,a,b,pending|r,z,a,b,pending")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, "Remove:2>-1:PH,pending,a,b;Add:-1>2:PH,pending,r,a,b;Add:-1>3:PH,pending,r,z,a,b|PH,pending,r,z,a,b")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, "Remove:0>-1:a,b,pending,PH;Add:-1>0:r,a,b,pending,PH;Add:-1>1:r,z,a,b,pending,PH|r,z,a,b,pending,PH")]
    public async Task DuplicateReplacementRetainsSourceHistory(NewItemPlaceholderPosition placeholder, string expected)
    {
        var a = new Row { Name = "a", Group = "A" };
        ObservableCollection<Row> source = [a, new() { Name = "b", Group = "B" }, a];
        var view = CreateView(source, placeholder);
        var pending = view.AddNewItem(new Row());
        var events = Observe(view);
        source[2] = new Row { Name = "r", Group = "R" };
        source.Add(new Row { Name = "z", Group = "A" });
        await Assert.That($"{string.Join(';', events)}|{Names(view)}").IsEqualTo(expected);
        await Assert.That(view.CurrentAddItem).IsSameReferenceAs(pending);
        await Assert.That(view.IsAddingNew).IsTrue();
    }

    /// <summary>Creates a filtered grouped view.</summary>
    /// <param name="source">The source rows.</param>
    /// <param name="placeholder">The placeholder position.</param>
    /// <returns>The configured view.</returns>
    private static ListCollectionView CreateView(ObservableCollection<Row> source, NewItemPlaceholderPosition placeholder)
    {
        ListCollectionView view = new(source) { Filter = static item => ((Row)item).Included };
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        view.NewItemPlaceholderPosition = placeholder;
        return view;
    }

    /// <summary>Captures notifications and visible contents during each callback.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The mutable observations.</returns>
    private static List<string> Observe(ListCollectionView view)
    {
        List<string> events = [];
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => events.Add($"{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}:{Names(view)}");
        return events;
    }

    /// <summary>Formats visible row and placeholder names.</summary>
    /// <param name="items">The visible items.</param>
    /// <returns>The comma separated names.</returns>
    private static string Names(IEnumerable items)
    {
        List<string> names = [];
        foreach (var item in items)
        {
            names.Add(ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "PH" : ((Row)item).Name);
        }

        return string.Join(',', names);
    }

    /// <summary>A mutable filtering row without automatic live notifications.</summary>
    private sealed class Row
    {
        /// <summary>Gets the observable identity.</summary>
        public string Name { get; init; } = "pending";

        /// <summary>Gets the grouping key.</summary>
        public string Group { get; init; } = "P";

        /// <summary>Gets or sets whether filtering accepts this row.</summary>
        public bool Included { get; set; } = true;
    }
}
