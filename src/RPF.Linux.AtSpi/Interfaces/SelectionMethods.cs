// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Interfaces;

/// <summary>Answers the methods of <c>org.a11y.atspi.Selection</c> for nodes that hold selectable children, such as lists and tab controls.</summary>
internal static class SelectionMethods
{
    /// <summary>Answers a method.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    internal static void Handle(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("GetSelectedChild"u8))
        {
            call.ReplyReference(NthSelectedChild(in call, reader.ReadInt32()));
        }
        else if (member.SequenceEqual("IsChildSelected"u8))
        {
            var child = ChildAt(in call, reader.ReadInt32());
            call.ReplyBool(child >= 0 && IsSelected(in call, child));
        }
        else
        {
            HandleChange(in call, member, ref reader);
        }
    }

    /// <summary>Gets the number of selected children.</summary>
    /// <param name="call">The request.</param>
    /// <returns>The count.</returns>
    internal static int SelectedCount(in AtSpiCall call)
    {
        lock (call.Store.Gate)
        {
            var count = 0;
            foreach (var child in call.Store.At(call.Slot).Children)
            {
                count += (call.Store.At(child).States & AccessibleStates.Selected) != 0 ? 1 : 0;
            }

            return count;
        }
    }

    /// <summary>Answers the methods that select or deselect one child.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    private static void HandleChange(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("SelectChild"u8) || member.SequenceEqual("DeselectChild"u8))
        {
            var child = ChildAt(in call, reader.ReadInt32());
            call.ReplyBool(child >= 0 && call.Mirror.Requests.SetChildSelected(child, member.SequenceEqual("SelectChild"u8)));
        }
        else if (member.SequenceEqual("DeselectSelectedChild"u8))
        {
            var selected = NthSelectedChild(in call, reader.ReadInt32());
            call.ReplyBool(selected >= 0 && call.Mirror.Requests.SetChildSelected(selected, selected: false));
        }
        else
        {
            HandleAll(in call, member);
        }
    }

    /// <summary>Answers the methods that act on every child.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    private static void HandleAll(in AtSpiCall call, ReadOnlySpan<byte> member)
    {
        if (member.SequenceEqual("ClearSelection"u8))
        {
            call.ReplyBool(ChangeAll(in call, selected: false));
        }
        else if (member.SequenceEqual("SelectAll"u8))
        {
            call.ReplyBool(ChangeAll(in call, selected: true));
        }
        else
        {
            call.ReplyUnknownMethod();
        }
    }

    /// <summary>Selects or deselects every child.</summary>
    /// <param name="call">The request.</param>
    /// <param name="selected">The requested state.</param>
    /// <returns>Whether every request was started.</returns>
    private static bool ChangeAll(in AtSpiCall call, bool selected)
    {
        int[] children;
        lock (call.Store.Gate)
        {
            children = call.Store.At(call.Slot).Children;
        }

        var all = true;
        foreach (var child in children)
        {
            all &= call.Mirror.Requests.SetChildSelected(child, selected);
        }

        return all;
    }

    /// <summary>Checks whether a child is selected.</summary>
    /// <param name="call">The request.</param>
    /// <param name="child">The child.</param>
    /// <returns>Whether it is selected.</returns>
    private static bool IsSelected(in AtSpiCall call, int child)
    {
        lock (call.Store.Gate)
        {
            return (call.Store.At(child).States & AccessibleStates.Selected) != 0;
        }
    }

    /// <summary>Gets the child at an index.</summary>
    /// <param name="call">The request.</param>
    /// <param name="index">The index.</param>
    /// <returns>The child's slot, or -1.</returns>
    private static int ChildAt(in AtSpiCall call, int index)
    {
        lock (call.Store.Gate)
        {
            var children = call.Store.At(call.Slot).Children;
            return (uint)index < (uint)children.Length ? children[index] : -1;
        }
    }

    /// <summary>Gets the nth selected child.</summary>
    /// <param name="call">The request.</param>
    /// <param name="number">Which selected child, from zero.</param>
    /// <returns>The child's slot, or -1.</returns>
    private static int NthSelectedChild(in AtSpiCall call, int number)
    {
        lock (call.Store.Gate)
        {
            var seen = 0;
            foreach (var child in call.Store.At(call.Slot).Children)
            {
                if ((call.Store.At(child).States & AccessibleStates.Selected) == 0)
                {
                    continue;
                }

                if (seen == number)
                {
                    return child;
                }

                seen++;
            }

            return -1;
        }
    }
}
