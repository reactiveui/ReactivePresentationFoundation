// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>
/// The macOS accessibility backend: it gives every node a tag for its Cocoa element and turns what the mirror reports into notifications for a
/// poster. Every method runs on the UI thread, which is the only thread that releases nodes. Window activity and lifetime are not reported,
/// because the <c>NSWindow</c> of the window announces them itself.
/// </summary>
/// <param name="poster">Where the notifications go.</param>
[DebuggerDisplay("MacAccessibilityBackend")]
internal sealed class MacAccessibilityBackend(IMacAccessibilityPoster poster) : IAccessibilityBackend
{
    /// <summary>The first notification that is posted in a set.</summary>
    private const int FirstNotification = (int)MacNotification.TitleChanged;

    /// <summary>The last notification that a refresh of a node can call for.</summary>
    private const int LastChangeNotification = (int)MacNotification.SelectedChildrenChanged;

    /// <summary>The nodes the notifications are about, set when the mirror attaches.</summary>
    private NodeStore? _store;

    /// <inheritdoc/>
    public void Attach(NodeStore store) => _store = store;

    /// <inheritdoc/>
    public object? CreateTag(uint id, bool isRoot) => new MacAccessibilityTag(id);

    /// <inheritdoc/>
    public void Changed(int slot, in AccessibleChangeSet changes, ref NodeData node)
    {
        if (changes.Kinds == AccessibleChangeKinds.None || _store is not { } store)
        {
            return;
        }

        // The node the mirror passes is the fresh read, which holds neither the tag nor the parent; the table does.
        MacAccessibilityTag? parentTag;
        MacAccessibilityTag? tag;
        lock (store.Gate)
        {
            ref var stored = ref store.At(slot);
            tag = stored.Tag as MacAccessibilityTag;
            parentTag = stored.Parent >= 0 ? store.At(stored.Parent).Tag as MacAccessibilityTag : null;
        }

        if (tag is null)
        {
            return;
        }

        var set = MacAccessibilityNotifications.For(in changes, node.States);
        for (var number = FirstNotification; number <= LastChangeNotification; number++)
        {
            var notification = (MacNotification)number;
            if (!set.Contains(notification))
            {
                continue;
            }

            var target = notification == MacNotification.SelectedChildrenChanged ? parentTag : tag;
            if (target is not null)
            {
                poster.Post(target, notification);
            }
        }
    }

    /// <inheritdoc/>
    public void ChildrenChanged(int parentSlot, bool added, int index, object? childTag)
    {
        if (childTag is MacAccessibilityTag child)
        {
            poster.Post(child, added ? MacNotification.Created : MacNotification.UIElementDestroyed);
        }

        if (_store?.At(parentSlot).Tag is MacAccessibilityTag parent)
        {
            poster.Post(parent, MacNotification.LayoutChanged);
        }
    }

    /// <inheritdoc/>
    public void FocusMoved(int slot)
    {
        if (_store?.At(slot).Tag is MacAccessibilityTag tag)
        {
            poster.Post(tag, MacNotification.FocusedUIElementChanged);
        }
    }

    /// <inheritdoc/>
    public void WindowActivity(int slot, bool active)
    {
        // The NSWindow posts the main and key window notifications itself.
    }

    /// <inheritdoc/>
    public void WindowLifetime(int slot, bool created)
    {
        // The NSWindow of the window is the window element, so there is no Cocoa element to create or destroy.
    }

    /// <inheritdoc/>
    public void Announcement(int slot, string message, bool assertive)
    {
        if (_store?.At(slot).Tag is MacAccessibilityTag tag)
        {
            poster.Announce(tag, message, assertive ? MacAccessibilityNames.AssertiveAnnouncementPriority : MacAccessibilityNames.PoliteAnnouncementPriority);
        }
    }
}
