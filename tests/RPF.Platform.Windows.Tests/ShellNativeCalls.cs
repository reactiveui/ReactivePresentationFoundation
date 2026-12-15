// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Shell;

namespace RPF.Platform.Windows.Tests;

/// <summary>Calls the methods of the shell COM objects of the checks through their function tables.</summary>
internal static unsafe class ShellNativeCalls
{
    /// <summary>The slot of <c>HrInit</c> in <c>ITaskbarList</c>.</summary>
    private const int HrInitSlot = 3;

    /// <summary>The slot of <c>SetProgressValue</c> in <c>ITaskbarList3</c>.</summary>
    private const int SetProgressValueSlot = 9;

    /// <summary>The slot of <c>SetProgressState</c> in <c>ITaskbarList3</c>.</summary>
    private const int SetProgressStateSlot = 10;

    /// <summary>The slot of <c>SetThumbnailTooltip</c> in <c>ITaskbarList3</c>.</summary>
    private const int SetThumbnailTooltipSlot = 19;

    /// <summary>The slot of <c>DeleteList</c> in <c>ICustomDestinationList</c>.</summary>
    private const int DeleteListSlot = 10;

    /// <summary>Initializes a taskbar list and sets the progress and the thumbnail text of a window.</summary>
    /// <param name="list">The <c>ITaskbarList3</c>.</param>
    /// <param name="window">The window handle.</param>
    /// <param name="flag">The progress state flag.</param>
    /// <param name="completed">The completed part.</param>
    /// <param name="total">The total.</param>
    /// <param name="tooltip">The thumbnail text.</param>
    /// <returns>The HRESULTs of <c>HrInit</c>, <c>SetProgressState</c>, <c>SetProgressValue</c> and <c>SetThumbnailTooltip</c>.</returns>
    internal static (int Initialized, int State, int Value, int Tooltip) Progress(ComObject list, nint window, uint flag, ulong completed, ulong total, string tooltip)
    {
        var initialized = ((delegate* unmanaged[MemberFunction]<nint, int>)list.Method(HrInitSlot))(list.Handle);
        var state = ((delegate* unmanaged[MemberFunction]<nint, nint, uint, int>)list.Method(SetProgressStateSlot))(list.Handle, window, flag);
        var value = ((delegate* unmanaged[MemberFunction]<nint, nint, ulong, ulong, int>)list.Method(SetProgressValueSlot))(list.Handle, window, completed, total);
        int text;
        fixed (char* chars = tooltip)
        {
            text = ((delegate* unmanaged[MemberFunction]<nint, nint, char*, int>)list.Method(SetThumbnailTooltipSlot))(list.Handle, window, chars);
        }

        return (initialized, state, value, text);
    }

    /// <summary>Deletes the committed destination list of an application ID.</summary>
    /// <param name="list">The <c>ICustomDestinationList</c>.</param>
    /// <param name="applicationId">The application ID.</param>
    /// <returns>The HRESULT.</returns>
    internal static int DeleteList(ComObject list, string applicationId)
    {
        fixed (char* chars = applicationId)
        {
            return ((delegate* unmanaged[MemberFunction]<nint, char*, int>)list.Method(DeleteListSlot))(list.Handle, chars);
        }
    }
}
