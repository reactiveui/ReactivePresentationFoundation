// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Navigation;

/// <summary>Specifies whether a <c>System.Windows.Controls.Frame</c> uses its own journal. <c>System.Windows.Navigation.JournalOwnership</c> is used by the
/// <c>System.Windows.Controls.Frame.JournalOwnership</c> property.</summary>
[Serializable]
public enum JournalOwnership
{
    /// <summary>Whether or not this <c>System.Windows.Controls.Frame</c> will create and use its own journal depends on its parent.</summary>
    Automatic = 0,

    /// <summary>The <c>System.Windows.Controls.Frame</c> maintains its own journal.</summary>
    OwnsJournal = 1,

    /// <summary>The <c>System.Windows.Controls.Frame</c> uses the journal of the next available navigation host up the content tree, if available. Otherwise, navigation history is not
    /// maintained for the <c>System.Windows.Controls.Frame</c>.</summary>
    UsesParentJournal = 2,
}
