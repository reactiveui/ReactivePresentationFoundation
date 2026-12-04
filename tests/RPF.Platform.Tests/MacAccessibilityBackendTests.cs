// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks which notifications a change of a node posts, and in which order, against a poster that records them.</summary>
public sealed class MacAccessibilityBackendTests
{
    /// <summary>The announcement the tests send.</summary>
    private const string Message = "Saved";

    /// <summary>The poster that records the notifications.</summary>
    private readonly RecordingPoster _poster = new();

    /// <summary>The backend under test.</summary>
    private readonly MacAccessibilityBackend _backend;

    /// <summary>The node table, which makes its tags with the backend.</summary>
    private readonly NodeStore _store;

    /// <summary>Initializes a new instance of the <see cref="MacAccessibilityBackendTests"/> class.</summary>
    public MacAccessibilityBackendTests()
    {
        _backend = new(_poster);
        _store = MacAccessibilityNodes.Create(_backend);
        _backend.Attach(_store);
    }

    /// <summary>Every node gets a tag that carries its id.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NodesGetTagsWithTheirIds()
    {
        var slot = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.Button, "b");
        var tag = (MacAccessibilityTag)_store.At(slot).Tag!;
        await Assert.That(tag.Id).IsEqualTo(_store.IdOf(slot));
        await Assert.That(tag.Element).IsNull();
        await Assert.That(_store.At(NodeStore.RootSlot).Tag).IsTypeOf<MacAccessibilityTag>();
    }

    /// <summary>A change of name, bounds, value and text posts the matching notifications in the order of the enumeration, each once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangesPostNotificationsInOrder()
    {
        var slot = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.Edit, "e");
        const AccessibleChangeKinds kinds = AccessibleChangeKinds.Text | AccessibleChangeKinds.Value | AccessibleChangeKinds.Bounds | AccessibleChangeKinds.Name | AccessibleChangeKinds.Caret;
        var changes = new AccessibleChangeSet(kinds, AccessibleStates.Enabled, null, -1);
        _backend.Changed(slot, in changes, ref _store.At(slot));
        await Assert.That(_poster.Notifications(TagOf(slot))).IsEquivalentTo(
            [MacNotification.TitleChanged, MacNotification.Moved, MacNotification.Resized, MacNotification.ValueChanged, MacNotification.SelectedTextChanged]);
    }

    /// <summary>A change that no screen reader hears posts nothing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnheardChangesPostNothing()
    {
        var slot = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.Button, "b");
        var none = new AccessibleChangeSet(AccessibleChangeKinds.None, AccessibleStates.None, null, -1);
        var quiet = new AccessibleChangeSet(AccessibleChangeKinds.Description | AccessibleChangeKinds.Capabilities | AccessibleChangeKinds.Attributes, AccessibleStates.None, null, -1);
        _backend.Changed(slot, in none, ref _store.At(slot));
        _backend.Changed(slot, in quiet, ref _store.At(slot));
        await Assert.That(_poster.Posts).IsEmpty();
    }

    /// <summary>A check box that turns on posts a value change; a selected item posts the selection change on its parent; an opened row posts that it expanded.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StateChangesPostValueSelectionAndExpansion()
    {
        var list = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.List, "l");
        var check = MacAccessibilityNodes.Add(_store, list, AutomationControlType.CheckBox, "c");
        var item = MacAccessibilityNodes.Add(_store, list, AutomationControlType.ListItem, "i");
        var row = MacAccessibilityNodes.Add(_store, list, AutomationControlType.TreeItem, "r");
        _store.At(check).States |= AccessibleStates.Checked;
        _store.At(item).States |= AccessibleStates.Selected;
        _store.At(row).States |= AccessibleStates.Expanded | AccessibleStates.Expandable;
        var changes = new AccessibleChangeSet(AccessibleChangeKinds.States, AccessibleStates.Enabled | AccessibleStates.Showing, null, -1);
        _backend.Changed(check, in changes, ref _store.At(check));
        _backend.Changed(item, in changes, ref _store.At(item));
        _backend.Changed(row, in changes, ref _store.At(row));
        await Assert.That(_poster.Notifications(TagOf(check))).IsEquivalentTo([MacNotification.ValueChanged]);
        await Assert.That(_poster.Notifications(TagOf(item))).IsEmpty();
        await Assert.That(_poster.Notifications(TagOf(list))).IsEquivalentTo([MacNotification.SelectedChildrenChanged]);
        await Assert.That(_poster.Notifications(TagOf(row))).IsEquivalentTo([MacNotification.RowExpanded]);
    }

    /// <summary>Closing a row posts that it collapsed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsingARowPostsRowCollapsed()
    {
        var row = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.TreeItem, "r");
        _store.At(row).States |= AccessibleStates.Expandable | AccessibleStates.Collapsed;
        var changes = new AccessibleChangeSet(AccessibleChangeKinds.States, AccessibleStates.Expandable | AccessibleStates.Expanded, null, -1);
        _backend.Changed(row, in changes, ref _store.At(row));
        await Assert.That(_poster.Notifications(TagOf(row))).IsEquivalentTo([MacNotification.RowCollapsed]);
    }

    /// <summary>An added child posts that it was created and that its parent was laid out again; a removed child posts that it was destroyed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AddingAndRemovingChildrenPostsCreatedAndDestroyed()
    {
        var parent = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.Pane, "p");
        var child = MacAccessibilityNodes.Add(_store, parent, AutomationControlType.Button, "c");
        var childTag = _store.At(child).Tag;
        _backend.ChildrenChanged(parent, added: true, 0, childTag);
        _backend.ChildrenChanged(parent, added: false, 0, childTag);
        await Assert.That(_poster.Notifications(TagOf(child))).IsEquivalentTo([MacNotification.Created, MacNotification.UIElementDestroyed]);
        await Assert.That(_poster.Notifications(TagOf(parent))).IsEquivalentTo([MacNotification.LayoutChanged, MacNotification.LayoutChanged]);
        await Assert.That(_poster.Posts[0].Notification).IsEqualTo(MacNotification.Created);
        await Assert.That(_poster.Posts[1].Notification).IsEqualTo(MacNotification.LayoutChanged);
    }

    /// <summary>The focus move posts the focus notification on the focused node.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FocusMovePostsOnTheFocusedNode()
    {
        var button = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.Button, "b");
        _backend.FocusMoved(button);
        await Assert.That(_poster.Notifications(TagOf(button))).IsEquivalentTo([MacNotification.FocusedUIElementChanged]);
    }

    /// <summary>An announcement is polite by default and assertive when it interrupts, and window events post nothing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AnnouncementsCarryTheirPriority()
    {
        var button = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.Button, "b");
        _backend.Announcement(button, Message, assertive: false);
        _backend.Announcement(button, Message, assertive: true);
        _backend.WindowActivity(button, active: true);
        _backend.WindowLifetime(button, created: true);
        await Assert.That(_poster.Announcements).IsEquivalentTo(
            [(Message, MacAccessibilityNames.PoliteAnnouncementPriority), (Message, MacAccessibilityNames.AssertiveAnnouncementPriority)]);
        await Assert.That(_poster.Posts).IsEmpty();
    }

    /// <summary>Gets the tag the backend made for a node.</summary>
    /// <param name="slot">The node.</param>
    /// <returns>The tag.</returns>
    private MacAccessibilityTag TagOf(int slot) => (MacAccessibilityTag)_store.At(slot).Tag!;

    /// <summary>Records what the backend posts.</summary>
    private sealed class RecordingPoster : IMacAccessibilityPoster
    {
        /// <summary>Gets the notifications in the order they were posted, with the tag of the node they were posted on.</summary>
        internal List<(MacAccessibilityTag Target, MacNotification Notification)> Posts { get; } = [];

        /// <summary>Gets the announcements with their priority.</summary>
        internal List<(string Message, int Priority)> Announcements { get; } = [];

        /// <inheritdoc/>
        public void Post(MacAccessibilityTag target, MacNotification notification) => Posts.Add((target, notification));

        /// <inheritdoc/>
        public void Announce(MacAccessibilityTag target, string message, int priority) => Announcements.Add((message, priority));

        /// <summary>Gets the notifications posted on a node.</summary>
        /// <param name="target">The tag of the node.</param>
        /// <returns>The notifications in order.</returns>
        internal List<MacNotification> Notifications(MacAccessibilityTag target)
        {
            List<MacNotification> found = [];
            foreach (var (tag, notification) in Posts)
            {
                if (ReferenceEquals(tag, target))
                {
                    found.Add(notification);
                }
            }

            return found;
        }
    }
}
