// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation.Automation;

namespace System.Windows;

/// <summary>Provides a read-only collection of application or owned windows.</summary>
public sealed class WindowCollection : ICollection
{
    /// <summary>Stores registered windows.</summary>
    private readonly ArrayList _items = new(1);

    /// <summary>Stores a stable enumeration snapshot until the collection changes.</summary>
    private Window[] _snapshot = [];

    /// <summary>Gets the number of windows.</summary>
    public int Count => _items.Count;

    /// <summary>Gets whether access is synchronized.</summary>
    public bool IsSynchronized => false;

    /// <summary>Gets the synchronization root.</summary>
    public object SyncRoot => _items.SyncRoot;

    /// <summary>Gets the window at the specified index.</summary>
    /// <param name="index">The zero-based index.</param>
    public Window this[int index] => (Window)_items[index]!;

    /// <summary>Copies the windows to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The first destination index.</param>
    public void CopyTo(Array array, int index) => _items.CopyTo(array, index);

    /// <summary>Copies the windows to a typed array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The first destination index.</param>
#nullable disable annotations
    public void CopyTo(Window[] array, int index) => _items.CopyTo(array, index);
#nullable restore annotations

    /// <summary>Returns the window enumerator.</summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator GetEnumerator() => _items.GetEnumerator();

    /// <summary>Registers a completed window.</summary>
    /// <param name="window">The window.</param>
    internal void Add(Window window)
    {
        if (_items.Contains(window))
        {
            return;
        }

        _ = _items.Add(window);
        UpdateSnapshot();
        AutomationPeerObservers.NotifyRootsChanged();
    }

    /// <summary>Removes a closed window.</summary>
    /// <param name="window">The window.</param>
    internal void Remove(Window window)
    {
        var index = _items.IndexOf(window);
        if (index < 0)
        {
            return;
        }

        _items.RemoveAt(index);
        UpdateSnapshot();
        AutomationPeerObservers.NotifyRootsChanged();
    }

    /// <summary>Returns an enumeration safe against close callbacks.</summary>
    /// <returns>The stable windows.</returns>
    internal Window[] Snapshot() => _snapshot;

    /// <summary>Publishes a typed snapshot for iteration across window callbacks.</summary>
    private void UpdateSnapshot()
    {
        if (_items.Count == 0)
        {
            _snapshot = [];
            return;
        }

        var snapshot = new Window[_items.Count];
        _items.CopyTo(snapshot, 0);
        _snapshot = snapshot;
    }
}
