// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Navigation
{
    /// <summary>
    /// Journaling options for Frame
    /// </summary>
    [Serializable]
    public enum JournalOwnership
    {
        /// <summary>
        /// Whether or not this Frame will create and use its own journal depends on its parent.
        /// If the Frame is hosted by another Frame or a NavigationWindow, it behaves as though
        /// UseParentJournal was set. If it is not hosted by a Frame or NavigationWindow or all
        /// containing frames have the UsesParentJournal setting, this frame will use its own journal.
        /// Once a frame creates its own journal, switching to Automatic has no effect.
        /// </summary>
        Automatic = 0,

        /// <summary>
        /// The Frame has its own Journal which operates independent of the hosting container's
        /// journal (if it has one).
        /// </summary>
        OwnsJournal,

        /// <summary>
        /// The Frame's journal entries are merged into the hosting container's journal, if available.
        /// Otherwise navigations in this frame are not journaled.
        /// </summary>
        UsesParentJournal
    };
