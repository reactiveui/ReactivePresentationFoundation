// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using AppKit;
using CoreGraphics;
using Foundation;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>
/// The <c>NSAccessibilityElement</c> of one mirrored node. It keeps only the id of the node and asks the node table each time, so an element that
/// VoiceOver still holds after the node went away answers like an empty element instead of describing a different control. The rules that choose
/// each answer are plain types under <c>Platforms/macos-keys</c>.
/// </summary>
[Register("RpfAccessibilityElement")]
internal sealed partial class MacAccessibilityElement : NSAccessibilityElement
{
    /// <summary>The role of an element that no longer has a node.</summary>
    private const string UnknownRole = "AXUnknown";

    /// <summary>The bridge that owns the element.</summary>
    private readonly MacAccessibilityBridge _bridge;

    /// <summary>The id of the node, which stops naming a node once its slot is reused.</summary>
    private readonly uint _id;

    /// <summary>Initializes a new instance of the <see cref="MacAccessibilityElement"/> class.</summary>
    /// <param name="bridge">The bridge that owns the element.</param>
    /// <param name="id">The id of the node.</param>
    internal MacAccessibilityElement(MacAccessibilityBridge bridge, uint id)
    {
        _bridge = bridge;
        _id = id;
    }

    /// <inheritdoc />
    public override bool AccessibilityElement
    {
        get => true;
        set => base.AccessibilityElement = value;
    }

    /// <inheritdoc />
    public override string? AccessibilityRole
    {
        get => Resolve(out var store, out var slot) ? MacAccessibilityRoles.Of(store, slot).Role : UnknownRole;
        set => base.AccessibilityRole = value;
    }

    /// <inheritdoc />
    public override string? AccessibilitySubrole
    {
        get => Resolve(out var store, out var slot) ? MacAccessibilityRoles.Of(store, slot).Subrole : null;
        set => base.AccessibilitySubrole = value;
    }

    /// <inheritdoc />
    public override string? AccessibilityLabel
    {
        get => Resolve(out var store, out var slot) ? MacAccessibilityProperties.Label(store, slot) : null;
        set => base.AccessibilityLabel = value;
    }

    /// <inheritdoc />
    public override string? AccessibilityTitle
    {
        get => Resolve(out var store, out var slot) ? MacAccessibilityProperties.Title(store, slot) : null;
        set => base.AccessibilityTitle = value;
    }

    /// <inheritdoc />
    public override string? AccessibilityHelp
    {
        get => Resolve(out var store, out var slot) ? MacAccessibilityProperties.Help(store, slot) : null;
        set => base.AccessibilityHelp = value;
    }

    /// <inheritdoc />
    public override string? AccessibilityIdentifier
    {
        get => Resolve(out var store, out var slot) ? MacAccessibilityProperties.Identifier(store, slot) : null;
        set => base.AccessibilityIdentifier = value;
    }

    /// <inheritdoc />
    public override NSObject? AccessibilityValue
    {
        get => Resolve(out var store, out var slot) ? ToObject(MacAccessibilityProperties.Value(store, slot)) : null;
        set => SetValue(value);
    }

    /// <inheritdoc />
    public override NSObject? AccessibilityMinValue
    {
        get => Resolve(out var store, out var slot) && MacAccessibilityProperties.TryGetRange(store, slot, out var minimum, out _) ? NSNumber.FromDouble(minimum) : null;
        set => base.AccessibilityMinValue = value;
    }

    /// <inheritdoc />
    public override NSObject? AccessibilityMaxValue
    {
        get => Resolve(out var store, out var slot) && MacAccessibilityProperties.TryGetRange(store, slot, out _, out var maximum) ? NSNumber.FromDouble(maximum) : null;
        set => base.AccessibilityMaxValue = value;
    }

    /// <inheritdoc />
    public override NSAccessibilityOrientation AccessibilityOrientation
    {
        get => Resolve(out var store, out var slot) ? (NSAccessibilityOrientation)MacAccessibilityProperties.Orientation(store, slot) : NSAccessibilityOrientation.Unknown;
        set => base.AccessibilityOrientation = value;
    }

    /// <inheritdoc />
    public override bool AccessibilityEnabled
    {
        get => Resolve(out var store, out var slot) && MacAccessibilityProperties.IsEnabled(store, slot);
        set => base.AccessibilityEnabled = value;
    }

    /// <inheritdoc />
    public override bool AccessibilityFocused
    {
        get => Resolve(out var store, out var slot) && MacAccessibilityProperties.IsFocused(store, slot);
        set => GrabFocus(value);
    }

    /// <inheritdoc />
    public override bool AccessibilitySelected
    {
        get => Resolve(out var store, out var slot) && MacAccessibilityProperties.IsSelected(store, slot);
        set => base.AccessibilitySelected = value;
    }

    /// <inheritdoc />
    public override bool AccessibilityExpanded
    {
        get => Resolve(out var store, out var slot) && MacAccessibilityProperties.TryGetExpansion(store, slot, out var expanded) && expanded;
        set => base.AccessibilityExpanded = value;
    }

    /// <inheritdoc />
    public override CGRect AccessibilityFrame
    {
        get => Resolve(out var store, out var slot) ? ToRect(MacAccessibilityGeometry.ScreenFrame(store, slot, _bridge.ContentFrame())) : CGRect.Empty;
        set => base.AccessibilityFrame = value;
    }

    /// <inheritdoc />
    public override CGRect AccessibilityFrameInParentSpace
    {
        get => Resolve(out var store, out var slot) ? ToRect(MacAccessibilityGeometry.ParentFrame(store, slot)) : CGRect.Empty;
        set => base.AccessibilityFrameInParentSpace = value;
    }

    /// <inheritdoc />
    public override NSObject? AccessibilityParent
    {
        get => Resolve(out _, out var slot) ? _bridge.ParentOf(slot) : null;
        set => base.AccessibilityParent = value;
    }

    /// <inheritdoc />
    public override NSObject[]? AccessibilityChildren
    {
        get => Resolve(out var store, out var slot) ? _bridge.ObjectsFor(ChildrenOf(store, slot)) : [];
        set => base.AccessibilityChildren = value;
    }

    /// <inheritdoc />
    public override NSObject[]? AccessibilitySelectedChildren
    {
        get => Resolve(out var store, out var slot) ? _bridge.ObjectsFor(MacAccessibilityActions.SelectedChildren(store, slot)) : [];
        set => SetSelectedChildren(value);
    }

    /// <inheritdoc />
    public override NSObject? AccessibilityWindow
    {
        get => _bridge.CocoaWindow;
        set => base.AccessibilityWindow = value;
    }

    /// <inheritdoc />
    public override NSObject? AccessibilityTopLevelUIElement
    {
        get => _bridge.CocoaWindow;
        set => base.AccessibilityTopLevelUIElement = value;
    }

    /// <inheritdoc />
    public override bool AccessibilityPerformPress() => Perform(MacAccessibilityAction.Press);

    /// <inheritdoc />
    public override bool AccessibilityPerformShowMenu() => Perform(MacAccessibilityAction.ShowMenu);

    /// <inheritdoc />
    public override bool AccessibilityPerformIncrement() => Perform(MacAccessibilityAction.Increment);

    /// <inheritdoc />
    public override bool AccessibilityPerformDecrement() => Perform(MacAccessibilityAction.Decrement);

    /// <inheritdoc />
    public override bool IsAccessibilitySelectorAllowed(ObjCRuntime.Selector selector) =>
        !Resolve(out var store, out var slot) || MacAccessibilitySelectors.IsAllowed(store, slot, selector.Name);

    /// <summary>Converts a value of the rules to the object <c>accessibilityValue</c> answers.</summary>
    /// <param name="value">The value.</param>
    /// <returns>A string or a number object, or null when there is no value.</returns>
    private static NSObject? ToObject(in MacAccessibilityValue value) => value.Kind switch
    {
        MacValueKind.Text => new NSString(value.Text ?? string.Empty),
        MacValueKind.Number => NSNumber.FromDouble(value.Number),
        _ => null,
    };

    /// <summary>Converts a frame of the rules to a Core Graphics rectangle.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The rectangle.</returns>
    private static CGRect ToRect(in MacFrame frame) => new(frame.X, frame.Y, frame.Width, frame.Height);

    /// <summary>Gets the children of a node.</summary>
    /// <param name="store">The node table.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The slots of the children.</returns>
    private static int[] ChildrenOf(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            return store.At(slot).Children;
        }
    }

    /// <summary>Gets the node table and the slot of the node of this element.</summary>
    /// <param name="store">The node table.</param>
    /// <param name="slot">The slot of the node.</param>
    /// <returns>Whether the node is alive, which it is not once its element was dropped from the tree or the tree was disposed.</returns>
    private bool Resolve([NotNullWhen(true)] out NodeStore? store, out int slot)
    {
        slot = -1;
        store = _bridge.Tree.Store;
        return store is not null && _bridge.Tree.TryResolve(_id, out slot);
    }

    /// <summary>Carries out an action.</summary>
    /// <param name="action">The action.</param>
    /// <returns>Whether the request was started.</returns>
    private bool Perform(MacAccessibilityAction action) =>
        Resolve(out var store, out var slot) && _bridge.Tree.Requests is { } requests && MacAccessibilityActions.Perform(store, requests, slot, action);

    /// <summary>Handles <c>setAccessibilitySelectedChildren:</c>: the given children are selected and the other children of the container are not.</summary>
    /// <param name="children">The children to select.</param>
    private void SetSelectedChildren(NSObject[]? children)
    {
        if (children is null || !Resolve(out var store, out var slot) || _bridge.Tree.Requests is not { } requests)
        {
            return;
        }

        var slots = new List<int>(children.Length);
        for (var index = 0; index < children.Length; index++)
        {
            if (children[index] is MacAccessibilityElement element && element.Resolve(out _, out var childSlot))
            {
                slots.Add(childSlot);
            }
        }

        _ = MacAccessibilityActions.SetSelectedChildren(store, requests, slot, CollectionsMarshal.AsSpan(slots));
    }

    /// <summary>Moves the keyboard focus to the node.</summary>
    /// <param name="focused">Whether the node is to take the focus; a request to give it up does nothing.</param>
    private void GrabFocus(bool focused)
    {
        if (focused && Resolve(out _, out var slot) && _bridge.Tree.Requests is { } requests)
        {
            _ = requests.GrabFocus(slot);
        }
    }

    /// <summary>Handles <c>setAccessibilityValue:</c>: a string replaces the text and a number sets a range.</summary>
    /// <param name="value">The new value.</param>
    private void SetValue(NSObject? value)
    {
        if (!Resolve(out var store, out var slot) || _bridge.Tree.Requests is not { } requests)
        {
            return;
        }

        if (value is NSString text)
        {
            _ = MacAccessibilityText.SetText(store, requests, slot, text.ToString());
            return;
        }

        if (value is NSNumber number)
        {
            _ = requests.SetValue(slot, number.DoubleValue);
        }
    }
}
