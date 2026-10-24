// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Retains an owner's cached view and its lazy currency initialization state.</summary>
/// <param name="view">The cached collection view.</param>
internal sealed class CollectionViewRecord(ICollectionView view)
{
    /// <summary>Gets the cached collection view.</summary>
    internal ICollectionView View { get; } = view;

    /// <summary>Gets whether currency initialization completed successfully.</summary>
    internal bool IsInitialized { get; private set; }

    /// <summary>Initializes currency and records success after application callbacks return.</summary>
    internal void InitializeView()
    {
        _ = View.MoveCurrentToFirst();
        IsInitialized = true;
    }
}
