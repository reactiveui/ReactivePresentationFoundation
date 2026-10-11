// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Cursor.cs.

namespace RPF.Platform.Windows;

/// <summary>Maps the predefined cursors to the cursor resources of the system.</summary>
internal static class WindowsCursors
{
    /// <summary>The resource id of the pen cursor, which is IDC_ARROW plus 119.</summary>
    private const nint PenId = 32_631;

    /// <summary>The resource id of the first scroll cursor, ScrollNS, which is IDC_ARROW plus 140.</summary>
    private const nint FirstScrollId = 32_652;

    /// <summary>The resource id of the arrow with a CD, which is IDC_ARROW plus 151.</summary>
    private const nint ArrowCDId = 32_663;

    /// <summary>The resource ids of the predefined cursors, indexed by <see cref="CursorType"/>; zero hides the cursor.</summary>
    private static readonly nint[] Ids =
    [
        0,
        32_648,
        32_512,
        32_650,
        32_515,
        32_651,
        32_513,
        32_646,
        32_643,
        32_645,
        32_642,
        32_644,
        32_516,
        32_514,
        32_649,
        PenId,
        FirstScrollId,
        FirstScrollId + 1,
        FirstScrollId + 2,
        FirstScrollId + 3,
        FirstScrollId + 4,
        FirstScrollId + 5,
        FirstScrollId + 6,
        FirstScrollId + 7,
        FirstScrollId + 8,
        FirstScrollId + 9,
        FirstScrollId + 10,
        ArrowCDId,
    ];

    /// <summary>Gets the resource id of a predefined cursor.</summary>
    /// <param name="type">The cursor kind.</param>
    /// <returns>The resource id, zero for the cursor that hides the pointer, or the arrow for an unknown kind.</returns>
    internal static nint IdOf(CursorType type) => (uint)type < (uint)Ids.Length ? Ids[(int)type] : Ids[(int)CursorType.Arrow];
}
