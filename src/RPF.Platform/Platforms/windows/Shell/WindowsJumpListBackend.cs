// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/JumpList.cs (ApplyList, AddToRecentCategory).
using System.Runtime.InteropServices;
using System.Windows.Shell;
using RPF.Platform.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform.Windows.Shell;

/// <summary>Connects the jump list of the application to the Windows taskbar through <c>ICustomDestinationList</c>.</summary>
internal sealed unsafe class WindowsJumpListBackend : IJumpListBackend
{
    /// <summary>The <c>SHARD_PATHW</c> kind.</summary>
    private const uint SharedPath = 3;

    /// <summary>The <c>SHARD_LINK</c> kind.</summary>
    private const uint SharedLink = 6;

    /// <summary>The slot of <c>SetAppID</c> in <c>ICustomDestinationList</c>.</summary>
    private const int SetAppIdSlot = 3;

    /// <summary>The slot of <c>BeginList</c> in <c>ICustomDestinationList</c>.</summary>
    private const int BeginListSlot = 4;

    /// <summary>The slot of <c>GetCount</c> in <c>IObjectArray</c>.</summary>
    private const int GetCountSlot = 3;

    /// <summary>The slot of <c>GetAt</c> in <c>IObjectArray</c>.</summary>
    private const int GetAtSlot = 4;

    /// <inheritdoc/>
    public IJumpListSession? Begin()
    {
        var list = ShellCom.Create(ShellCom.DestinationListClass, ShellCom.DestinationListInterface);
        if (list.IsNull)
        {
            return null;
        }

        try
        {
            // The application ID is respected when the application set one, because that is easy to do for a process and a window but not for a jump list.
            var appId = ReadAppId();
            if (!string.IsNullOrEmpty(appId))
            {
                fixed (char* chars = appId)
                {
                    _ = ((delegate* unmanaged[MemberFunction]<nint, char*, int>)list.Method(SetAppIdSlot))(list.Handle, chars);
                }
            }

            nint removed = 0;
            uint slots = 0;
            int hr;
            fixed (Guid* id = &ShellCom.ObjectArrayInterface)
            {
                hr = ((delegate* unmanaged[MemberFunction]<nint, uint*, Guid*, nint*, int>)list.Method(BeginListSlot))(list.Handle, &slots, id, &removed);
            }

            if (hr < ComObject.Ok)
            {
                list.Release();
                return null;
            }

            return new WindowsJumpListSession(list, ReadRemoved(new(removed)));
        }
        catch
        {
            list.Release();
            throw;
        }
    }

    /// <inheritdoc/>
    public void AddToRecent(string path) => UnsafeNativeMethods.SHAddToRecentDocs(SharedPath, path);

    /// <inheritdoc/>
    public void AddToRecent(JumpTask task)
    {
        var link = ShellItems.FromTask(task);
        if (link.IsNull)
        {
            return;
        }

        try
        {
            UnsafeNativeMethods.SHAddToRecentDocsLink(SharedLink, link.Handle);
        }
        finally
        {
            link.Release();
        }
    }

    /// <summary>Reads the explicit application user model ID of the process.</summary>
    /// <returns>The ID, or null when the process has none, which the shell signals with a failure.</returns>
    private static string? ReadAppId()
    {
        if (UnsafeNativeMethods.GetCurrentProcessExplicitAppUserModelID(out var id) < ComObject.Ok || id == 0)
        {
            return null;
        }

        try
        {
            return Marshal.PtrToStringUni(id);
        }
        finally
        {
            UnsafeNativeMethods.CoTaskMemFree(id);
        }
    }

    /// <summary>Converts the objects the user removed to jump items, and releases the array.</summary>
    /// <param name="array">The <c>IObjectArray</c> of removed destinations.</param>
    /// <returns>The items; an entry is null when an object could not be converted.</returns>
    private static List<JumpItem?> ReadRemoved(ComObject array)
    {
        List<JumpItem?> items = [];
        if (array.IsNull)
        {
            return items;
        }

        try
        {
            uint count = 0;
            _ = ((delegate* unmanaged[MemberFunction]<nint, uint*, int>)array.Method(GetCountSlot))(array.Handle, &count);
            for (uint i = 0; i < count; i++)
            {
                nint unknown = 0;
                int hr;
                fixed (Guid* id = &ShellCom.UnknownInterface)
                {
                    hr = ((delegate* unmanaged[MemberFunction]<nint, uint, Guid*, nint*, int>)array.Method(GetAtSlot))(array.Handle, i, id, &unknown);
                }

                if (hr < ComObject.Ok)
                {
                    items.Add(null);
                    continue;
                }

                var entry = new ComObject(unknown);
                items.Add(ShellItems.ToJumpItem(entry));
                entry.Release();
            }
        }
        finally
        {
            array.Release();
        }

        return items;
    }
}
