// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Describes the outcome of a GTK folder navigation reconciliation.</summary>
internal enum GtkFolderNavigationResult
{
    /// <summary>No stale selection was replaced.</summary>
    Unchanged,

    /// <summary>The current folder replaces the stale selection.</summary>
    Reconciled,

    /// <summary>A newer chooser state superseded the capture.</summary>
    Superseded,
}
