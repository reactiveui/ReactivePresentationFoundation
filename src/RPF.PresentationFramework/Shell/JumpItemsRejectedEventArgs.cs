// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Windows.Shell;

/// <summary>Provides the jump items that the taskbar rejected, with the reason for each.</summary>
public sealed class JumpItemsRejectedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="JumpItemsRejectedEventArgs"/> class with no rejected items.</summary>
    public JumpItemsRejectedEventArgs()
    {
        RejectedItems = [];
        RejectionReasons = [];
    }

    /// <summary>Initializes a new instance of the <see cref="JumpItemsRejectedEventArgs"/> class.</summary>
    /// <param name="rejectedItems">The jump items that were rejected.</param>
    /// <param name="rejectionReasons">The reason for each rejected item, in the same order.</param>
    public JumpItemsRejectedEventArgs(IList<JumpItem> rejectedItems, IList<JumpItemRejectionReason> rejectionReasons)
    {
        RejectedItems = rejectedItems;
        RejectionReasons = rejectionReasons;
    }

    /// <summary>Gets the jump items that were rejected.</summary>
    public IList<JumpItem> RejectedItems { get; }

    /// <summary>Gets the reason for each rejected item, in the same order as <see cref="RejectedItems"/>.</summary>
    public IList<JumpItemRejectionReason> RejectionReasons { get; }
}
