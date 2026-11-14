// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace System.Windows.Data;

/// <summary>Provides a collection to a <see cref="CompositeCollection"/>.</summary>
public class CollectionContainer : DependencyObject, INotifyCollectionChanged, IWeakEventListener
{
    /// <summary>Identifies the <see cref="Collection"/> dependency property.</summary>
    public static readonly DependencyProperty CollectionProperty = DependencyProperty.Register(
        nameof(Collection),
        typeof(IEnumerable),
        typeof(CollectionContainer),
        new(null, OnCollectionChanged));

    /// <summary>Occurs when the contained collection changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1159", Justification = "The canonical WPF contract requires NotifyCollectionChangedEventHandler.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "The canonical WPF contract requires NotifyCollectionChangedEventHandler.")]
    protected event NotifyCollectionChangedEventHandler? CollectionChanged;

    event NotifyCollectionChangedEventHandler? INotifyCollectionChanged.CollectionChanged
    {
        add => CollectionChanged += value;
        remove => CollectionChanged -= value;
    }

    /// <summary>Gets or sets the collection to include.</summary>
    public IEnumerable? Collection
    {
        get => (IEnumerable?)GetValue(CollectionProperty);
        set => SetValue(CollectionProperty, value);
    }

    /// <summary>Indicates whether the collection property should be serialized.</summary>
    /// <returns><see langword="true"/> when the collection is set.</returns>
    public bool ShouldSerializeCollection() => Collection is not null;

    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e) => ReceiveWeakEvent(managerType, sender, e);

    /// <summary>Receives a collection change notification.</summary>
    /// <param name="managerType">The type of weak event manager.</param>
    /// <param name="sender">The object that raised the event.</param>
    /// <param name="e">The event data.</param>
    /// <returns><see langword="true"/> if the notification was handled.</returns>
    protected virtual bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        if (e is not NotifyCollectionChangedEventArgs args)
        {
            return false;
        }

        OnContainedCollectionChanged(args);
        return true;
    }

    /// <summary>Raises the contained collection change.</summary>
    /// <param name="args">The collection change event data.</param>
    protected virtual void OnContainedCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        CollectionChanged?.Invoke(this, args);
    }

    /// <summary>Updates subscriptions after the collection property changes.</summary>
    /// <param name="d">The dependency object whose property changed.</param>
    /// <param name="e">The property change data.</param>
    private static void OnCollectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var owner = (CollectionContainer)d;
        if (e.OldValue is INotifyCollectionChanged oldCollection)
        {
            oldCollection.CollectionChanged -= owner.OnSourceChanged;
        }

        if (e.NewValue is INotifyCollectionChanged newCollection)
        {
            newCollection.CollectionChanged += owner.OnSourceChanged;
        }

        owner.OnContainedCollectionChanged(new(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>Forwards a notification from the contained collection.</summary>
    /// <param name="sender">The collection that raised the event.</param>
    /// <param name="e">The collection change data.</param>
    private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnContainedCollectionChanged(e);
    }
}
