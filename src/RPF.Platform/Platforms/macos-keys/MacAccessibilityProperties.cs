// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>Reads what <c>NSAccessibility</c> asks of an element (label, title, value, help, state) from the node table. Every method takes the store lock itself.</summary>
internal static class MacAccessibilityProperties
{
    /// <summary>The value of a check box that is on.</summary>
    internal const double CheckedValue = 1;

    /// <summary>The value of a check box that is neither on nor off.</summary>
    internal const double MixedValue = 2;

    /// <summary>The character that stands for each character of a password.</summary>
    private const char PasswordCharacter = '•';

    /// <summary>The orientation value of an element without one (<c>NSAccessibilityOrientationUnknown</c>).</summary>
    private const int UnknownOrientation = 0;

    /// <summary>The orientation value of a vertical element (<c>NSAccessibilityOrientationVertical</c>).</summary>
    private const int VerticalOrientation = 1;

    /// <summary>The orientation value of a horizontal element (<c>NSAccessibilityOrientationHorizontal</c>).</summary>
    private const int HorizontalOrientation = 2;

    /// <summary>Gets the label (<c>accessibilityLabel</c>) of a node.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The name for roles that carry it as a label, otherwise null.</returns>
    internal static string? Label(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            var role = MacAccessibilityRoles.Of(store, slot).Role;
            return role == MacAccessibilityNames.StaticText || MacAccessibilityRoles.HasTitle(role) ? null : NullIfEmpty(node.Name);
        }
    }

    /// <summary>Gets the title (<c>accessibilityTitle</c>) of a node.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The name for roles that carry it as a title, otherwise null.</returns>
    internal static string? Title(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            var role = MacAccessibilityRoles.Of(store, slot).Role;
            return MacAccessibilityRoles.HasTitle(role) ? NullIfEmpty(store.At(slot).Name) : null;
        }
    }

    /// <summary>Gets the help text (<c>accessibilityHelp</c>) of a node.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The description, or null when there is none.</returns>
    internal static string? Help(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            return NullIfEmpty(store.At(slot).Description);
        }
    }

    /// <summary>Gets the identifier (<c>accessibilityIdentifier</c>) of a node.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The automation identifier, or null when there is none.</returns>
    internal static string? Identifier(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            return NullIfEmpty(store.At(slot).AutomationId);
        }
    }

    /// <summary>Gets the value (<c>accessibilityValue</c>) of a node.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The value: a number for check boxes, radio buttons, tabs and range elements, a string for text, otherwise none.</returns>
    internal static MacAccessibilityValue Value(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            var role = MacAccessibilityRoles.Of(store, slot).Role;
            return (node.Capabilities & AccessibleCapabilities.RangeValue) != 0 ? MacAccessibilityValue.OfNumber(node.Current) : role switch
            {
                MacAccessibilityNames.CheckBox or MacAccessibilityNames.RadioButton or MacAccessibilityNames.MenuItem => MacAccessibilityValue.OfNumber(StateNumber(node.States)),
                MacAccessibilityNames.StaticText => MacAccessibilityValue.OfText(node.Text ?? node.Name),
                MacAccessibilityNames.TextField or MacAccessibilityNames.TextArea or MacAccessibilityNames.ComboBox => TextValue(ref node),
                _ => MacAccessibilityValue.None,
            };
        }
    }

    /// <summary>Gets the minimum and maximum of a range element.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="minimum">The smallest value.</param>
    /// <param name="maximum">The largest value.</param>
    /// <returns>Whether the node is a range element.</returns>
    internal static bool TryGetRange(NodeStore store, int slot, out double minimum, out double maximum)
    {
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            minimum = node.Minimum;
            maximum = node.Maximum;
            return (node.Capabilities & AccessibleCapabilities.RangeValue) != 0;
        }
    }

    /// <summary>Tells whether a node is enabled.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>Whether it is.</returns>
    internal static bool IsEnabled(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            return (store.At(slot).States & AccessibleStates.Enabled) != 0;
        }
    }

    /// <summary>Tells whether a node holds the keyboard focus.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>Whether it does.</returns>
    internal static bool IsFocused(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            return store.FocusedSlot == slot || (store.At(slot).States & AccessibleStates.Focused) != 0;
        }
    }

    /// <summary>Tells whether a node is selected.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>Whether it is.</returns>
    internal static bool IsSelected(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            return (store.At(slot).States & AccessibleStates.Selected) != 0;
        }
    }

    /// <summary>Tells whether a node can be opened and whether it is open.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="expanded">Whether the node is open.</param>
    /// <returns>Whether the node can be opened and closed.</returns>
    internal static bool TryGetExpansion(NodeStore store, int slot, out bool expanded)
    {
        lock (store.Gate)
        {
            var states = store.At(slot).States;
            expanded = (states & AccessibleStates.Expanded) != 0;
            return (states & AccessibleStates.Expandable) != 0;
        }
    }

    /// <summary>Gets the orientation (<c>accessibilityOrientation</c>) of a node.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>1 for vertical, 2 for horizontal and 0 for none, the values of <c>NSAccessibilityOrientation</c>.</returns>
    internal static int Orientation(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            var states = store.At(slot).States;
            if ((states & AccessibleStates.Vertical) != 0)
            {
                return VerticalOrientation;
            }

            return (states & AccessibleStates.Horizontal) != 0 ? HorizontalOrientation : UnknownOrientation;
        }
    }

    /// <summary>Turns an empty string into null, as AppKit treats a missing label.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text, or null when it is empty.</returns>
    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;

    /// <summary>Gets the number a check box or a selectable element shows.</summary>
    /// <param name="states">The states.</param>
    /// <returns>1 when on or selected, 2 when mixed, 0 otherwise.</returns>
    private static double StateNumber(AccessibleStates states)
    {
        if ((states & AccessibleStates.Indeterminate) != 0)
        {
            return MixedValue;
        }

        return (states & (AccessibleStates.Checked | AccessibleStates.Selected)) != 0 ? CheckedValue : 0;
    }

    /// <summary>Gets the string value of a text element, hiding a password behind bullets.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The value, or none when the element has no text.</returns>
    private static MacAccessibilityValue TextValue(ref NodeData node)
    {
        if (node.Text is not { } text)
        {
            return MacAccessibilityValue.None;
        }

        return MacAccessibilityValue.OfText((node.Flags & AccessibleNodeFlags.Password) != 0 ? new(PasswordCharacter, text.Length) : text);
    }
}
