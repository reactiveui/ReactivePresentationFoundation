// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Threading;
using RPF.Presentation.Automation;

namespace RPF.Accessibility.Mirror;

/// <summary>
/// Carries out what a screen reader asks an element to do. A request arrives on the D-Bus thread, finds the peer under the store lock and
/// runs on the UI thread, because peers belong to it. The reply says the request was started, which is all AT-SPI promises.
/// </summary>
internal sealed class UiRequests
{
    /// <summary>The mirror that holds the nodes and the dispatcher.</summary>
    private readonly TreeMirror _mirror;

    /// <summary>Initializes a new instance of the <see cref="UiRequests"/> class.</summary>
    /// <param name="mirror">The mirror.</param>
    internal UiRequests(TreeMirror mirror) => _mirror = mirror;

    /// <summary>Starts one of a node's actions.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="index">The action's number.</param>
    /// <returns>Whether the node has such an action.</returns>
    internal bool DoAction(int slot, int index)
    {
        AutomationPeer? peer;
        AccessibleActions action;
        lock (_mirror.Store.Gate)
        {
            ref var node = ref _mirror.Store.At(slot);
            peer = node.Peer;
            action = AccessibleActionTable.At(node.Actions, index);
        }

        return peer is not null && action != AccessibleActions.None && Post(() => AccessibleActionTable.Perform(peer, action));
    }

    /// <summary>Moves the keyboard focus to a node.</summary>
    /// <param name="slot">The node.</param>
    /// <returns>Whether the request was started.</returns>
    internal bool GrabFocus(int slot) => PeerOf(slot) is { } peer && Post(peer.SetFocus);

    /// <summary>Moves the caret of a text node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="offset">The new offset.</param>
    /// <returns>Whether the request was started.</returns>
    internal bool SetCaret(int slot, int offset) => PeerOf(slot) is IAutomationTextCaretProvider provider && Post(() => provider.SetCaretOffset(offset));

    /// <summary>Selects text in a text node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="start">Where the selection starts.</param>
    /// <param name="end">The offset after the last selected character.</param>
    /// <returns>Whether the request was started.</returns>
    internal bool SetSelection(int slot, int start, int end) =>
        PeerOf(slot) is IAutomationTextCaretProvider provider && end >= start && Post(() => provider.SetSelection(start, end - start));

    /// <summary>Replaces the whole text of an editable node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="text">The new text.</param>
    /// <returns>Whether the request was started.</returns>
    internal bool SetText(int slot, string text) => ValueOf(slot) is { IsReadOnly: false } value && Post(() => value.SetValue(text));

    /// <summary>Inserts text into an editable node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="position">Where to insert.</param>
    /// <param name="text">The text.</param>
    /// <returns>Whether the request was started.</returns>
    internal bool InsertText(int slot, int position, string text) =>
        position >= 0 && PeerOf(slot) is IAutomationTextCaretProvider provider && ValueOf(slot) is { IsReadOnly: false } value
        && Post(() => Edit(provider, value, position, 0, text));

    /// <summary>Deletes text from an editable node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="start">The first deleted offset.</param>
    /// <param name="end">The offset after the last deleted character.</param>
    /// <returns>Whether the request was started.</returns>
    internal bool DeleteText(int slot, int start, int end) =>
        start >= 0 && end >= start && PeerOf(slot) is IAutomationTextCaretProvider provider && ValueOf(slot) is { IsReadOnly: false } value
        && Post(() => Edit(provider, value, start, end - start, string.Empty));

    /// <summary>Sets the value of a range node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Whether the request was started.</returns>
    internal bool SetValue(int slot, double value) =>
        PeerOf(slot)?.GetPattern(PatternInterface.RangeValue) is IRangeValueProvider { IsReadOnly: false } range && Post(() => range.SetValue(value));

    /// <summary>Selects or deselects one child of a selection container.</summary>
    /// <param name="childSlot">The child node.</param>
    /// <param name="selected">Whether the child should be selected.</param>
    /// <returns>Whether the request was started.</returns>
    internal bool SetChildSelected(int childSlot, bool selected) =>
        PeerOf(childSlot)?.GetPattern(PatternInterface.SelectionItem) is ISelectionItemProvider item && Post(() => ChangeSelection(item, selected));

    /// <summary>Applies a text edit: removes a range and inserts text at its start.</summary>
    /// <param name="provider">The text provider.</param>
    /// <param name="value">The value provider that takes the new text.</param>
    /// <param name="start">Where the edit starts.</param>
    /// <param name="removed">How many characters are removed.</param>
    /// <param name="inserted">The text that goes in.</param>
    private static void Edit(IAutomationTextCaretProvider provider, IValueProvider value, int start, int removed, string inserted)
    {
        var text = provider.Text;
        var from = Math.Min(start, text.Length);
        var to = Math.Min(from + removed, text.Length);
        value.SetValue(string.Concat(text.AsSpan(0, from), inserted, text.AsSpan(to)));
        _ = provider.SetCaretOffset(from + inserted.Length);
    }

    /// <summary>Selects or deselects an item.</summary>
    /// <param name="item">The item.</param>
    /// <param name="selected">Whether it should be selected.</param>
    private static void ChangeSelection(ISelectionItemProvider item, bool selected)
    {
        if (selected)
        {
            item.AddToSelection();
            return;
        }

        item.RemoveFromSelection();
    }

    /// <summary>Runs queued work, dropping the errors that mean the element refused.</summary>
    /// <param name="work">The work.</param>
    private static void Run(Action work)
    {
        try
        {
            work();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or NotSupportedException)
        {
            // The element refused, for example because it is disabled. AT-SPI has no way to report that after the reply, so it stops here.
        }
    }

    /// <summary>Gets the peer of a node.</summary>
    /// <param name="slot">The node.</param>
    /// <returns>The peer, or null.</returns>
    private AutomationPeer? PeerOf(int slot)
    {
        lock (_mirror.Store.Gate)
        {
            return _mirror.Store.At(slot).Peer;
        }
    }

    /// <summary>Gets the value provider of a node.</summary>
    /// <param name="slot">The node.</param>
    /// <returns>The provider, or null.</returns>
    private IValueProvider? ValueOf(int slot) => PeerOf(slot)?.GetPattern(PatternInterface.Value) as IValueProvider;

    /// <summary>Queues work for the UI thread and keeps a failing element from taking the process down.</summary>
    /// <param name="work">The work.</param>
    /// <returns>Always true, as the work was queued.</returns>
    private bool Post(Action work)
    {
        _ = _mirror.Dispatcher.BeginInvoke(() => Run(work), DispatcherPriority.Input);
        return true;
    }
}
