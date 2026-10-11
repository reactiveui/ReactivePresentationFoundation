// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility.Mirror;

namespace RPF.Accessibility;

/// <summary>
/// What a platform accessibility backend gives the mirror, and what it receives. The mirror keeps the node table up to date on the UI thread;
/// a backend answers its platform's queries from that table on its own threads and turns these calls into its platform's events. Calls arrive
/// on the UI thread.
/// </summary>
internal interface IAccessibilityBackend
{
    /// <summary>Called once, before anything else, with the table the backend reads.</summary>
    /// <param name="store">The node table.</param>
    void Attach(NodeStore store);

    /// <summary>Makes the backend's own per-node data, such as an object path, when a node is created.</summary>
    /// <param name="id">The node's id, which stops naming a node once the slot is reused.</param>
    /// <param name="isRoot">Whether the node is the application root.</param>
    /// <returns>The data, kept on the node for the backend to read, or null.</returns>
    object? CreateTag(uint id, bool isRoot);

    /// <summary>Reports what a refresh found different on a node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="changes">The changes.</param>
    /// <param name="node">The node's data after the refresh.</param>
    void Changed(int slot, in AccessibleChangeSet changes, ref NodeData node);

    /// <summary>Reports that a child was added to or removed from a node.</summary>
    /// <param name="parentSlot">The parent.</param>
    /// <param name="added">Whether the child was added; otherwise it was removed.</param>
    /// <param name="index">The child's index among the parent's children.</param>
    /// <param name="childTag">The child's backend data.</param>
    void ChildrenChanged(int parentSlot, bool added, int index, object? childTag);

    /// <summary>Reports that the keyboard focus moved to a node.</summary>
    /// <param name="slot">The node.</param>
    void FocusMoved(int slot);

    /// <summary>Reports that a window became active or stopped being active.</summary>
    /// <param name="slot">The window.</param>
    /// <param name="active">Whether it is now active.</param>
    void WindowActivity(int slot, bool active);

    /// <summary>Reports that a window appeared or went away.</summary>
    /// <param name="slot">The window.</param>
    /// <param name="created">Whether the window was created; otherwise it was destroyed.</param>
    void WindowLifetime(int slot, bool created);

    /// <summary>Reports a message a screen reader should speak.</summary>
    /// <param name="slot">The node the message is about.</param>
    /// <param name="message">The message.</param>
    /// <param name="assertive">Whether the message interrupts speech.</param>
    void Announcement(int slot, string message, bool assertive);
}
