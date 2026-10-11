// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Retains native pending transactions after replacement and later ordinary admission.</summary>
[NotInParallel]
public sealed class ListCollectionViewPendingSourceContinuationTests
{
    /// <summary>Keeps the retired pending transaction active through a later source addition.</summary>
    /// <param name="shape">The view shaping configuration.</param>
    /// <param name="placeholder">The placeholder position.</param>
    /// <param name="throws">Whether native replacement reaches an absent sorted slot.</param>
    /// <param name="expected">The final native contents.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("group", NewItemPlaceholderPosition.None, false, "a,r,z,b")]
    [Arguments("group", NewItemPlaceholderPosition.AtBeginning, false, "PH,a,b,r,z")]
    [Arguments("group", NewItemPlaceholderPosition.AtEnd, false, "a,r,z,b,PH")]
    [Arguments("sort", NewItemPlaceholderPosition.None, true, "a,b,z,pending")]
    [Arguments("sort", NewItemPlaceholderPosition.AtBeginning, true, "PH,pending,a,b,z")]
    [Arguments("sort", NewItemPlaceholderPosition.AtEnd, true, "a,b,z,pending,PH")]
    [Arguments("both", NewItemPlaceholderPosition.None, true, "a,b,z,pending")]
    [Arguments("both", NewItemPlaceholderPosition.AtBeginning, false, "PH,a,b,r,z")]
    [Arguments("both", NewItemPlaceholderPosition.AtEnd, true, "a,b,z,pending,PH")]
    public async Task ReplacementThenAdditionRetainsPending(string shape, NewItemPlaceholderPosition placeholder, bool throws, string expected)
    {
        ObservableCollection<Row> source = [new() { Name = "a", Group = "A" }, new() { Name = "b", Group = "B" }];
        ListCollectionView view = new(source);
        if (shape != "sort")
        {
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        }

        if (shape != "group")
        {
            view.SortDescriptions.Add(new(nameof(Row.Name), ListSortDirection.Ascending));
        }

        view.NewItemPlaceholderPosition = placeholder;
        var pending = view.AddNewItem(new Row());
        var threw = false;
        try
        {
            const int pendingIndex = 2;
            source[pendingIndex] = new Row { Name = "r", Group = "R" };
        }
        catch (ArgumentOutOfRangeException)
        {
            threw = true;
        }

        await Assert.That(threw).IsEqualTo(throws);
        await Assert.That(view.CurrentAddItem).IsSameReferenceAs(pending);
        await Assert.That(view.IsAddingNew).IsTrue();
        source.Add(new Row { Name = "z", Group = "Z" });
        await Assert.That(Names(view)).IsEqualTo(expected);
        await Assert.That(view.CurrentAddItem).IsSameReferenceAs(pending);
        await Assert.That(view.IsAddingNew).IsTrue();
    }

    /// <summary>Formats current visible row and placeholder names.</summary>
    /// <param name="items">The view items.</param>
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

    /// <summary>A named row with an independent group.</summary>
    private sealed class Row
    {
        /// <summary>Gets the row identity.</summary>
        public string Name { get; init; } = "pending";

        /// <summary>Gets the group key.</summary>
        public string Group { get; init; } = "P";
    }
}
