// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Windows.Data;
namespace RPF.Presentation.Tests;

/// <summary>Verifies refreshed descriptor subscriptions.</summary>
public sealed class GroupedRefreshDescriptorTests
{
    /// <summary>Changing the initially added descriptor refreshes grouping.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task InitiallyAddedDescriptorRemainsObserved()
    {
        ObservableCollection<Item> source = [new("A", "X"), new("B", "X")];
        var view = new ListCollectionView(source);
        var description = new PropertyGroupDescription(nameof(Item.Key));
        view.GroupDescriptions.Add(description);
        description.PropertyName = nameof(Item.Other);
        await Assert.That(view.Groups!.Count).IsEqualTo(1);
        await Assert.That(((CollectionViewGroup)view.Groups[0]).Name).IsEqualTo("X");
    }

    /// <summary>Replacing the descriptor moves configuration observation.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ReplacementDescriptorRemainsObserved()
    {
        ObservableCollection<Item> source = [new("A", "X"), new("B", "X")];
        var view = new ListCollectionView(source);
        var old = new PropertyGroupDescription(nameof(Item.Key));
        view.GroupDescriptions.Add(old);
        const int expectedGroupCount = 2;
        var replacement = new PropertyGroupDescription(nameof(Item.Other));
        view.GroupDescriptions[0] = replacement;
        replacement.PropertyName = nameof(Item.Key);
        await Assert.That(view.Groups!.Count).IsEqualTo(expectedGroupCount);
        await Assert.That(((CollectionViewGroup)view.Groups[0]).Name).IsEqualTo("A");
        var resets = 0;
        ((System.Collections.Specialized.INotifyCollectionChanged)view).CollectionChanged += (_, _) => resets++;
        old.PropertyName = nameof(Item.Other);
        await Assert.That(resets).IsEqualTo(0);
    }

    /// <summary>A source record with distinct grouping keys.</summary>
    /// <param name="Key">The first key.</param>
    /// <param name="Other">The second key.</param>
    private sealed record Item(string Key, string Other);
}
