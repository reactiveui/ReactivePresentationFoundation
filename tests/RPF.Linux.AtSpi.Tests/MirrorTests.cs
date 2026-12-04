// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using RPF.Presentation.Automation;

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
            fixture.Panel.Children.Remove(added);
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

    /// <summary>Shutdown retires the mirror, and callbacks captured before retirement are harmless.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownRetiresMirrorAndLateNotificationsDoNotThrow()
    {
        var ui = await UiThread.StartAsync();
        MirrorFixture? fixture = null;
        var stopped = false;
        try
        {
            var backend = new NullBackend();
            fixture = await ui.InvokeAsync(() => MirrorFixture.Create(backend));
            var peer = await ui.InvokeAsync(() => fixture.Store.At(fixture.Find(AutomationControlType.Button)).Peer!);
            await Assert.That(fixture.Mirror.Sink).IsSameReferenceAs(backend);

            ui.Dispose();
            stopped = true;

            await Assert.That(fixture.Mirror.Sink).IsNull();
            await Assert.That(() => fixture.Mirror.PeerInvalidated(peer, AutomationPeerInvalidation.Data)).ThrowsNothing();
            await Assert.That(() => fixture.Mirror.RootsChanged()).ThrowsNothing();
        }
        finally
        {
            fixture?.Dispose();
            if (!stopped)
            {
                ui.Dispose();
            }
        }
    }

    /// <summary>A callback captured before disposal cannot post to a stopped dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposedMirrorIgnoresLateNotificationsAfterShutdown()
    {
        var ui = await UiThread.StartAsync();
        MirrorFixture? fixture = null;
        var stopped = false;
        try
        {
            fixture = await ui.InvokeAsync(static () => MirrorFixture.Create());
            var peer = await ui.InvokeAsync(() => fixture.Store.At(fixture.Find(AutomationControlType.Button)).Peer!);
            fixture.Dispose();
            ui.Dispose();
            stopped = true;

            await Assert.That(() => fixture.Mirror.PeerInvalidated(peer, AutomationPeerInvalidation.Data)).ThrowsNothing();
            await Assert.That(() => fixture.Mirror.RootsChanged()).ThrowsNothing();
        }
        finally
        {
            fixture?.Dispose();
            if (!stopped)
            {
                ui.Dispose();
            }
        }
    }

    /// <summary>A peer owned by another dispatcher does not queue work on this mirror.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignDispatcherPeerDoesNotQueueInvalidation()
    {
        using var first = await UiThread.StartAsync();
        using var second = await UiThread.StartAsync();
        using var mirror = new TreeMirror(new NodeStore(null), first.Dispatcher, new EmptyRoots(), new AccessibilityOptions());
        var foreign = await second.InvokeAsync(static () => new ButtonAutomationPeer(new Button()));
        var posts = 0;
        DispatcherHookEventHandler handler = (_, _) => Interlocked.Increment(ref posts);
        first.Dispatcher.Hooks.OperationPosted += handler;
        try
        {
            mirror.PeerInvalidated(foreign, AutomationPeerInvalidation.Data);
            await Assert.That(Volatile.Read(ref posts)).IsEqualTo(0);
        }
        finally
        {
            first.Dispatcher.Hooks.OperationPosted -= handler;
        }
    }

    /// <summary>A dispatcher hook failure is not mistaken for a shutdown rejection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PostingHookFailureDuringShutdownIsPropagated()
    {
        var ui = await UiThread.StartAsync();
        MirrorFixture? fixture = null;
        var stopped = false;
        DispatcherHookEventHandler? handler = null;
        try
        {
            fixture = await ui.InvokeAsync(static () => MirrorFixture.Create());
            var peer = await ui.InvokeAsync(() => fixture.Store.At(fixture.Find(AutomationControlType.Button)).Peer!);
            var expected = new InvalidOperationException("The dispatcher has shut down.");
            var poster = 0;
            handler = (_, _) =>
            {
                if (Environment.CurrentManagedThreadId != Volatile.Read(ref poster))
                {
                    // The UI thread may already run the posted work and post again before this handler is removed: only the post of the caller fails.
                    return;
                }

                ui.Dispatcher.Hooks.OperationPosted -= handler;
                ui.Dispose();
                stopped = true;
                throw expected;
            };
            ui.Dispatcher.Hooks.OperationPosted += handler;

            var actual = await Assert.That(() =>
            {
                Volatile.Write(ref poster, Environment.CurrentManagedThreadId);
                fixture.Mirror.PeerInvalidated(peer, AutomationPeerInvalidation.Data);
            }).Throws<InvalidOperationException>();
            await Assert.That(actual).IsSameReferenceAs(expected);
        }
        finally
        {
            ui.Dispatcher.Hooks.OperationPosted -= handler;
            fixture?.Dispose();
            if (!stopped)
            {
                ui.Dispose();
            }
        }
    }

    /// <summary>Supplies no peers to the foreign-dispatcher test.</summary>
    private sealed class EmptyRoots : IPeerRootSource
    {
        /// <inheritdoc/>
        public void CollectRoots(List<AutomationPeer> roots) { }
    }

    /// <summary>A backend that records no events while the mirror's lifetime is tested.</summary>
    private sealed class NullBackend : IAccessibilityBackend
    {
        /// <inheritdoc/>
        public void Attach(NodeStore store) { }

        /// <inheritdoc/>
        public object? CreateTag(uint id, bool isRoot) => null;

        /// <inheritdoc/>
        public void Changed(int slot, in AccessibleChangeSet changes, ref NodeData node) { }

        /// <inheritdoc/>
        public void ChildrenChanged(int parentSlot, bool added, int index, object? childTag) { }

        /// <inheritdoc/>
        public void FocusMoved(int slot) { }

        /// <inheritdoc/>
        public void WindowActivity(int slot, bool active) { }

        /// <inheritdoc/>
        public void WindowLifetime(int slot, bool created) { }

        /// <inheritdoc/>
        public void Announcement(int slot, string message, bool assertive) { }
    }
}
