// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreGraphics;
using Foundation;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>
/// Serves the automation peer tree of one window to <c>NSAccessibility</c>: the content view answers for the nodes at the top of the window, one
/// <see cref="MacAccessibilityElement"/> is made for each node the first time AppKit asks for it, and the notifications of the tree are posted with
/// <c>NSAccessibilityPostNotification</c>. The rules that decide what is answered and posted are plain types under <c>Platforms/macos-keys</c>.
/// </summary>
internal sealed class MacAccessibilityBridge : IMacAccessibilityPoster, IDisposable
{
    /// <summary>The number of notifications, which sizes the cache of their names.</summary>
    private const int NotificationCount = (int)MacNotification.AnnouncementRequested + 1;

    /// <summary>The content view of the window, which holds the elements at the top.</summary>
    private readonly MacContentView _view;

    /// <summary>The Cocoa window.</summary>
    private readonly NSWindow _window;

    /// <summary>The names of the notifications, made when first posted.</summary>
    private readonly NSString?[] _notificationNames = new NSString?[NotificationCount];

    /// <summary>Initializes a new instance of the <see cref="MacAccessibilityBridge"/> class.</summary>
    /// <param name="view">The content view of the window.</param>
    /// <param name="window">The Cocoa window.</param>
    private MacAccessibilityBridge(MacContentView view, NSWindow window)
    {
        _view = view;
        _window = window;
    }

    /// <summary>Gets the accessibility tree of the window; it is set right after construction, before the bridge is shared.</summary>
    internal MacAccessibilityTree Tree { get; private set; } = null!;

    /// <summary>Gets the Cocoa window, which is the window and top level element of every element.</summary>
    internal NSWindow CocoaWindow => _window;

    /// <inheritdoc/>
    public void Dispose()
    {
        if (ReferenceEquals(_view.Accessibility, this))
        {
            _view.Accessibility = null;
        }

        Tree.Dispose();
    }

    /// <inheritdoc/>
    public void Post(MacAccessibilityTag target, MacNotification notification)
    {
        if (TargetOf(target) is { } element)
        {
            NSAccessibility.PostNotification(element, NameOf(notification));
        }
    }

    /// <inheritdoc/>
    public void Announce(MacAccessibilityTag target, string message, int priority)
    {
        var element = TargetOf(target) ?? _view;
        using var userInfo = NSDictionary.FromObjectsAndKeys(
            [new NSString(message), NSNumber.FromInt32(priority)],
            [new NSString(MacAccessibilityNames.AnnouncementKey), new NSString(MacAccessibilityNames.PriorityKey)]);
        NSAccessibility.PostNotification(element, NameOf(MacNotification.AnnouncementRequested), userInfo);
    }

    /// <summary>Creates the bridge of a window and makes the content view serve it.</summary>
    /// <param name="view">The content view of the window.</param>
    /// <param name="window">The Cocoa window.</param>
    /// <param name="served">The window whose peer tree is served.</param>
    /// <returns>The bridge.</returns>
    internal static MacAccessibilityBridge Create(MacContentView view, NSWindow window, Window served)
    {
        var bridge = new MacAccessibilityBridge(view, window);
        bridge.Tree = new(served, bridge);
        view.Accessibility = bridge;
        return bridge;
    }

    /// <summary>Gets the elements at the top of the window.</summary>
    /// <returns>The elements of the nodes below the window node; empty when the tree cannot be built now.</returns>
    internal NSObject[] TopLevelElements() => Tree.EnsureStarted() ? ObjectsFor(Tree.TopLevelSlots()) : [];

    /// <summary>Gets the element under a point (<c>accessibilityHitTest:</c>).</summary>
    /// <param name="point">The point in screen coordinates.</param>
    /// <returns>The element, or null when the point hits no node below the window.</returns>
    internal NSObject? HitTest(CGPoint point)
    {
        var windowSlot = Tree.EnsureStarted() ? Tree.WindowSlot() : -1;
        if (windowSlot < 0 || Tree.Store is not { } store)
        {
            return null;
        }

        var slot = MacAccessibilityGeometry.HitTest(store, windowSlot, ContentFrame(), point.X, point.Y);
        return slot < 0 ? null : ElementOf(slot);
    }

    /// <summary>Gets the element that holds the keyboard focus (<c>accessibilityFocusedUIElement</c>).</summary>
    /// <returns>The element, or null when no node below the window is focused.</returns>
    internal NSObject? FocusedElement()
    {
        if (!Tree.EnsureStarted() || Tree.Store is not { } store)
        {
            return null;
        }

        int slot;
        lock (store.Gate)
        {
            slot = store.FocusedSlot;
        }

        return slot < 0 ? null : ElementOf(slot);
    }

    /// <summary>Gets the content view in screen coordinates.</summary>
    /// <returns>The frame, with the origin at the bottom left corner of the screen.</returns>
    internal MacFrame ContentFrame()
    {
        var rect = _window.ConvertRectToScreen(_view.ConvertRectToView(_view.Bounds, null));
        return new(rect.X, rect.Y, rect.Width, rect.Height);
    }

    /// <summary>Gets the Cocoa object that stands for a node.</summary>
    /// <param name="slot">The node.</param>
    /// <returns>The content view for the application root and the window node, otherwise the element of the node, made now when it is the first request.</returns>
    internal NSObject? ElementOf(int slot)
    {
        if (Tree.Store is not { } store)
        {
            return null;
        }

        MacAccessibilityTag? tag;
        bool isContainer;
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            tag = node.Tag as MacAccessibilityTag;
            isContainer = slot == NodeStore.RootSlot || node.ControlType == System.Windows.Automation.Peers.AutomationControlType.Window;
        }

        if (isContainer)
        {
            return _view;
        }

        if (tag is null)
        {
            return null;
        }

        if (tag.Element is NSObject existing)
        {
            return existing;
        }

        var element = new MacAccessibilityElement(this, tag.Id);
        tag.Element = element;
        return element;
    }

    /// <summary>Gets the Cocoa objects for a list of nodes.</summary>
    /// <param name="slots">The nodes.</param>
    /// <returns>The objects, without the nodes that have none.</returns>
    internal NSObject[] ObjectsFor(int[] slots)
    {
        var objects = new List<NSObject>(slots.Length);
        for (var index = 0; index < slots.Length; index++)
        {
            if (ElementOf(slots[index]) is { } element)
            {
                objects.Add(element);
            }
        }

        return [.. objects];
    }

    /// <summary>Gets the Cocoa object that stands for the parent of a node.</summary>
    /// <param name="slot">The node.</param>
    /// <returns>The content view when the parent is the window, otherwise the element of the parent.</returns>
    internal NSObject? ParentOf(int slot)
    {
        if (Tree.Store is not { } store)
        {
            return null;
        }

        int parent;
        lock (store.Gate)
        {
            parent = store.At(slot).Parent;
        }

        return parent < 0 ? _view : ElementOf(parent);
    }

    /// <summary>Gets the object a notification about a node is posted on.</summary>
    /// <param name="tag">The tag of the node.</param>
    /// <returns>The element, the content view for the window node, or null when the node is gone and never had an element.</returns>
    private NSObject? TargetOf(MacAccessibilityTag tag)
    {
        if (tag.Element is NSObject existing)
        {
            return existing;
        }

        return Tree.TryResolve(tag.Id, out var slot) ? ElementOf(slot) : null;
    }

    /// <summary>Gets the name of a notification.</summary>
    /// <param name="notification">The notification.</param>
    /// <returns>The name that <c>NSAccessibilityPostNotification</c> takes.</returns>
    private NSString NameOf(MacNotification notification) =>
        _notificationNames[(int)notification] ??= new NSString(MacAccessibilityNames.NotificationName(notification));
}
