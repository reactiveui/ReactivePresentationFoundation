// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Checks that the mirror follows the peer tree: its shape, the data on each node and what happens when the controls change.</summary>
public sealed class MirrorTests
{
    /// <summary>The window is the only child of the application, and the panel without a peer does not appear.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowIsTheRootChildAndPeerlessPanelsAreFlattened()
    {
        using var ui = await UiThread.StartAsync();
        var shape = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var root = fixture.Store.At(NodeStore.RootSlot);
            var window = fixture.Store.At(root.Children[0]);
            return (RootFlags: root.Flags, RootName: root.Name, RootChildren: root.Children.Length, WindowType: window.ControlType, WindowName: window.Name, WindowChildren: window.Children.Length);
        });
        await Assert.That((shape.RootFlags & AccessibleNodeFlags.Application) != 0).IsTrue();
        await Assert.That(shape.RootName).IsEqualTo("Test app");
        await Assert.That(shape.RootChildren).IsEqualTo(1);
        await Assert.That(shape.WindowType).IsEqualTo(AutomationControlType.Window);
        await Assert.That(shape.WindowName).IsEqualTo("Main");
        await Assert.That(shape.WindowChildren).IsEqualTo(MirrorFixture.ControlCount);
    }

    /// <summary>The button gets its content as the name and a click action.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ButtonHasNameAndClickAction()
    {
        using var ui = await UiThread.StartAsync();
        var facts = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var button = fixture.Store.At(fixture.Find(AutomationControlType.Button));
            return (button.Name, button.Actions);
        });
        await Assert.That(facts.Name).IsEqualTo("Save");
        await Assert.That(facts.Actions).IsEqualTo(AccessibleActions.Click);
    }

    /// <summary>The check box is checkable and checked, and takes its name from its content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CheckBoxIsCheckableAndChecked()
    {
        using var ui = await UiThread.StartAsync();
        var facts = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var check = fixture.Store.At(fixture.Find(AutomationControlType.CheckBox));
            return (check.Name, check.States);
        });
        await Assert.That(facts.Name).IsEqualTo("Remember me");
        await Assert.That(facts.States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.Checked);
        await Assert.That(facts.States & AccessibleStates.Checkable).IsEqualTo(AccessibleStates.Checkable);
    }

    /// <summary>The text box offers its text for reading and editing, and is editable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextBoxOffersTextAndEditing()
    {
        using var ui = await UiThread.StartAsync();
        var facts = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var entry = fixture.Store.At(fixture.Find(AutomationControlType.Edit));
            return (entry.Text, entry.Capabilities, entry.States);
        });
        await Assert.That(facts.Text).IsEqualTo(MirrorFixture.TextBoxText);
        await Assert.That(facts.Capabilities & AccessibleCapabilities.Text).IsEqualTo(AccessibleCapabilities.Text);
        await Assert.That(facts.Capabilities & AccessibleCapabilities.EditableText).IsEqualTo(AccessibleCapabilities.EditableText);
        await Assert.That(facts.States & AccessibleStates.Editable).IsEqualTo(AccessibleStates.Editable);
    }

    /// <summary>The slider exposes its range.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SliderExposesItsRange()
    {
        using var ui = await UiThread.StartAsync();
        var facts = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var slider = fixture.Store.At(fixture.Find(AutomationControlType.Slider));
            return (slider.Current, slider.Minimum, slider.Maximum);
        });
        await Assert.That(facts.Current).IsEqualTo(MirrorFixture.SliderValue);
        await Assert.That(facts.Minimum).IsEqualTo(MirrorFixture.SliderMinimum);
        await Assert.That(facts.Maximum).IsEqualTo(MirrorFixture.SliderMaximum);
    }

    /// <summary>A change to a control shows in the mirror once the queued refresh is applied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ControlChangesAreMirroredAfterTheBatchRuns()
    {
        const string Changed = "Changed";
        using var ui = await UiThread.StartAsync();
        var facts = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var check = fixture.Find(AutomationControlType.CheckBox);
            var entry = fixture.Find(AutomationControlType.Edit);
            var before = (fixture.Store.At(check).States & AccessibleStates.Checked) != 0;
            fixture.CheckBox.IsChecked = false;
            fixture.TextBox.Text = Changed;
            fixture.Mirror.ProcessPending();
            return (Before: before, After: (fixture.Store.At(check).States & AccessibleStates.Checked) != 0, fixture.Store.At(entry).Text);
        });
        await Assert.That(facts.Before).IsTrue();
        await Assert.That(facts.After).IsFalse();
        await Assert.That(facts.Text).IsEqualTo(Changed);
    }

    /// <summary>An added child gets a node and a removed child is released, so its old id stops resolving.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AddedAndRemovedChildrenAreFollowedAndStaleIdsStopResolving()
    {
        using var ui = await UiThread.StartAsync();
        var facts = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var window = fixture.Store.At(NodeStore.RootSlot).Children[0];
            var before = fixture.Store.At(window).Children.Length;
            var added = new Button { Content = "Extra" };
            _ = fixture.Panel.Children.Add(added);
            fixture.Mirror.ProcessPending();
            var afterAdd = fixture.Store.At(window).Children.Length;
            var extra = fixture.Store.At(window).Children[^1];
            var staleId = fixture.Store.IdOf(extra);
            _ = fixture.Panel.Children.Remove(added);
            fixture.Mirror.ProcessPending();
            return (Before: before, AfterAdd: afterAdd, AfterRemove: fixture.Store.At(window).Children.Length, StaleResolves: fixture.Store.TryResolve(staleId, out _));
        });
        await Assert.That(facts.Before).IsEqualTo(MirrorFixture.ControlCount);
        await Assert.That(facts.AfterAdd).IsEqualTo(MirrorFixture.ControlCount + 1);
        await Assert.That(facts.AfterRemove).IsEqualTo(MirrorFixture.ControlCount);
        await Assert.That(facts.StaleResolves).IsFalse();
    }

    /// <summary>Running an action from the table calls the pattern on the peer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActionTablePerformsClickAndToggle()
    {
        using var ui = await UiThread.StartAsync();
        var facts = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var clicks = 0;
            fixture.Button.Click += (_, _) => clicks++;
            var buttonPeer = fixture.Store.At(fixture.Find(AutomationControlType.Button)).Peer!;
            var checkPeer = fixture.Store.At(fixture.Find(AutomationControlType.CheckBox)).Peer!;
            AccessibleActionTable.Perform(buttonPeer, AccessibleActions.Click);
            AccessibleActionTable.Perform(checkPeer, AccessibleActions.Toggle);
            return (Clicks: clicks, Checked: fixture.CheckBox.IsChecked);
        });
        await Assert.That(facts.Clicks).IsEqualTo(1);
        await Assert.That(facts.Checked).IsFalse();
    }

    /// <summary>Hiding a panel's content marks the controls inside as not showing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HidingAnAncestorClearsTheShowingState()
    {
        using var ui = await UiThread.StartAsync();
        var facts = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var button = fixture.Find(AutomationControlType.Button);
            var before = (fixture.Store.At(button).States & AccessibleStates.Showing) != 0;
            fixture.Panel.Visibility = Visibility.Collapsed;
            fixture.Mirror.ProcessPending();
            return (Before: before, After: (fixture.Store.At(button).States & AccessibleStates.Showing) != 0);
        });
        await Assert.That(facts.Before).IsTrue();
        await Assert.That(facts.After).IsFalse();
    }
}
