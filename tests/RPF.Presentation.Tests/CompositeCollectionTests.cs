// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Tests composite collection flattening and nested notifications.</summary>
public sealed class CompositeCollectionTests
{
    /// <summary>Stores the header label.</summary>
    private const string Header = "header";

    /// <summary>Stores the first source item.</summary>
    private const string First = "first";

    /// <summary>Stores the last source item.</summary>
    private const string Last = "last";

    /// <summary>Stores the inserted source item.</summary>
    private const string Middle = "middle";

    /// <summary>Stores the footer label.</summary>
    private const string Footer = "footer";

    /// <summary>Stores the composite's top-level entry count.</summary>
    private const int TopLevelCount = 3;

    /// <summary>Stores the flattened source insertion index.</summary>
    private const int FlattenedInsertIndex = 2;

    /// <summary>Stores the top-level container index.</summary>
    private const int ContainerIndex = 1;

    /// <summary>Stores the nested collection insertion index.</summary>
    private const int ContainerItemIndex = 1;

    /// <summary>Stores the initial flattened item sequence.</summary>
    private static readonly object?[] InitialItems = [Header, First, Last, Footer];

    /// <summary>Stores the updated flattened item sequence.</summary>
    private static readonly object?[] UpdatedItems = [Header, First, Middle, Last, Footer];

    /// <summary>Checks raw list entries, flattened views, and nested change forwarding.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CollectionContainerFlattensInViewAndForwardsNestedChanges()
    {
        var source = new ObservableCollection<string> { First, Last };
        var container = new CollectionContainer { Collection = source };
        var composite = new CompositeCollection { Header, container, Footer };
        var notifications = new List<NotifyCollectionChangedEventArgs>();
        composite.CollectionChanged += (_, args) => notifications.Add(args);
        var view = ((ICollectionViewFactory)composite).CreateView();

        await Assert.That(composite.Count).IsEqualTo(TopLevelCount);
        await Assert.That(composite[ContainerIndex]).IsSameReferenceAs(container);
        await Assert.That(ToItems(view)).IsEquivalentTo(InitialItems);

        source.Insert(ContainerItemIndex, Middle);

        await Assert.That(notifications.Count).IsEqualTo(1);
        await Assert.That(notifications[0].Action).IsEqualTo(NotifyCollectionChangedAction.Add);
        await Assert.That(notifications[0].NewStartingIndex).IsEqualTo(FlattenedInsertIndex);
        await Assert.That(ToItems(view)).IsEquivalentTo(UpdatedItems);
    }

    /// <summary>Copies the current view items to an array.</summary>
    /// <param name="view">The source collection view.</param>
    /// <returns>The view's current item sequence.</returns>
    private static object?[] ToItems(ICollectionView view)
    {
        var items = new List<object?>();
        foreach (var item in view)
        {
            items.Add(item);
        }

        return items.ToArray();
    }
}
