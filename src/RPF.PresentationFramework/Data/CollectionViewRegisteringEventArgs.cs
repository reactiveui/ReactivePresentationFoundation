// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Provides data for a collection-view registration notification.</summary>
public class CollectionViewRegisteringEventArgs : EventArgs
{
    /// <summary>Stores the registered collection view.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field used by parity checks.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field used by parity checks.")]
    private CollectionView _view;

    /// <summary>Initializes a new instance of the <see cref="CollectionViewRegisteringEventArgs"/> class.</summary>
    /// <param name="view">The registered collection view.</param>
    internal CollectionViewRegisteringEventArgs(CollectionView view)
    {
        _view = view;
    }

    /// <summary>Gets the registered collection view.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "An explicit getter preserves canonical metadata without compiler-generated accessor attributes.")]
    public CollectionView CollectionView
    {
        get { return _view; }
    }
}
