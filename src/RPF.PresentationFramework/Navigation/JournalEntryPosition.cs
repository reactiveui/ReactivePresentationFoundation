// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Navigation;

/// <summary>Specifies the position in navigation history of a piece of content with respect to current content. <c>System.Windows.Navigation.JournalEntryPosition</c> is used by
/// <c>System.Windows.Navigation.JournalEntryUnifiedViewConverter</c>.</summary>
public enum JournalEntryPosition
{
    /// <summary>Content is in back navigation history relative to current content.</summary>
    Back = 0,

    /// <summary>Content is the current content.</summary>
    Current = 1,

    /// <summary>Content is in forward navigation history with respect to current content.</summary>
    Forward = 2,
}
