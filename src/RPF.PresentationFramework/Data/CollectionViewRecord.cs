// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Retains an owner's cached view, configuration version and currency initialization state.</summary>
/// <param name="view">The cached collection view.</param>
internal sealed class CollectionViewRecord(ICollectionView view)
{
    /// <summary>Identifies a view that has not received its owner's configuration.</summary>
    private const int UnconfiguredVersion = -1;

    /// <summary>Gets the cached collection view.</summary>
    internal ICollectionView View { get; } = view;

    /// <summary>Gets or sets the last successfully applied owner configuration version.</summary>
    internal int Version { get; set; } = UnconfiguredVersion;

    /// <summary>Gets whether currency initialization completed successfully.</summary>
    internal bool IsInitialized { get; private set; }

    /// <summary>Initializes currency and records success after application callbacks return.</summary>
    internal void InitializeView()
    {
        _ = View.MoveCurrentToFirst();
        IsInitialized = true;
    }
}
