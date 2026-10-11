// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using RPF.Accessibility;

namespace RPF.Linux.AtSpi;

/// <summary>
/// Turns the neutral state set into the AT-SPI one, and names the states whose changes are announced. One table drives both, so a state is
/// described in one place.
/// </summary>
internal static class AtSpiStateMap
{
    /// <summary>The number of bits of the state set in each half sent on the wire.</summary>
    private const int HalfBits = 32;

    /// <summary>The neutral states with the AT-SPI bits they stand for and the name their change signal carries, if it is announced.</summary>
    private static readonly ImmutableArray<Row> Rows =
    [
        new(AccessibleStates.Enabled, AtSpiStates.Enabled | AtSpiStates.Sensitive, "enabled"),
        new(AccessibleStates.Showing, AtSpiStates.Showing | AtSpiStates.Visible | AtSpiStates.Opaque, "showing"),
        new(AccessibleStates.Focusable, AtSpiStates.Focusable, "focusable"),
        new(AccessibleStates.Focused, AtSpiStates.Focused, "focused"),
        new(AccessibleStates.Checkable, AtSpiStates.Checkable, null),
        new(AccessibleStates.Checked, AtSpiStates.Checked, "checked"),
        new(AccessibleStates.Indeterminate, AtSpiStates.Indeterminate, "indeterminate"),
        new(AccessibleStates.Selectable, AtSpiStates.Selectable, "selectable"),
        new(AccessibleStates.Selected, AtSpiStates.Selected, "selected"),
        new(AccessibleStates.Expandable, AtSpiStates.Expandable, "expandable"),
        new(AccessibleStates.Expanded, AtSpiStates.Expanded, "expanded"),
        new(AccessibleStates.Collapsed, AtSpiStates.Collapsed, "collapsed"),
        new(AccessibleStates.Editable, AtSpiStates.Editable, "editable"),
        new(AccessibleStates.ReadOnly, AtSpiStates.ReadOnly, "read-only"),
        new(AccessibleStates.MultiLine, AtSpiStates.MultiLine, null),
        new(AccessibleStates.SingleLine, AtSpiStates.SingleLine, null),
        new(AccessibleStates.Required, AtSpiStates.Required, "required"),
        new(AccessibleStates.Modal, AtSpiStates.Modal, "modal"),
        new(AccessibleStates.Horizontal, AtSpiStates.Horizontal, null),
        new(AccessibleStates.Vertical, AtSpiStates.Vertical, null),
        new(AccessibleStates.Active, AtSpiStates.Active, "active"),
        new(AccessibleStates.MultiSelectable, AtSpiStates.MultiSelectable, null),
        new(AccessibleStates.HasPopup, AtSpiStates.HasPopup, null),
    ];

    /// <summary>Gets the AT-SPI state set for a neutral one.</summary>
    /// <param name="states">The neutral states.</param>
    /// <returns>The AT-SPI set, with state N in bit N.</returns>
    internal static ulong ToAtSpi(AccessibleStates states)
    {
        var mask = 0UL;
        foreach (var row in Rows)
        {
            mask |= (states & row.Neutral) != 0 ? row.Bits : 0UL;
        }

        return mask;
    }

    /// <summary>Splits an AT-SPI state set into the low and high halves that go on the wire.</summary>
    /// <param name="mask">The set.</param>
    /// <returns>The low half and the high half.</returns>
    internal static (uint Low, uint High) Split(ulong mask) => ((uint)(mask & uint.MaxValue), (uint)(mask >> HalfBits));

    /// <summary>Finds the states that differ and are announced.</summary>
    /// <param name="difference">The states that changed.</param>
    /// <param name="index">The row to look at; start at zero and pass the returned value on.</param>
    /// <param name="name">The name of the next changed state's signal.</param>
    /// <param name="neutral">The neutral state.</param>
    /// <returns>The index to continue from, or -1 when no changed state is left.</returns>
    internal static int NextChanged(AccessibleStates difference, int index, out string name, out AccessibleStates neutral)
    {
        for (var row = index; row < Rows.Length; row++)
        {
            if ((difference & Rows[row].Neutral) != 0 && Rows[row].EventName is { } eventName)
            {
                name = eventName;
                neutral = Rows[row].Neutral;
                return row + 1;
            }
        }

        name = string.Empty;
        neutral = AccessibleStates.None;
        return -1;
    }

    /// <summary>One neutral state, the AT-SPI bits for it and the name of its change signal.</summary>
    /// <param name="Neutral">The neutral state.</param>
    /// <param name="Bits">The AT-SPI bits.</param>
    /// <param name="EventName">The signal name, or null when a change is not announced.</param>
    private readonly record struct Row(AccessibleStates Neutral, ulong Bits, string? EventName);
}
