// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Converts between the drag operations of AppKit (<c>NSDragOperation</c>) and the drag effects of WPF. It uses no AppKit type, so it is tested on every platform.</summary>
internal static class MacDragOperations
{
    /// <summary>The operation mask that allows every operation, as AppKit passes it for a source that does not limit the destination.</summary>
    internal const ulong Every = ulong.MaxValue;

    /// <summary>The value of <c>NSDragOperationNone</c>.</summary>
    internal const ulong None = 0;

    /// <summary>The value of <c>NSDragOperationCopy</c>.</summary>
    internal const ulong Copy = 1;

    /// <summary>The value of <c>NSDragOperationLink</c>.</summary>
    internal const ulong Link = 2;

    /// <summary>The value of <c>NSDragOperationGeneric</c>: the destination decides what it does with the data.</summary>
    internal const ulong Generic = 4;

    /// <summary>The value of <c>NSDragOperationMove</c>.</summary>
    internal const ulong Move = 16;

    /// <summary>The value of <c>NSDragOperationDelete</c>: the data goes to the trash.</summary>
    internal const ulong Delete = 32;

    /// <summary>Converts the operations a source allows to the effects a WPF drop target may apply.</summary>
    /// <param name="mask">The operations as a mask of <c>NSDragOperation</c>.</param>
    /// <returns>The effects; a generic operation allows copying and moving, because the destination decides.</returns>
    internal static DragDropEffects ToEffects(ulong mask)
    {
        var effects = DragDropEffects.None;
        if ((mask & (Copy | Generic)) != 0)
        {
            effects |= DragDropEffects.Copy;
        }

        if ((mask & (Move | Generic | Delete)) != 0)
        {
            effects |= DragDropEffects.Move;
        }

        return (mask & Link) != 0 ? effects | DragDropEffects.Link : effects;
    }

    /// <summary>Converts the effect a WPF drop target applies to the one operation AppKit takes as the answer of a destination.</summary>
    /// <param name="effect">The effect the target chose.</param>
    /// <param name="sourceMask">The operations the source allows.</param>
    /// <returns>Move, else copy, else link when the source allows it; the generic operation when the source allows only that; otherwise none.</returns>
    internal static ulong ToOperation(DragDropEffects effect, ulong sourceMask)
    {
        if ((effect & DragDropEffects.Move) != 0 && (sourceMask & Move) != 0)
        {
            return Move;
        }

        if ((effect & DragDropEffects.Copy) != 0 && (sourceMask & Copy) != 0)
        {
            return Copy;
        }

        if ((effect & DragDropEffects.Link) != 0 && (sourceMask & Link) != 0)
        {
            return Link;
        }

        var accepted = (effect & (DragDropEffects.Move | DragDropEffects.Copy | DragDropEffects.Link)) != 0;
        return accepted && (sourceMask & Generic) != 0 ? Generic : None;
    }

    /// <summary>Converts the effects a WPF drag source allows to the operations AppKit offers the destination.</summary>
    /// <param name="effects">The allowed effects.</param>
    /// <returns>The mask of <c>NSDragOperation</c>.</returns>
    internal static ulong ToMask(DragDropEffects effects)
    {
        var mask = None;
        if ((effects & DragDropEffects.Copy) != 0)
        {
            mask |= Copy;
        }

        if ((effects & DragDropEffects.Move) != 0)
        {
            mask |= Move;
        }

        return (effects & DragDropEffects.Link) != 0 ? mask | Link : mask;
    }

    /// <summary>Converts the operation a destination performed to the effect a WPF drag source reports.</summary>
    /// <param name="operation">The operation, as <c>NSDragOperation</c>.</param>
    /// <returns>The effect; a delete operation counts as move because the source removes the data, and a generic operation as copy.</returns>
    internal static DragDropEffects ToEffect(ulong operation)
    {
        if ((operation & (Move | Delete)) != 0)
        {
            return DragDropEffects.Move;
        }

        if ((operation & (Copy | Generic)) != 0)
        {
            return DragDropEffects.Copy;
        }

        return (operation & Link) != 0 ? DragDropEffects.Link : DragDropEffects.None;
    }
}
