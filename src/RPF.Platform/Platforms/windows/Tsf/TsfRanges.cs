// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextStore.cs.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Reads positions from the <c>ITfRange</c> and <c>ITfCompositionView</c> objects that the text services hand to the text store.</summary>
internal static unsafe class TsfRanges
{
    /// <summary>Reads the extent of a composition view or of a range as a range of the document.</summary>
    /// <param name="pointer">The interface pointer of an <c>ITfCompositionView</c> or an <c>ITfRange</c>.</param>
    /// <param name="isView">Whether the pointer is a composition view, which names its range, or a range.</param>
    /// <returns>The start and end of the range, or null when the text services refused.</returns>
    internal static (int Start, int End)? ReadExtent(nint pointer, bool isView)
    {
        if (pointer == 0)
        {
            return null;
        }

        var range = pointer;
        if (isView)
        {
            nint found;
            if (OleConstants.Failed(TsfClient.Call(pointer, TsfClient.ViewGetRangeSlot, (nint)(&found))) || found == 0)
            {
                return null;
            }

            range = found;
        }

        try
        {
            return ReadRangeExtent(range);
        }
        finally
        {
            if (isView)
            {
                _ = ComClient.Release(range);
            }
        }
    }

    /// <summary>Reads the extent of a range through <c>ITfRangeACP</c>.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The start and end of the range, or null when the range has no document position.</returns>
    private static (int Start, int End)? ReadRangeExtent(nint range)
    {
        if (OleConstants.Failed(ComClient.QueryInterface(range, TsfConstants.RangeAcp, out var acp)) || acp == 0)
        {
            return null;
        }

        try
        {
            var anchor = 0;
            var count = 0;
            var result = ((delegate* unmanaged[Stdcall]<nint, int*, int*, int>)TsfClient.Slot(acp, TsfClient.RangeGetExtentSlot))(acp, &anchor, &count);
            return OleConstants.Failed(result) ? null : (anchor, anchor + count);
        }
        finally
        {
            _ = ComClient.Release(acp);
        }
    }
}
