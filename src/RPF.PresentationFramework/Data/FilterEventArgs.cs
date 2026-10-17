// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Provides data for a collection view filter event.</summary>
public class FilterEventArgs : EventArgs
{
    /// <summary>Stores the item being tested.</summary>
    private readonly object _item;

    /// <summary>Stores whether the item passes the filter.</summary>
    private bool _accepted;

    /// <summary>Initializes a new instance of the <see cref="FilterEventArgs"/> class.</summary>
    /// <param name="item">The item to test.</param>
    internal FilterEventArgs(object item)
    {
        _item = item;
        _accepted = true;
    }

    /// <summary>Gets the item being tested by the filter.</summary>
    public object Item => _item;

    /// <summary>Gets or sets a value indicating whether the item passes the filter.</summary>
    public bool Accepted
    {
        get => _accepted;
        set => _accepted = value;
    }
}

#nullable restore annotations
