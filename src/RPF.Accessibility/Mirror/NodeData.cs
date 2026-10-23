// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace RPF.Accessibility.Mirror;

/// <summary>
/// One accessible element as screen readers see it. The UI thread refreshes it from its peer and the D-Bus thread reads it, both under the
/// <see cref="NodeStore"/> lock. The struct lives in an array and callers work on it through a <c>ref</c> local, so the plain properties are
/// inlined to direct field access.
/// </summary>
internal record struct NodeData
{
    /// <summary>Gets or sets the peer this node mirrors. Only the UI thread reads it.</summary>
    public AutomationPeer? Peer { get; set; }

    /// <summary>Gets or sets the backend's own data for the node, such as an object path, made once when the slot is claimed.</summary>
    public object? Tag { get; set; }

    /// <summary>Gets or sets the slot of the parent, or -1 for the application root.</summary>
    public int Parent { get; set; }

    /// <summary>Gets the slots of the children in order. It is replaced, never edited, so a reader can keep it after the lock is released.</summary>
    public int[] Children { get; private set; }

    /// <summary>Gets or sets the accessible name.</summary>
    public string Name { get; set; }

    /// <summary>Gets or sets the accessible description.</summary>
    public string Description { get; set; }

    /// <summary>Gets or sets the automation identifier.</summary>
    public string AutomationId { get; set; }

    /// <summary>Gets or sets the class name of the element.</summary>
    public string ClassName { get; set; }

    /// <summary>Gets or sets the text a screen reader reads by character, or null when the element has none.</summary>
    public string? Text { get; set; }

    /// <summary>Gets or sets the kind of control the node is.</summary>
    public AutomationControlType ControlType { get; set; }

    /// <summary>Gets or sets the facts that refine the control type.</summary>
    public AccessibleNodeFlags Flags { get; set; }

    /// <summary>Gets or sets what is true of the node.</summary>
    public AccessibleStates States { get; set; }

    /// <summary>Gets or sets what a backend can ask of the node beyond the basics.</summary>
    public AccessibleCapabilities Capabilities { get; set; }

    /// <summary>Gets or sets the actions the node offers.</summary>
    public AccessibleActions Actions { get; set; }

    /// <summary>Gets or sets the distance of the node's left edge from its parent's, in pixels.</summary>
    public int X { get; set; }

    /// <summary>Gets or sets the distance of the node's top edge from its parent's, in pixels.</summary>
    public int Y { get; set; }

    /// <summary>Gets or sets the width in pixels.</summary>
    public int Width { get; set; }

    /// <summary>Gets or sets the height in pixels.</summary>
    public int Height { get; set; }

    /// <summary>Gets or sets the heading level, or 0.</summary>
    public int HeadingLevel { get; set; }

    /// <summary>Gets or sets the one-based position in a set, or 0.</summary>
    public int PositionInSet { get; set; }

    /// <summary>Gets or sets the size of the set, or 0.</summary>
    public int SetSize { get; set; }

    /// <summary>Gets or sets the live region setting: 0 off, 1 polite, 2 assertive.</summary>
    public int Live { get; set; }

    /// <summary>Gets or sets the caret offset in <see cref="Text"/>, or -1.</summary>
    public int Caret { get; set; }

    /// <summary>Gets or sets the offset where the selection starts.</summary>
    public int SelectionStart { get; set; }

    /// <summary>Gets or sets the offset after the last selected character.</summary>
    public int SelectionEnd { get; set; }

    /// <summary>Gets or sets the current value of a range element.</summary>
    public double Current { get; set; }

    /// <summary>Gets or sets the minimum of a range element.</summary>
    public double Minimum { get; set; }

    /// <summary>Gets or sets the maximum of a range element.</summary>
    public double Maximum { get; set; }

    /// <summary>Gets or sets the smallest step of a range element.</summary>
    public double Step { get; set; }

    /// <summary>Gets or sets the slot of the node that labels this one, or -1.</summary>
    public int LabelledBy { get; set; }

    /// <summary>Gets or sets the reuse counter, which makes a path from a released slot unknown instead of pointing at a new element.</summary>
    public int Generation { get; set; }

    /// <summary>Gets or sets the stamp of the reconcile pass that last saw this node, which finds removed children without a set.</summary>
    public int Stamp { get; set; }

    /// <summary>Gets or sets the pending refresh the UI thread owes this node.</summary>
    public RefreshKind Pending { get; set; }

    /// <summary>Gets or sets a value indicating whether the node was created in the pass that is still running, which sends the add event once it is read.</summary>
    public bool JustCreated { get; set; }

    /// <summary>Gets or sets a value indicating whether the slot holds a live node.</summary>
    public bool InUse { get; set; }

    /// <summary>Swaps in a new list of children. The old array is never edited, so a reader that kept it still sees a consistent list.</summary>
    /// <param name="children">The slots of the children in order.</param>
    internal void ReplaceChildren(int[] children) => Children = children;
}
