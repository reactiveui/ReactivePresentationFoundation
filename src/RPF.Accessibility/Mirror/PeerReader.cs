// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace RPF.Accessibility.Mirror;

/// <summary>Reads a peer into node data and finds what differs from the data a node already holds.</summary>
internal static class PeerReader
{
    /// <summary>Reads everything a screen reader asks about a peer. The peer calls run on the UI thread, outside any lock.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="context">The surroundings of the node.</param>
    /// <param name="fresh">The node data to fill; only the fields that come from the peer are written.</param>
    /// <returns>The facts that are not part of the node data.</returns>
    internal static ReadOutcome Read(AutomationPeer peer, in ReadContext context, ref NodeData fresh)
    {
        var patterns = PatternSet.Of(peer);
        var isDialog = peer.IsDialog();
        fresh.ControlType = peer.GetAutomationControlType();
        fresh.Name = peer.GetName();
        fresh.Description = peer.GetHelpText();
        fresh.AutomationId = peer.GetAutomationId();
        fresh.ClassName = peer.GetClassName();
        fresh.HeadingLevel = (int)peer.GetHeadingLevel();
        fresh.PositionInSet = Math.Max(peer.GetPositionInSet(), 0);
        fresh.SetSize = Math.Max(peer.GetSizeOfSet(), 0);
        fresh.Live = (int)peer.GetLiveSetting();
        fresh.Flags = FlagsOf(peer, isDialog, fresh.HeadingLevel, in patterns);

        ReadText(peer, in patterns, ref fresh);
        ReadRange(patterns.Range, ref fresh);
        fresh.Actions = AccessibleActionTable.OfferedBy(in patterns);
        fresh.Capabilities = CapabilitiesOf(ref fresh, in patterns);
        fresh.States = PeerStates(peer, isDialog) | PatternStates(ref fresh, in patterns);
        return ReadBounds(peer, in context, ref fresh);
    }

    /// <summary>Copies the fresh data over a node and reports what changed. The caller holds the store lock.</summary>
    /// <param name="node">The node.</param>
    /// <param name="fresh">The data read from the peer.</param>
    /// <returns>The changes.</returns>
    internal static AccessibleChangeSet Apply(ref NodeData node, ref NodeData fresh)
    {
        // The active bit belongs to the window tracker, so a refresh never turns it off.
        var states = (fresh.States & ~AccessibleStates.Active) | (node.States & AccessibleStates.Active);
        var kinds = DiffLabels(ref node, ref fresh) | DiffGeometry(ref node, ref fresh) | DiffContent(ref node, ref fresh);
        kinds |= node.States != states ? AccessibleChangeKinds.States : AccessibleChangeKinds.None;
        var changes = new AccessibleChangeSet(kinds, node.States, node.Text, node.Caret);
        CopyLabels(ref node, ref fresh);
        CopyContent(ref node, ref fresh);
        node.States = states;
        node.X = fresh.X;
        node.Y = fresh.Y;
        node.Width = fresh.Width;
        node.Height = fresh.Height;
        return changes;
    }

    /// <summary>Compares two doubles exactly, which is what change detection needs.</summary>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    /// <returns>Whether they have the same bits.</returns>
    private static bool SameBits(double first, double second) => BitConverter.DoubleToInt64Bits(first) == BitConverter.DoubleToInt64Bits(second);

    /// <summary>Compares the names, role and attributes of two reads.</summary>
    /// <param name="node">The node.</param>
    /// <param name="fresh">The new data.</param>
    /// <returns>The kinds that differ.</returns>
    private static AccessibleChangeKinds DiffLabels(ref NodeData node, ref NodeData fresh)
    {
        var kinds = AccessibleChangeKinds.None;
        kinds |= string.Equals(node.Name, fresh.Name, StringComparison.Ordinal) ? AccessibleChangeKinds.None : AccessibleChangeKinds.Name;
        kinds |= string.Equals(node.Description, fresh.Description, StringComparison.Ordinal) ? AccessibleChangeKinds.None : AccessibleChangeKinds.Description;
        kinds |= node.ControlType == fresh.ControlType && node.Flags == fresh.Flags ? AccessibleChangeKinds.None : AccessibleChangeKinds.Role;
        kinds |= node.Capabilities == fresh.Capabilities && node.Actions == fresh.Actions ? AccessibleChangeKinds.None : AccessibleChangeKinds.Capabilities;
        return kinds | DiffAttributes(ref node, ref fresh);
    }

    /// <summary>Compares the attributes of two reads.</summary>
    /// <param name="node">The node.</param>
    /// <param name="fresh">The new data.</param>
    /// <returns>Attributes when any differ.</returns>
    private static AccessibleChangeKinds DiffAttributes(ref NodeData node, ref NodeData fresh)
    {
        var same = node.HeadingLevel == fresh.HeadingLevel
            && node.PositionInSet == fresh.PositionInSet
            && node.SetSize == fresh.SetSize
            && node.Live == fresh.Live
            && string.Equals(node.AutomationId, fresh.AutomationId, StringComparison.Ordinal)
            && string.Equals(node.ClassName, fresh.ClassName, StringComparison.Ordinal);
        return same ? AccessibleChangeKinds.None : AccessibleChangeKinds.Attributes;
    }

    /// <summary>Compares the position and size of two reads.</summary>
    /// <param name="node">The node.</param>
    /// <param name="fresh">The new data.</param>
    /// <returns>Bounds when any differ.</returns>
    private static AccessibleChangeKinds DiffGeometry(ref NodeData node, ref NodeData fresh) =>
        node.X == fresh.X && node.Y == fresh.Y && node.Width == fresh.Width && node.Height == fresh.Height ? AccessibleChangeKinds.None : AccessibleChangeKinds.Bounds;

    /// <summary>Compares the text, caret, selection and range of two reads.</summary>
    /// <param name="node">The node.</param>
    /// <param name="fresh">The new data.</param>
    /// <returns>The kinds that differ.</returns>
    private static AccessibleChangeKinds DiffContent(ref NodeData node, ref NodeData fresh)
    {
        var kinds = AccessibleChangeKinds.None;
        kinds |= string.Equals(node.Text, fresh.Text, StringComparison.Ordinal) ? AccessibleChangeKinds.None : AccessibleChangeKinds.Text;
        kinds |= node.Caret == fresh.Caret ? AccessibleChangeKinds.None : AccessibleChangeKinds.Caret;
        kinds |= node.SelectionStart == fresh.SelectionStart && node.SelectionEnd == fresh.SelectionEnd ? AccessibleChangeKinds.None : AccessibleChangeKinds.Selection;
        var sameRange = SameBits(node.Current, fresh.Current) && SameBits(node.Minimum, fresh.Minimum) && SameBits(node.Maximum, fresh.Maximum) && SameBits(node.Step, fresh.Step);
        return kinds | (sameRange ? AccessibleChangeKinds.None : AccessibleChangeKinds.Value);
    }

    /// <summary>Copies the names, role and attributes.</summary>
    /// <param name="node">The node.</param>
    /// <param name="fresh">The new data.</param>
    private static void CopyLabels(ref NodeData node, ref NodeData fresh)
    {
        node.Name = fresh.Name;
        node.Description = fresh.Description;
        node.AutomationId = fresh.AutomationId;
        node.ClassName = fresh.ClassName;
        node.ControlType = fresh.ControlType;
        node.Flags = fresh.Flags;
        node.Capabilities = fresh.Capabilities;
        node.Actions = fresh.Actions;
        node.HeadingLevel = fresh.HeadingLevel;
        node.PositionInSet = fresh.PositionInSet;
        node.SetSize = fresh.SetSize;
        node.Live = fresh.Live;
    }

    /// <summary>Copies the text, caret, selection and range.</summary>
    /// <param name="node">The node.</param>
    /// <param name="fresh">The new data.</param>
    private static void CopyContent(ref NodeData node, ref NodeData fresh)
    {
        node.Text = fresh.Text;
        node.Caret = fresh.Caret;
        node.SelectionStart = fresh.SelectionStart;
        node.SelectionEnd = fresh.SelectionEnd;
        node.Current = fresh.Current;
        node.Minimum = fresh.Minimum;
        node.Maximum = fresh.Maximum;
        node.Step = fresh.Step;
    }

    /// <summary>Reads the bounds of a peer into node data, relative to the parent.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="context">The surroundings of the node.</param>
    /// <param name="fresh">The node data to fill.</param>
    /// <returns>The outcome, with the screen position and the labeling peer.</returns>
    private static ReadOutcome ReadBounds(AutomationPeer peer, in ReadContext context, ref NodeData fresh)
    {
        var bounds = peer.GetBoundingRectangle();
        var absoluteX = context.ParentX;
        var absoluteY = context.ParentY;
        fresh.Width = 0;
        fresh.Height = 0;
        if (!bounds.IsEmpty)
        {
            absoluteX = context.OriginX + (int)Math.Round(bounds.X);
            absoluteY = context.OriginY + (int)Math.Round(bounds.Y);
            fresh.Width = (int)Math.Round(bounds.Width);
            fresh.Height = (int)Math.Round(bounds.Height);
        }

        fresh.X = absoluteX - context.ParentX;
        fresh.Y = absoluteY - context.ParentY;
        return new(absoluteX, absoluteY, peer.GetLabeledBy());
    }

    /// <summary>Reads the text, caret and selection.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="patterns">The patterns the peer supports.</param>
    /// <param name="fresh">The node data to fill.</param>
    private static void ReadText(AutomationPeer peer, in PatternSet patterns, ref NodeData fresh)
    {
        fresh.Caret = -1;
        fresh.SelectionStart = 0;
        fresh.SelectionEnd = 0;
        if (patterns.Caret is { } caret)
        {
            fresh.Text = caret.Text;
            fresh.Caret = caret.CaretOffset;
            fresh.SelectionStart = caret.SelectionStart;
            fresh.SelectionEnd = caret.SelectionStart + caret.SelectionLength;
            return;
        }

        if (fresh.ControlType == AutomationControlType.Text)
        {
            fresh.Text = fresh.Name;
            return;
        }

        fresh.Text = patterns.Value is not null && !peer.IsPassword() ? patterns.Value.Value : null;
    }

    /// <summary>Reads the range of a range element.</summary>
    /// <param name="range">The range provider, or null.</param>
    /// <param name="fresh">The node data to fill.</param>
    private static void ReadRange(IRangeValueProvider? range, ref NodeData fresh)
    {
        fresh.Current = range?.Value ?? 0;
        fresh.Minimum = range?.Minimum ?? 0;
        fresh.Maximum = range?.Maximum ?? 0;
        fresh.Step = range?.SmallChange ?? 0;
    }

    /// <summary>Works out the facts that refine the control type.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="isDialog">Whether the peer is a dialog.</param>
    /// <param name="headingLevel">The heading level, or 0.</param>
    /// <param name="patterns">The patterns the peer supports.</param>
    /// <returns>The flags.</returns>
    private static AccessibleNodeFlags FlagsOf(AutomationPeer peer, bool isDialog, int headingLevel, in PatternSet patterns)
    {
        var flags = AccessibleNodeFlags.None;
        flags |= peer.IsPassword() ? AccessibleNodeFlags.Password : AccessibleNodeFlags.None;
        flags |= isDialog ? AccessibleNodeFlags.Dialog : AccessibleNodeFlags.None;
        flags |= patterns.Toggle is not null ? AccessibleNodeFlags.Checkable : AccessibleNodeFlags.None;
        flags |= headingLevel > 0 ? AccessibleNodeFlags.Heading : AccessibleNodeFlags.None;
        return flags;
    }

    /// <summary>Works out what a backend can ask of a node beyond the basics.</summary>
    /// <param name="node">The node data read so far.</param>
    /// <param name="patterns">The patterns the peer supports.</param>
    /// <returns>The capabilities.</returns>
    private static AccessibleCapabilities CapabilitiesOf(ref NodeData node, in PatternSet patterns)
    {
        var capabilities = AccessibleCapabilities.None;
        capabilities |= node.Actions != AccessibleActions.None ? AccessibleCapabilities.Actions : AccessibleCapabilities.None;
        capabilities |= node.Text is not null ? AccessibleCapabilities.Text : AccessibleCapabilities.None;
        capabilities |= patterns.Caret is not null && patterns.Value is { IsReadOnly: false } ? AccessibleCapabilities.EditableText : AccessibleCapabilities.None;
        capabilities |= patterns.Range is not null ? AccessibleCapabilities.RangeValue : AccessibleCapabilities.None;
        capabilities |= patterns.Selection is not null ? AccessibleCapabilities.Selection : AccessibleCapabilities.None;
        return capabilities;
    }

    /// <summary>Works out the states that come from the peer itself.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="isDialog">Whether the peer is a dialog.</param>
    /// <returns>The state set.</returns>
    private static AccessibleStates PeerStates(AutomationPeer peer, bool isDialog)
    {
        var states = AccessibleStates.None;
        states |= peer.IsEnabled() ? AccessibleStates.Enabled : AccessibleStates.None;
        states |= peer.IsOffscreen() ? AccessibleStates.None : AccessibleStates.Showing;
        states |= peer.IsKeyboardFocusable() ? AccessibleStates.Focusable : AccessibleStates.None;
        states |= peer.HasKeyboardFocus() ? AccessibleStates.Focused : AccessibleStates.None;
        states |= peer.IsRequiredForForm() ? AccessibleStates.Required : AccessibleStates.None;
        states |= isDialog ? AccessibleStates.Modal : AccessibleStates.None;
        return states | OrientationState(peer.GetOrientation());
    }

    /// <summary>Works out the states that come from the patterns a peer supports.</summary>
    /// <param name="node">The node data read so far.</param>
    /// <param name="patterns">The patterns the peer supports.</param>
    /// <returns>The state set.</returns>
    private static AccessibleStates PatternStates(ref NodeData node, in PatternSet patterns)
    {
        var states = AccessibleStates.None;
        states |= patterns.Toggle is null ? AccessibleStates.None : ToggleStates(patterns.Toggle.ToggleState);
        states |= patterns.SelectionItem is null ? AccessibleStates.None : AccessibleStates.Selectable | (patterns.SelectionItem.IsSelected ? AccessibleStates.Selected : AccessibleStates.None);
        states |= patterns.Expand is null ? AccessibleStates.None : ExpandStates(patterns.Expand.ExpandCollapseState, node.ControlType);
        states |= patterns.Selection is { CanSelectMultiple: true } ? AccessibleStates.MultiSelectable : AccessibleStates.None;
        states |= patterns.Range is { IsReadOnly: true } ? AccessibleStates.ReadOnly : AccessibleStates.None;
        return states | EditStates(ref node, patterns.Value);
    }

    /// <summary>Gets the states that follow from an orientation.</summary>
    /// <param name="orientation">The orientation.</param>
    /// <returns>The states.</returns>
    private static AccessibleStates OrientationState(AutomationOrientation orientation) => orientation switch
    {
        AutomationOrientation.Horizontal => AccessibleStates.Horizontal,
        AutomationOrientation.Vertical => AccessibleStates.Vertical,
        _ => AccessibleStates.None,
    };

    /// <summary>Gets the states that follow from a toggle state.</summary>
    /// <param name="state">The toggle state.</param>
    /// <returns>The states.</returns>
    private static AccessibleStates ToggleStates(ToggleState state) => state switch
    {
        ToggleState.On => AccessibleStates.Checkable | AccessibleStates.Checked,
        ToggleState.Indeterminate => AccessibleStates.Checkable | AccessibleStates.Indeterminate,
        _ => AccessibleStates.Checkable,
    };

    /// <summary>Gets the states that follow from an expand and collapse state.</summary>
    /// <param name="state">The state.</param>
    /// <param name="type">The control type, which tells a combo box from a tree item.</param>
    /// <returns>The states.</returns>
    private static AccessibleStates ExpandStates(ExpandCollapseState state, AutomationControlType type)
    {
        var popup = type == AutomationControlType.ComboBox ? AccessibleStates.HasPopup : AccessibleStates.None;
        return state switch
        {
            ExpandCollapseState.Collapsed => AccessibleStates.Expandable | AccessibleStates.Collapsed | popup,
            ExpandCollapseState.Expanded or ExpandCollapseState.PartiallyExpanded => AccessibleStates.Expandable | AccessibleStates.Expanded | popup,
            _ => popup,
        };
    }

    /// <summary>Gets the states of an editable text element.</summary>
    /// <param name="node">The node data read so far.</param>
    /// <param name="value">The value provider, or null.</param>
    /// <returns>The states.</returns>
    private static AccessibleStates EditStates(ref NodeData node, IValueProvider? value)
    {
        if (node.ControlType != AutomationControlType.Edit || value is null)
        {
            return AccessibleStates.None;
        }

        var lines = node.Text is { } text && text.Contains('\n', StringComparison.Ordinal) ? AccessibleStates.MultiLine : AccessibleStates.SingleLine;
        return lines | (value.IsReadOnly ? AccessibleStates.ReadOnly : AccessibleStates.Editable);
    }
}
