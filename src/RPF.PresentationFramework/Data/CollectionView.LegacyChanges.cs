// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Data;

#nullable disable annotations
/// <summary>Retains the protected compatibility members from the WPF collection-view contract.</summary>
public partial class CollectionView
{
    /// <summary>Gets whether source notifications may arrive outside the owning dispatcher.</summary>
    protected bool UpdatedOutsideDispatcher => AllowsCrossThreadChanges;

    /// <summary>Begins legacy change logging.</summary>
    /// <param name="args">The collection change notification.</param>
    [SuppressMessage("Design", "SST2310", Justification = "WPF retains this obsolete protected member for binary and source compatibility.")]
    [Obsolete("Replaced by OnAllowsCrossThreadChangesChanged")]
    protected virtual void OnBeginChangeLogging(NotifyCollectionChangedEventArgs args)
    {
    }

    /// <summary>Clears the pending collection changes.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "WPF retains this obsolete protected member for binary and source compatibility.")]
    [Obsolete("Replaced by ClearPendingChanges")]
    protected void ClearChangeLog() => ClearPendingChanges();
}
