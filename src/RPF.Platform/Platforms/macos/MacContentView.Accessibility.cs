// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using CoreGraphics;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>The accessibility part of the content view: it answers for the nodes at the top of the window and finds the element under a point.</summary>
internal sealed partial class MacContentView
{
    /// <inheritdoc />
    public override NSObject[]? AccessibilityChildren
    {
        get => Accessibility?.TopLevelElements() ?? base.AccessibilityChildren;
        set => base.AccessibilityChildren = value;
    }

    /// <summary>Gets or sets the bridge that serves the peer tree of the window, or null while the window serves none.</summary>
    internal MacAccessibilityBridge? Accessibility { get; set; }

    /// <inheritdoc />
    public override NSObject GetAccessibilityHitTest(CGPoint point) => Accessibility?.HitTest(point) ?? base.GetAccessibilityHitTest(point);

    /// <inheritdoc />
    public override NSObject GetAccessibilityFocusedUIElement() => Accessibility?.FocusedElement() ?? base.GetAccessibilityFocusedUIElement();
}
