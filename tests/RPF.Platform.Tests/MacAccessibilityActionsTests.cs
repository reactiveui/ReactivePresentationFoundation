// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks which request of the mirror each action of NSAccessibility becomes, against a fake that records the requests.</summary>
public sealed class MacAccessibilityActionsTests
{
    /// <summary>The value of the slider the stepping tests use.</summary>
    private const double Current = 5;

    /// <summary>The largest value of the slider.</summary>
    private const double Maximum = 10;

    /// <summary>The small change of the slider.</summary>
    private const double Step = 2;

    /// <summary>The value one step above the current one.</summary>
    private const double Raised = 7;

    /// <summary>The value one step below the current one.</summary>
    private const double Lowered = 3;

    /// <summary>The slot of the third offered action when all four are offered.</summary>
    private const int ThirdActionIndex = 2;

    /// <summary>The requests the tests record.</summary>
    private readonly RecordingRequests _requests = new();

    /// <summary>A press runs the click action; with several actions offered it still picks click, and the index counts the offered actions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PressPicksClickFirst()
    {
        var store = MacAccessibilityNodes.Create();
        var button = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Button, "b");
        MacAccessibilityNodes.Offer(store, button, AccessibleActions.Click | AccessibleActions.Select);
        await Assert.That(MacAccessibilityActions.Perform(store, _requests, button, MacAccessibilityAction.Press)).IsTrue();
        await Assert.That(_requests.Calls).IsEquivalentTo([$"action:{button}:0"]);
    }

    /// <summary>With no click, a press toggles, then selects, then opens; the index is the position among the offered actions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PressFallsBackToToggleSelectAndExpand()
    {
        var store = MacAccessibilityNodes.Create();
        var check = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.CheckBox, "c");
        var item = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.ListItem, "i");
        var node = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.TreeItem, "t");
        MacAccessibilityNodes.Offer(store, check, AccessibleActions.Toggle | AccessibleActions.ExpandCollapse);
        MacAccessibilityNodes.Offer(store, item, AccessibleActions.Select);
        MacAccessibilityNodes.Offer(store, node, AccessibleActions.ExpandCollapse | AccessibleActions.Select);
        _ = MacAccessibilityActions.Perform(store, _requests, check, MacAccessibilityAction.Press);
        _ = MacAccessibilityActions.Perform(store, _requests, item, MacAccessibilityAction.Press);
        _ = MacAccessibilityActions.Perform(store, _requests, node, MacAccessibilityAction.Press);
        await Assert.That(_requests.Calls).IsEquivalentTo([$"action:{check}:0", $"action:{item}:0", $"action:{node}:1"]);
    }

    /// <summary>An element with no action refuses the press and its selector is not allowed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PressNeedsAnAction()
    {
        var store = MacAccessibilityNodes.Create();
        var label = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Text, "t");
        await Assert.That(MacAccessibilityActions.Perform(store, _requests, label, MacAccessibilityAction.Press)).IsFalse();
        await Assert.That(MacAccessibilitySelectors.IsAllowed(store, label, MacAccessibilitySelectors.PerformPress)).IsFalse();
        await Assert.That(_requests.Calls).IsEmpty();
    }

    /// <summary>Show menu opens a combo box, does nothing for an open one and refuses a plain button.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowMenuOpensPopups()
    {
        var store = MacAccessibilityNodes.Create();
        var combo = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.ComboBox, "c");
        var open = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.ComboBox, "o");
        var button = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Button, "b");
        MacAccessibilityNodes.Offer(store, combo, AccessibleActions.ExpandCollapse, AccessibleStates.HasPopup | AccessibleStates.Collapsed);
        MacAccessibilityNodes.Offer(store, open, AccessibleActions.ExpandCollapse, AccessibleStates.HasPopup | AccessibleStates.Expanded);
        MacAccessibilityNodes.Offer(store, button, AccessibleActions.Click);
        await Assert.That(MacAccessibilityActions.Perform(store, _requests, combo, MacAccessibilityAction.ShowMenu)).IsTrue();
        await Assert.That(MacAccessibilityActions.Perform(store, _requests, open, MacAccessibilityAction.ShowMenu)).IsTrue();
        await Assert.That(MacAccessibilityActions.Perform(store, _requests, button, MacAccessibilityAction.ShowMenu)).IsFalse();
        await Assert.That(_requests.Calls).IsEquivalentTo([$"action:{combo}:0"]);
        await Assert.That(MacAccessibilitySelectors.IsAllowed(store, button, MacAccessibilitySelectors.PerformShowMenu)).IsFalse();
        await Assert.That(MacAccessibilitySelectors.IsAllowed(store, combo, MacAccessibilitySelectors.PerformShowMenu)).IsTrue();
    }

    /// <summary>Increment and decrement move a range by its small change and stop at the limits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IncrementAndDecrementStepAndClamp()
    {
        var store = MacAccessibilityNodes.Create();
        var slider = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Slider, "s");
        var top = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Slider, "t");
        MacAccessibilityNodes.MakeRange(store, slider, Current, 0, Maximum, Step);
        MacAccessibilityNodes.MakeRange(store, top, Maximum, 0, Maximum, Step);
        await Assert.That(MacAccessibilityActions.Perform(store, _requests, slider, MacAccessibilityAction.Increment)).IsTrue();
        await Assert.That(MacAccessibilityActions.Perform(store, _requests, slider, MacAccessibilityAction.Decrement)).IsTrue();
        await Assert.That(MacAccessibilityActions.Perform(store, _requests, top, MacAccessibilityAction.Increment)).IsFalse();
        await Assert.That(_requests.Calls).IsEquivalentTo([$"value:{slider}:{Raised}", $"value:{slider}:{Lowered}"]);
    }

    /// <summary>A range without a small change steps by a tenth of its span, and a read-only range refuses.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StepDefaultsToATenthAndReadOnlyRefuses()
    {
        var store = MacAccessibilityNodes.Create();
        var slider = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Slider, "s");
        var locked = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Slider, "l");
        MacAccessibilityNodes.MakeRange(store, slider, Current, 0, Maximum, 0);
        MacAccessibilityNodes.MakeRange(store, locked, Current, 0, Maximum, Step);
        store.At(locked).States |= AccessibleStates.ReadOnly;
        await Assert.That(MacAccessibilityActions.Perform(store, _requests, slider, MacAccessibilityAction.Increment)).IsTrue();
        await Assert.That(MacAccessibilityActions.Perform(store, _requests, locked, MacAccessibilityAction.Increment)).IsFalse();
        await Assert.That(MacAccessibilitySelectors.IsAllowed(store, locked, MacAccessibilitySelectors.PerformIncrement)).IsFalse();
        await Assert.That(MacAccessibilitySelectors.IsAllowed(store, slider, MacAccessibilitySelectors.PerformDecrement)).IsTrue();
        await Assert.That(_requests.Calls).IsEquivalentTo([$"value:{slider}:{Current + 1}"]);
    }

    /// <summary>The index of an action counts the offered actions below it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndexOfCountsLowerOfferedActions()
    {
        const AccessibleActions all = AccessibleActions.Click | AccessibleActions.Toggle | AccessibleActions.ExpandCollapse | AccessibleActions.Select;
        await Assert.That(MacAccessibilityActions.IndexOf(all, AccessibleActions.Click)).IsEqualTo(0);
        await Assert.That(MacAccessibilityActions.IndexOf(all, AccessibleActions.ExpandCollapse)).IsEqualTo(ThirdActionIndex);
        await Assert.That(MacAccessibilityActions.IndexOf(AccessibleActions.Select, AccessibleActions.Select)).IsEqualTo(0);
    }

    /// <summary>The selected children are the children that have the selected state, and only a selection container has any.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedChildrenAreFoundInSelectionContainers()
    {
        var store = MacAccessibilityNodes.Create();
        var list = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.List, "l");
        var first = MacAccessibilityNodes.Add(store, list, AutomationControlType.ListItem, "1");
        var second = MacAccessibilityNodes.Add(store, list, AutomationControlType.ListItem, "2");
        var third = MacAccessibilityNodes.Add(store, list, AutomationControlType.ListItem, "3");
        store.At(list).Capabilities |= AccessibleCapabilities.Selection;
        store.At(second).States |= AccessibleStates.Selected;
        store.At(third).States |= AccessibleStates.Selected;
        var plain = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Pane, "p");
        await Assert.That(MacAccessibilityActions.SelectedChildren(store, list)).IsEquivalentTo([second, third]);
        await Assert.That(MacAccessibilityActions.SelectedChildren(store, plain)).IsEmpty();
        await Assert.That(MacAccessibilityActions.SetSelectedChildren(store, _requests, list, [first, third])).IsTrue();
        await Assert.That(_requests.Calls).IsEquivalentTo([$"select:{first}:True", $"select:{second}:False", $"select:{third}:True"]);
        await Assert.That(MacAccessibilityActions.SetSelectedChildren(store, _requests, plain, [])).IsFalse();
    }

    /// <summary>Records the requests it receives as text.</summary>
    private sealed class RecordingRequests : IMacAccessibilityRequests
    {
        /// <summary>Gets the requests in the order they were made.</summary>
        internal List<string> Calls { get; } = [];

        /// <inheritdoc/>
        public bool DoAction(int slot, int index)
        {
            Calls.Add($"action:{slot}:{index}");
            return true;
        }

        /// <inheritdoc/>
        public bool SetValue(int slot, double value)
        {
            Calls.Add($"value:{slot}:{value}");
            return true;
        }

        /// <inheritdoc/>
        public bool GrabFocus(int slot)
        {
            Calls.Add($"focus:{slot}");
            return true;
        }

        /// <inheritdoc/>
        public bool SetSelection(int slot, int start, int end)
        {
            Calls.Add($"selection:{slot}:{start}:{end}");
            return true;
        }

        /// <inheritdoc/>
        public bool SetText(int slot, string text)
        {
            Calls.Add($"text:{slot}:{text}");
            return true;
        }

        /// <inheritdoc/>
        public bool SetChildSelected(int slot, bool selected)
        {
            Calls.Add($"select:{slot}:{selected}");
            return true;
        }
    }
}
