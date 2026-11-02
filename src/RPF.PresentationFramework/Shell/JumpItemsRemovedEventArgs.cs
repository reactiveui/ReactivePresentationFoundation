// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Shell;

/// <summary>Provides the jump items that the user removed from the jump list.</summary>
public sealed class JumpItemsRemovedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="JumpItemsRemovedEventArgs"/> class with no removed items.</summary>
    public JumpItemsRemovedEventArgs()
    {
        RemovedItems = [];
    }

    /// <summary>Initializes a new instance of the <see cref="JumpItemsRemovedEventArgs"/> class.</summary>
    /// <param name="removedItems">The jump items that were removed.</param>
    public JumpItemsRemovedEventArgs(IList<JumpItem> removedItems)
    {
        RemovedItems = removedItems;
    }

    /// <summary>Gets the jump items that were removed.</summary>
    public IList<JumpItem> RemovedItems { get; }
}
