// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort SelectionChangedEventArgsParityV1260); license: third-party/dotnet-wpf/LICENSE.TXT.
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides the items added to and removed from a selection.</summary>
public class SelectionChangedEventArgs : RoutedEventArgs
{
    /// <summary>The snapshot of added items.</summary>
    private readonly object[] _addedItems;

    /// <summary>The snapshot of removed items.</summary>
    private readonly object[] _removedItems;

    /// <summary>Initializes a new instance of the <see cref="SelectionChangedEventArgs"/> class.</summary>
    /// <param name="id">The routed event identifier.</param>
    /// <param name="removedItems">The items removed from the selection.</param>
    /// <param name="addedItems">The items added to the selection.</param>
    [SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Preserves the canonical WPF constructor parameter name id.")]
    public SelectionChangedEventArgs(RoutedEvent id, IList removedItems, IList addedItems)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(removedItems);
        ArgumentNullException.ThrowIfNull(addedItems);
        RoutedEvent = id;
        _removedItems = new object[removedItems.Count];
        removedItems.CopyTo(_removedItems, 0);
        _addedItems = new object[addedItems.Count];
        addedItems.CopyTo(_addedItems, 0);
    }

    /// <summary>Gets the snapshot of items removed from the selection.</summary>
    public IList RemovedItems => _removedItems;

    /// <summary>Gets the snapshot of items added to the selection.</summary>
    public IList AddedItems => _addedItems;

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (SelectionChangedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

#nullable restore annotations
