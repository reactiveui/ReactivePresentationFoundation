// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using AppKit;
using CoreAnimation;
using CoreGraphics;

namespace RPF.Platform.MacOS;

/// <summary>Decides which input belongs to a view that an HwndHost hosts inside the content view.</summary>
internal sealed partial class MacContentView
{
    /// <summary>The number of views inside the content view, so that windows without hosted views skip the search for one.</summary>
    private int _hostedViews;

    /// <inheritdoc />
    public override void DidAddSubview(NSView subview)
    {
        base.DidAddSubview(subview);
        _hostedViews++;
    }

    /// <inheritdoc />
    public override void WillRemoveSubview(NSView subview)
    {
        base.WillRemoveSubview(subview);
        _hostedViews--;
    }

    /// <inheritdoc />
    /// <remarks>AppKit ignores a layer mask when it looks for the view under the pointer, so the clipped part of a hosted view is left to the content here.</remarks>
    [SuppressMessage("Naming", "SST1305", Justification = "AppKit names the parameter of the overridden method.")]
    public override NSView? HitTest(CGPoint aPoint)
    {
        var hit = base.HitTest(aPoint);
        if (_hostedViews == 0 || hit is null || ReferenceEquals(hit, this))
        {
            return hit;
        }

        var hosted = hit;
        while (hosted.Superview is { } parent && !ReferenceEquals(parent, this))
        {
            hosted = parent;
        }

        if (hosted.Layer?.Mask is not CAShapeLayer { Path: { } visible })
        {
            return hit;
        }

        return visible.ContainsPoint(hosted.ConvertPointFromView(aPoint, Superview), false) ? hit : this;
    }

    /// <summary>Checks whether the keyboard belongs to a hosted view.</summary>
    /// <returns>Whether the first responder of the window is inside a hosted view.</returns>
    internal bool HostedViewHasKeyboard() =>
        _hostedViews != 0 && Window?.FirstResponder is NSView responder && !ReferenceEquals(responder, this) && responder.IsDescendantOf(this);

    /// <summary>Checks whether a hosted view is under a point of the window.</summary>
    /// <param name="location">The point in window coordinates.</param>
    /// <returns>Whether a visible part of a hosted view is there.</returns>
    internal bool IsHostedViewAt(CGPoint location)
    {
        if (_hostedViews == 0 || Superview is not { } parent)
        {
            return false;
        }

        var hit = HitTest(parent.ConvertPointFromView(location, null));
        return hit is not null && !ReferenceEquals(hit, this);
    }
}
