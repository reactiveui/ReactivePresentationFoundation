// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Controls;

/// <summary>Receives collection changes delivered through the weak event pattern.</summary>
public sealed partial class ItemContainerGenerator : IWeakEventListener
{
    /// <inheritdoc/>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        if (managerType != typeof(CollectionChangedEventManager) || e is not NotifyCollectionChangedEventArgs change)
        {
            return false;
        }

        NotifyItemsChanged(change);
        return true;
    }
}
