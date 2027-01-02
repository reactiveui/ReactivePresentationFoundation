// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreAnimation;
using CoreGraphics;
using ObjCRuntime;
using RPF.Presentation;

namespace RPF.Platform.MacOS;

/// <summary>Places the NSView children an HwndHost hosts inside the content view of a window.</summary>
internal sealed class MacChildViews
{
    /// <summary>The views that were attached or parked and are not destroyed, by pointer.</summary>
    private readonly HashSet<nint> _known = [];

    /// <summary>Adds a view built for the content view as its subview.</summary>
    /// <param name="parent">The content view of the window.</param>
    /// <param name="child">The pointer to the NSView.</param>
    /// <returns>The outcome of the attach.</returns>
    internal NativeChildAttachResult Attach(NSView parent, nint child)
    {
        if (child == 0 || Runtime.GetNSObject<NSView>(child) is not { } view)
        {
            return NativeChildAttachResult.NotAWindow;
        }

        if (!ReferenceEquals(view.Superview, parent))
        {
            parent.AddSubview(view);
        }

        view.Hidden = true;
        view.WantsLayer = true;

        // Cocoa measures from the bottom. The flexible bottom margin keeps the distance to the top when the window changes its height.
        view.AutoresizingMask = NSViewResizingMask.MinYMargin;
        _ = _known.Add(child);
        return NativeChildAttachResult.Attached;
    }

    /// <summary>Hides a view and removes it from its superview without releasing it.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    internal void Detach(nint child)
    {
        if (ViewOf(child) is not { } view)
        {
            return;
        }

        view.Hidden = true;
        view.RemoveFromSuperview();
    }

    /// <summary>Tells whether a view is known to the manager.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    /// <returns>Whether the view was attached.</returns>
    internal bool IsChild(nint child) => _known.Contains(child);

    /// <summary>Forgets a view that the application destroyed.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    internal void Forget(nint child) => _ = _known.Remove(child);

    /// <summary>Reads the size of a view in device pixels.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    /// <param name="scale">The device pixels of one point.</param>
    /// <param name="width">Receives the width.</param>
    /// <param name="height">Receives the height.</param>
    /// <returns>Whether the view exists.</returns>
    internal bool TryGetSize(nint child, double scale, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (ViewOf(child) is not { } view)
        {
            return false;
        }

        width = MacChildGeometry.Pixels(view.Frame.Width, scale);
        height = MacChildGeometry.Pixels(view.Frame.Height, scale);
        return true;
    }

    /// <summary>Moves and sizes a view.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    /// <param name="parent">The content view of the window.</param>
    /// <param name="scale">The device pixels of one point.</param>
    /// <param name="x">The left edge in device pixels.</param>
    /// <param name="y">The top edge in device pixels.</param>
    /// <param name="width">The width in device pixels.</param>
    /// <param name="height">The height in device pixels.</param>
    internal void SetBounds(nint child, NSView parent, double scale, int x, int y, int width, int height)
    {
        if (ViewOf(child) is not { } view)
        {
            return;
        }

        var frame = MacChildGeometry.Frame(x, y, width, height, scale, parent.Frame.Height);
        view.Frame = new(frame.X, frame.Y, frame.Width, frame.Height);
    }

    /// <summary>Limits the visible part of a view with a mask layer.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    /// <param name="scale">The device pixels of one point.</param>
    /// <param name="x">The left edge of the visible part, relative to the view, in device pixels.</param>
    /// <param name="y">The top edge of the visible part, relative to the view, in device pixels.</param>
    /// <param name="width">The width of the visible part in device pixels.</param>
    /// <param name="height">The height of the visible part in device pixels.</param>
    internal void SetClip(nint child, double scale, int x, int y, int width, int height)
    {
        if (ViewOf(child) is not { } view)
        {
            return;
        }

        view.WantsLayer = true;
        var mask = MacChildGeometry.Mask(x, y, width, height, scale, view.Frame.Height, view.IsFlipped);
        var layer = new CAShapeLayer { Path = CGPath.FromRect(new(mask.X, mask.Y, mask.Width, mask.Height)) };
        if (view.Layer is { } host)
        {
            host.Mask = layer;
        }
    }

    /// <summary>Removes the mask of a view.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    internal void ClearClip(nint child)
    {
        if (ViewOf(child)?.Layer is { } layer)
        {
            layer.Mask = null;
        }
    }

    /// <summary>Shows or hides a view.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    /// <param name="visible">Whether the view is shown.</param>
    internal void SetVisible(nint child, bool visible)
    {
        if (ViewOf(child) is { } view)
        {
            view.Hidden = !visible;
        }
    }

    /// <summary>Enables or disables a view that is a control.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    /// <param name="enabled">Whether the control takes input.</param>
    internal void SetEnabled(nint child, bool enabled)
    {
        if (ViewOf(child) is NSControl control)
        {
            control.Enabled = enabled;
        }
    }

    /// <summary>Makes a view the first responder of its window.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    /// <returns>Whether the view is the first responder afterwards.</returns>
    internal bool Focus(nint child) => ViewOf(child) is { Window: { } window } view && window.MakeFirstResponder(view);

    /// <summary>Tells whether a view or one of its subviews is the first responder.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    /// <returns>Whether focus is inside the view.</returns>
    internal bool HasFocus(nint child) =>
        ViewOf(child) is { Window: { } window } view && window.FirstResponder is NSView responder && (ReferenceEquals(responder, view) || responder.IsDescendantOf(view));

    /// <summary>Gets the managed wrapper of a known view.</summary>
    /// <param name="child">The pointer to the NSView.</param>
    /// <returns>The view, or null when it is not known.</returns>
    private NSView? ViewOf(nint child) => _known.Contains(child) ? Runtime.GetNSObject<NSView>(child) : null;
}
