// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Preserves shortcut registration order across GTK 3 sidebar rebuilds.</summary>
internal static class GtkShortcutOrder
{
    /// <summary>Run after GtkContainer has inserted the new row.</summary>
    private const int ConnectAfter = 1;

    /// <summary>GTK 3 computer section.</summary>
    private const int Computer = 1;

    /// <summary>GTK 3 built-in row kind, also used for application shortcuts.</summary>
    private const int BuiltIn = 1;

    /// <summary>Attaches once to the persistent list before the first shortcut registration.</summary>
    /// <param name="chooser">The chooser containing the places sidebar.</param>
    internal static unsafe void Attach(nint chooser)
    {
        var sidebar = Find(chooser, NativeMethods.SidebarType());
        var list = Find(sidebar, NativeMethods.SidebarListType());
        var type = NativeMethods.SidebarTypeByName("GtkSidebarRow");
        if (list != 0 && type != 0)
        {
            _ = NativeMethods.Connect(list, "add", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nuint, void>)&Added, (nint)type, 0, ConnectAfter);
        }
    }

    /// <summary>Finds a borrowed GTK descendant by native type.</summary>
    /// <param name="widget">The subtree root.</param>
    /// <param name="type">The GTK type to find.</param>
    /// <returns>The matching widget or zero.</returns>
    internal static nint Find(nint widget, nuint type)
    {
        if (widget == 0 || NativeMethods.IsInstanceOf(widget, type) != 0)
        {
            return widget;
        }

        if (NativeMethods.IsInstanceOf(widget, NativeMethods.GetStartupContainerType()) == 0)
        {
            return 0;
        }

        var children = NativeMethods.GetStartupChildren(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var found = Find(Marshal.ReadIntPtr(node), type);
                if (found != 0)
                {
                    return found;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeStartupChildren(children);
        }
    }

    /// <summary>Moves later registrations behind a shortcut whose metadata arrived late.</summary>
    /// <param name="list">The sidebar list.</param>
    /// <param name="added">The newly inserted row.</param>
    /// <param name="type">The native sidebar row type.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static void Added(nint list, nint added, nuint type)
    {
        var order = Order(added, type);
        if (order < 0)
        {
            return;
        }

        // GTK sorts the computer section stably but completes shortcut lookups
        // asynchronously. Only application rows can have a positive index among
        // built-ins. Never detach index zero (also used by Home and Desktop).
        var index = 0;
        var remaining = NativeMethods.SidebarIndex(added);
        while (remaining > 0)
        {
            remaining--;
            var row = NativeMethods.SidebarRowAt(list, index);
            if (row == 0 || row == added)
            {
                return;
            }

            if (Order(row, type) <= order)
            {
                index++;
                continue;
            }

            MoveToEnd(list, row);
        }
    }

    /// <summary>Reads the registration index only for built-in computer rows.</summary>
    /// <param name="row">The borrowed row.</param>
    /// <param name="type">The native sidebar row type.</param>
    /// <returns>The registration index or a negative value for unrelated rows.</returns>
    private static int Order(nint row, nuint type)
    {
        if (NativeMethods.IsInstanceOf(row, type) == 0)
        {
            return -1;
        }

        NativeMethods.SidebarProperties(row, "section-type", out var section, "place-type", out var kind, "order-index", out var index, 0);
        return section == Computer && kind == BuiltIn ? index : -1;
    }

    /// <summary>Reinserts a retained row through the list API without emitting another container add.</summary>
    /// <param name="list">The owning list.</param>
    /// <param name="row">The application shortcut row.</param>
    private static void MoveToEnd(nint list, nint row)
    {
        var selected = NativeMethods.SidebarRowSelected(row) != 0;
        _ = NativeMethods.RefStartupSeat(row);
        try
        {
            NativeMethods.RemoveSidebarRow(list, row);
            NativeMethods.InsertSidebarRow(list, row, -1);
            if (selected)
            {
                // Removing a row clears the list's selection pointer but leaves
                // the row's own selected flag set. Clear it before reselecting.
                NativeMethods.SelectSidebarRow(list, 0);
                NativeMethods.SelectSidebarRow(list, row);
            }
        }
        finally
        {
            NativeMethods.UnrefParent(row);
        }
    }
}
