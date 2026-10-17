// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Controls.Primitives;

#nullable disable annotations

/// <summary>Provides data for changes to an item container generator's items.</summary>
public class ItemsChangedEventArgs : EventArgs
{
    /// <summary>Stores the collection action.</summary>
    private readonly NotifyCollectionChangedAction _action;

    /// <summary>Stores the current generator position.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1456", Justification = "Read-only storage preserves the event payload snapshot.")]
    private readonly GeneratorPosition _position;

    /// <summary>Stores the previous generator position.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1456", Justification = "Read-only storage preserves the event payload snapshot.")]
    private readonly GeneratorPosition _oldPosition;

    /// <summary>Stores the number of items.</summary>
    private readonly int _itemCount;

    /// <summary>Stores the number of UI elements.</summary>
    private readonly int _itemUICount;

    /// <summary>Initializes a new instance of the <see cref="ItemsChangedEventArgs"/> class.</summary>
    /// <param name="action">The collection action.</param>
    /// <param name="position">The current position.</param>
    /// <param name="oldPosition">The previous position.</param>
    /// <param name="itemCount">The item count.</param>
    /// <param name="itemUICount">The UI element count.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit payload getter metadata.")]
    internal ItemsChangedEventArgs(NotifyCollectionChangedAction action, GeneratorPosition position, GeneratorPosition oldPosition, int itemCount, int itemUICount)
    {
        _action = action;
        _position = position;
        _oldPosition = oldPosition;
        _itemCount = itemCount;
        _itemUICount = itemUICount;
    }

    /// <summary>Initializes a new instance of the <see cref="ItemsChangedEventArgs"/> class.</summary>
    /// <param name="action">The collection action.</param>
    /// <param name="position">The current position.</param>
    /// <param name="itemCount">The item count.</param>
    /// <param name="itemUICount">The UI element count.</param>
    internal ItemsChangedEventArgs(NotifyCollectionChangedAction action, GeneratorPosition position, int itemCount, int itemUICount)
        : this(action, position, new GeneratorPosition(-1, 0), itemCount, itemUICount)
    {
    }

    /// <summary>Gets the collection action.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public NotifyCollectionChangedAction Action => _action;

    /// <summary>Gets the current generator position.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public GeneratorPosition Position => _position;

    /// <summary>Gets the previous generator position.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public GeneratorPosition OldPosition => _oldPosition;

    /// <summary>Gets the number of items involved.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public int ItemCount => _itemCount;

    /// <summary>Gets the number of UI elements involved.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public int ItemUICount => _itemUICount;
}

/// <summary>Handles an event that reports changes to a generator's items.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical WPF delegate name.")]
public delegate void ItemsChangedEventHandler(object sender, ItemsChangedEventArgs e);
