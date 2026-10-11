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
    /// <summary>The number of weak events the probe container receives in its test.</summary>
    private const int ReceivedByProbe = 2;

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
        ((INotifyCollectionChanged)composite).CollectionChanged += (_, args) => notifications.Add(args);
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

    /// <summary>Verifies the members WPF keeps to derived containers: the weak event entry point can be overridden and the event is theirs to raise.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedContainerReceivesWeakEventsAndOwnsItsEvent()
    {
        var container = new ProbeContainer();
        var change = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset);
        var handled = ((IWeakEventListener)container).ReceiveWeakEvent(typeof(CollectionChangedEventManager), this, change);
        var ignored = ((IWeakEventListener)container).ReceiveWeakEvent(typeof(CollectionChangedEventManager), this, EventArgs.Empty);
        var composite = new ProbeComposite { container };
        container.Collection = new ObservableCollection<string> { First };

        await Assert.That(handled).IsTrue();
        await Assert.That(ignored).IsFalse();
        await Assert.That(container.Received).IsEqualTo(ReceivedByProbe);
        await Assert.That(container.Raised).IsEqualTo(ReceivedByProbe);
        await Assert.That(composite.Raised).IsGreaterThan(0);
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

    /// <summary>A container that counts the weak events it receives and the changes it raises through its own event.</summary>
    private sealed class ProbeContainer : CollectionContainer
    {
        /// <summary>Initializes a new instance of the <see cref="ProbeContainer"/> class.</summary>
        public ProbeContainer() => CollectionChanged += (_, _) => Raised++;

        /// <summary>Gets the number of weak events received.</summary>
        public int Received { get; private set; }

        /// <summary>Gets the number of changes raised.</summary>
        public int Raised { get; private set; }

        /// <inheritdoc/>
        protected override bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            Received++;
            return base.ReceiveWeakEvent(managerType, sender, e);
        }
    }

    /// <summary>A composite collection that counts the changes it raises through its own event.</summary>
    private sealed class ProbeComposite : CompositeCollection
    {
        /// <summary>Initializes a new instance of the <see cref="ProbeComposite"/> class.</summary>
        public ProbeComposite() => CollectionChanged += (_, _) => Raised++;

        /// <summary>Gets the number of changes raised.</summary>
        public int Raised { get; private set; }
    }
}
