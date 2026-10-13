// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Coordinates retained item containers independently of control inheritance.</summary>
internal sealed class ItemContainerCoordinator
{
    /// <summary>Stores the visual host.</summary>
    private readonly StackPanel _host;

    /// <summary>Stores the container factory.</summary>
    private readonly Func<DependencyObject> _create;

    /// <summary>Stores the item ownership predicate.</summary>
    private readonly Func<object, bool> _isOwn;

    /// <summary>Stores the preparation callback.</summary>
    private readonly Action<DependencyObject, object> _prepare;

    /// <summary>Stores the clearing callback.</summary>
    private readonly Action<DependencyObject, object> _clear;

    /// <summary>Stores the committed item and container pairs.</summary>
    private List<Entry> _entries = [];

    /// <summary>Initializes a new instance of the <see cref="ItemContainerCoordinator"/> class.</summary>
    /// <param name="host">The visual host.</param>
    /// <param name="create">The container factory.</param>
    /// <param name="isOwn">The ownership predicate.</param>
    /// <param name="prepare">The preparation callback.</param>
    /// <param name="clear">The clearing callback.</param>
    internal ItemContainerCoordinator(StackPanel host, Func<DependencyObject> create, Func<object, bool> isOwn, Action<DependencyObject, object> prepare, Action<DependencyObject, object> clear)
    {
        _host = host;
        _create = create;
        _isOwn = isOwn;
        _prepare = prepare;
        _clear = clear;
    }

    /// <summary>Stages containers and commits a validated visual order.</summary>
    /// <param name="items">The source snapshot.</param>
    /// <param name="refresh">Whether retained containers require preparation.</param>
    internal void Update(object?[] items, bool refresh)
    {
        var retained = new HashSet<Entry>(ReferenceEqualityComparer.Instance);
        var visuals = new HashSet<UIElement>(ReferenceEqualityComparer.Instance);
        var next = StageEntries(items, retained, visuals);
        PrepareEntries(next, retained, refresh);
        CommitEntries(next, retained, visuals);
    }

    /// <summary>Releases removed realized containers before item change callbacks.</summary>
    /// <param name="items">The current source snapshot.</param>
    internal void RemoveMissing(object?[] items)
    {
        var matched = new bool[items.Length];
        for (var index = _entries.Count - 1; index >= 0; index--)
        {
            var entry = _entries[index];
            if (TryMatchItem(items, matched, entry.Item))
            {
                continue;
            }

            ClearEntry(entry);
            _ = _host.Children.Remove(entry.Container);
            _entries.RemoveAt(index);
        }
    }

    /// <summary>Consumes one occurrence of an item in a source snapshot.</summary>
    /// <param name="items">The source snapshot.</param>
    /// <param name="matched">The consumed occurrences.</param>
    /// <param name="item">The represented item.</param>
    /// <returns>Whether a matching occurrence remains.</returns>
    private static bool TryMatchItem(object?[] items, bool[] matched, object? item)
    {
        for (var index = 0; index < items.Length; index++)
        {
            if (!matched[index] && ReferenceEquals(items[index], item))
            {
                matched[index] = true;
                return true;
            }
        }

        return false;
    }

    /// <summary>Stages container identities without changing the committed visual order.</summary>
    /// <param name="items">The source snapshot.</param>
    /// <param name="retained">The reused entries.</param>
    /// <param name="visuals">The unique staged containers.</param>
    /// <returns>The staged entries.</returns>
    private List<Entry> StageEntries(object?[] items, HashSet<Entry> retained, HashSet<UIElement> visuals)
    {
        var next = new List<Entry>(items.Length);
        foreach (var item in items)
        {
            var entry = FindRetainedEntry(item, retained);

            // The WPF hook signatures accept null items at runtime.
            entry ??= new(item, (_isOwn(item!) ? item : _create()) as UIElement ?? throw new InvalidOperationException("An item container must be a UIElement."));
            if (!visuals.Add(entry.Container))
            {
                throw new InvalidOperationException("An item container cannot represent multiple items.");
            }

            ValidateContainer(entry.Container, retained.Contains(entry));
            next.Add(entry);
        }

        return next;
    }

    /// <summary>Finds an unused committed entry for an item occurrence.</summary>
    /// <param name="item">The source item.</param>
    /// <param name="retained">The reused entries.</param>
    /// <returns>The matching entry, if present.</returns>
    private Entry? FindRetainedEntry(object? item, HashSet<Entry> retained)
    {
        foreach (var previous in _entries)
        {
            if (!retained.Contains(previous) && ReferenceEquals(previous.Item, item))
            {
                _ = retained.Add(previous);
                return previous;
            }
        }

        return null;
    }

    /// <summary>Prepares staged entries while retaining the committed host on failure.</summary>
    /// <param name="next">The staged entries.</param>
    /// <param name="retained">The reused entries.</param>
    /// <param name="refresh">Whether reused entries require preparation.</param>
    private void PrepareEntries(List<Entry> next, HashSet<Entry> retained, bool refresh)
    {
        var prepared = new List<Entry>();
        try
        {
            foreach (var entry in next)
            {
                if (!refresh && retained.Contains(entry))
                {
                    continue;
                }

                var isRetained = retained.Contains(entry);
                if (!isRetained)
                {
                    prepared.Add(entry);
                }

                PrepareEntry(entry, isRetained);
            }
        }
        catch
        {
            foreach (var entry in prepared)
            {
                ClearEntry(entry);
            }

            throw;
        }
    }

    /// <summary>Initializes a container's item context before the preparation hook.</summary>
    /// <param name="entry">The staged entry.</param>
    /// <param name="retained">Whether the entry is committed.</param>
    private void PrepareEntry(Entry entry, bool retained)
    {
        if (!ReferenceEquals(entry.Item, entry.Container) && entry.Container is FrameworkElement element)
        {
            if (element is ContentControl contentContainer)
            {
                contentContainer.PrepareItemContext(entry.Item);
            }
            else
            {
                element.DataContext = entry.Item;
            }
        }

        _prepare(entry.Container, entry.Item!);
        ValidateContainer(entry.Container, retained);
        if (retained || entry.Container is not ContentControl content)
        {
            return;
        }

        content.StageItemVisual();
    }

    /// <summary>Clears a container and releases generated item context.</summary>
    /// <param name="entry">The released container and item.</param>
    private void ClearEntry(Entry entry)
    {
        _clear(entry.Container, entry.Item!);
        if (ReferenceEquals(entry.Item, entry.Container) || entry.Container is not FrameworkElement element)
        {
            return;
        }

        if (element is ContentControl content)
        {
            content.ClearItemContext();
        }
        else if (!ReferenceEquals(element.DataContext, ContentControl.DisconnectedItem))
        {
            element.DataContext = ContentControl.DisconnectedItem;
        }
    }

    /// <summary>Commits validated containers and releases removed entries.</summary>
    /// <param name="next">The staged entries.</param>
    /// <param name="retained">The reused entries.</param>
    /// <param name="visuals">The staged visual identities.</param>
    private void CommitEntries(List<Entry> next, HashSet<Entry> retained, HashSet<UIElement> visuals)
    {
        foreach (var entry in _entries)
        {
            if (!retained.Contains(entry))
            {
                ClearEntry(entry);
            }
        }

        for (var index = _host.Children.Count - 1; index >= 0; index--)
        {
            if (!visuals.Contains(_host.Children[index]))
            {
                _host.Children.RemoveAt(index);
            }
        }

        for (var index = 0; index < next.Count; index++)
        {
            var container = next[index].Container;
            if (index < _host.Children.Count && ReferenceEquals(_host.Children[index], container))
            {
                continue;
            }

            var previousIndex = _host.Children.IndexOf(container);
            if (previousIndex >= 0)
            {
                _host.Children.RemoveAt(previousIndex);
            }

            _host.Children.Insert(index, container);
        }

        _entries = next;
    }

    /// <summary>Validates ownership and cycle constraints before visual changes.</summary>
    /// <param name="container">The staged container.</param>
    /// <param name="retained">Whether this is a committed container.</param>
    private void ValidateContainer(UIElement container, bool retained)
    {
        container.VerifyAccess();
        if (container.VisualParent is not null && !(retained && ReferenceEquals(container.VisualParent, _host)))
        {
            throw new InvalidOperationException("An item container already has a visual parent.");
        }

        for (Visual? ancestor = _host; ancestor is not null; ancestor = ancestor.VisualParent)
        {
            if (ReferenceEquals(ancestor, container))
            {
                throw new InvalidOperationException("An item container cannot contain its owner.");
            }
        }
    }

    /// <summary>Stores a committed item and its visual container.</summary>
    /// <param name="Item">The represented item.</param>
    /// <param name="Container">The visual container.</param>
    private sealed record Entry(object? Item, UIElement Container);
}
