// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/JumpList.cs.
using System.Collections.Generic;

namespace System.Windows.Shell;

#nullable disable annotations

/// <summary>Provides the jump items that the taskbar rejected, with the reason for each.</summary>
public sealed class JumpItemsRejectedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="JumpItemsRejectedEventArgs"/> class with no rejected items.</summary>
    public JumpItemsRejectedEventArgs()
        : this(null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="JumpItemsRejectedEventArgs"/> class.</summary>
    /// <param name="rejectedItems">The jump items that were rejected.</param>
    /// <param name="reasons">The reason for each rejected item, in the same order.</param>
    /// <exception cref="ArgumentException">Only one of the lists is null, or the lists differ in length.</exception>
    public JumpItemsRejectedEventArgs(IList<JumpItem> rejectedItems, IList<JumpItemRejectionReason> reasons)
    {
        var mismatch = rejectedItems is null ? reasons is not null : reasons is null || rejectedItems.Count != reasons.Count;
        if (mismatch)
        {
            throw new ArgumentException("The count of rejected items doesn't match the count of the reasons for rejection.");
        }

        // The handler must not change what was rejected, so it gets read-only copies.
        RejectedItems = rejectedItems is null ? new List<JumpItem>().AsReadOnly() : new List<JumpItem>(rejectedItems).AsReadOnly();
        RejectionReasons = reasons is null ? new List<JumpItemRejectionReason>().AsReadOnly() : new List<JumpItemRejectionReason>(reasons).AsReadOnly();
    }

    /// <summary>Gets the jump items that were rejected.</summary>
    public IList<JumpItem> RejectedItems { get; }

    /// <summary>Gets the reason for each rejected item, in the same order as <see cref="RejectedItems"/>.</summary>
    public IList<JumpItemRejectionReason> RejectionReasons { get; }
}

#nullable restore annotations
