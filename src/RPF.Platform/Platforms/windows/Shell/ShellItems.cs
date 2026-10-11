// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/JumpList.cs (CreateLinkFromJumpTask, CreateItemFromJumpPath, GetJumpItemForShellObject).
using System.Runtime.InteropServices;
using System.Windows.Shell;

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Shell;

/// <summary>Turns jump items into the shell objects a destination list takes, and the objects of a destination list back into jump items.</summary>
internal static unsafe class ShellItems
{
    /// <summary>The longest path, title or description that is read back from a shortcut, in characters.</summary>
    private const int TextLength = 1024;

    /// <summary>The <c>SLGP_RAWPATH</c> flag.</summary>
    private const uint RawPath = 4;

    /// <summary>The <c>SIGDN_DESKTOPABSOLUTEPARSING</c> form of a display name.</summary>
    private const uint AbsoluteParsing = 0x80028000;

    /// <summary>The slot of <c>GetDisplayName</c> in <c>IShellItem</c>.</summary>
    private const int GetDisplayNameSlot = 5;

    /// <summary>The slot of <c>GetDescription</c> in <c>IShellLinkW</c>.</summary>
    private const int GetDescriptionSlot = 6;

    /// <summary>The slot of <c>SetDescription</c> in <c>IShellLinkW</c>.</summary>
    private const int SetDescriptionSlot = 7;

    /// <summary>The slot of <c>GetWorkingDirectory</c> in <c>IShellLinkW</c>.</summary>
    private const int GetWorkingDirectorySlot = 8;

    /// <summary>The slot of <c>SetWorkingDirectory</c> in <c>IShellLinkW</c>.</summary>
    private const int SetWorkingDirectorySlot = 9;

    /// <summary>The slot of <c>GetArguments</c> in <c>IShellLinkW</c>.</summary>
    private const int GetArgumentsSlot = 10;

    /// <summary>The slot of <c>SetArguments</c> in <c>IShellLinkW</c>.</summary>
    private const int SetArgumentsSlot = 11;

    /// <summary>The slot of <c>GetIconLocation</c> in <c>IShellLinkW</c>.</summary>
    private const int GetIconLocationSlot = 16;

    /// <summary>The slot of <c>SetIconLocation</c> in <c>IShellLinkW</c>.</summary>
    private const int SetIconLocationSlot = 17;

    /// <summary>The slot of <c>SetPath</c> in <c>IShellLinkW</c>.</summary>
    private const int SetPathSlot = 20;

    /// <summary>The slot of <c>GetPath</c> in <c>IShellLinkW</c>.</summary>
    private const int GetPathSlot = 3;

    /// <summary>The slot of <c>GetValue</c> in <c>IPropertyStore</c>.</summary>
    private const int GetValueSlot = 5;

    /// <summary>The slot of <c>SetValue</c> in <c>IPropertyStore</c>.</summary>
    private const int SetValueSlot = 6;

    /// <summary>The slot of <c>Commit</c> in <c>IPropertyStore</c>.</summary>
    private const int CommitSlot = 7;

    /// <summary>The icon index that asks for no icon.</summary>
    private const int NoIconIndex = -1;

    /// <summary>Creates the shell item of a path.</summary>
    /// <param name="path">The path item.</param>
    /// <returns>The <c>IShellItem</c>, or a null object when the path does not name an item.</returns>
    internal static ComObject FromPath(JumpPath path)
    {
        nint item = 0;
        try
        {
            fixed (Guid* id = &ShellCom.ShellItemInterface)
            {
                var hr = UnsafeNativeMethods.SHCreateItemFromParsingName(Path.GetFullPath(path.Path), 0, id, out item);
                return new(hr >= ComObject.Ok ? item : 0);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return default;
        }
    }

    /// <summary>Creates the shell link of a task. A task without a title becomes a separator.</summary>
    /// <param name="task">The task.</param>
    /// <returns>The <c>IShellLinkW</c>, or a null object when the link cannot be made.</returns>
    internal static ComObject FromTask(JumpTask task)
    {
        var link = ShellCom.Create(ShellCom.ShellLinkClass, ShellCom.ShellLinkInterface);
        if (link.IsNull)
        {
            return link;
        }

        if (TryFill(link, task))
        {
            return link;
        }

        link.Release();
        return default;
    }

    /// <summary>Converts an object of a destination list to a jump item.</summary>
    /// <param name="unknown">The object, which is a shell item or a shell link.</param>
    /// <returns>The jump item, or null when the object is neither.</returns>
    internal static JumpItem? ToJumpItem(ComObject unknown)
    {
        if (unknown.QueryInterface(ShellCom.ShellItemInterface, out var item) >= ComObject.Ok)
        {
            try
            {
                var name = ReadDisplayName(item);
                return name is null ? null : new JumpPath { Path = name };
            }
            finally
            {
                item.Release();
            }
        }

        if (unknown.QueryInterface(ShellCom.ShellLinkInterface, out var link) < ComObject.Ok)
        {
            return null;
        }

        try
        {
            return ReadTask(link);
        }
        finally
        {
            link.Release();
        }
    }

    /// <summary>Sets the properties of a shell link from a task.</summary>
    /// <param name="link">The link.</param>
    /// <param name="task">The task.</param>
    /// <returns>Whether every property could be set.</returns>
    private static bool TryFill(ComObject link, JumpTask task)
    {
        var program = string.IsNullOrEmpty(task.ApplicationPath) ? Environment.ProcessPath ?? string.Empty : task.ApplicationPath;

        // The working directory, arguments and description are optional; a working directory that does not exist yet is the shell's to handle.
        return SetText(link, SetPathSlot, program)
            && SetOptionalText(link, SetWorkingDirectorySlot, task.WorkingDirectory)
            && SetOptionalText(link, SetArgumentsSlot, task.Arguments)
            && SetOptionalText(link, SetDescriptionSlot, task.Description)
            && (task.IconResourceIndex == NoIconIndex || SetIcon(link, task))
            && SetTitle(link, task.Title);
    }

    /// <summary>Sets one of the text properties of a shell link when there is a text.</summary>
    /// <param name="link">The link.</param>
    /// <param name="slot">The slot of the setter.</param>
    /// <param name="text">The text, or null or empty to leave the property alone.</param>
    /// <returns>Whether the property was left alone or the shell accepted it.</returns>
    private static bool SetOptionalText(ComObject link, int slot, string? text) => string.IsNullOrEmpty(text) || SetText(link, slot, text);

    /// <summary>Sets one of the text properties of a shell link.</summary>
    /// <param name="link">The link.</param>
    /// <param name="slot">The slot of the setter.</param>
    /// <param name="text">The text.</param>
    /// <returns>Whether the shell accepted it.</returns>
    private static bool SetText(ComObject link, int slot, string text)
    {
        fixed (char* chars = text)
        {
            return ((delegate* unmanaged[MemberFunction]<nint, char*, int>)link.Method(slot))(link.Handle, chars) >= ComObject.Ok;
        }
    }

    /// <summary>Sets the icon of a shell link.</summary>
    /// <param name="link">The link.</param>
    /// <param name="task">The task, which names the file and the index.</param>
    /// <returns>Whether the shell accepted it.</returns>
    private static bool SetIcon(ComObject link, JumpTask task)
    {
        var resource = string.IsNullOrEmpty(task.IconResourcePath) ? Environment.ProcessPath ?? string.Empty : task.IconResourcePath;
        fixed (char* chars = resource)
        {
            return ((delegate* unmanaged[MemberFunction]<nint, char*, int, int>)link.Method(SetIconLocationSlot))(link.Handle, chars, task.IconResourceIndex) >= ComObject.Ok;
        }
    }

    /// <summary>Sets the title of a shell link, or marks it as a separator when it has none.</summary>
    /// <param name="link">The link.</param>
    /// <param name="title">The title.</param>
    /// <returns>Whether the shell accepted it.</returns>
    private static bool SetTitle(ComObject link, string? title)
    {
        if (link.QueryInterface(ShellCom.PropertyStoreInterface, out var store) < ComObject.Ok)
        {
            return false;
        }

        byte* value = stackalloc byte[PropVariantMemory.Size];
        if (string.IsNullOrEmpty(title))
        {
            PropVariantMemory.WriteBoolean(value, true);
        }
        else
        {
            PropVariantMemory.WriteString(value, title);
        }

        var key = string.IsNullOrEmpty(title) ? PropertyKey.IsSeparator : PropertyKey.Title;
        try
        {
            var set = ((delegate* unmanaged[MemberFunction]<nint, PropertyKey*, byte*, int>)store.Method(SetValueSlot))(store.Handle, &key, value);
            return set >= ComObject.Ok && ((delegate* unmanaged[MemberFunction]<nint, int>)store.Method(CommitSlot))(store.Handle) >= ComObject.Ok;
        }
        finally
        {
            _ = UnsafeNativeMethods.PropVariantClear(value);
            store.Release();
        }
    }

    /// <summary>Reads the absolute parsing name of a shell item.</summary>
    /// <param name="item">The shell item.</param>
    /// <returns>The name, or null when it cannot be read.</returns>
    private static string? ReadDisplayName(ComObject item)
    {
        nint name = 0;
        if (((delegate* unmanaged[MemberFunction]<nint, uint, nint*, int>)item.Method(GetDisplayNameSlot))(item.Handle, AbsoluteParsing, &name) < ComObject.Ok)
        {
            return null;
        }

        try
        {
            return Marshal.PtrToStringUni(name);
        }
        finally
        {
            UnsafeNativeMethods.CoTaskMemFree(name);
        }
    }

    /// <summary>Reads a task from a shell link.</summary>
    /// <param name="link">The link.</param>
    /// <returns>The task.</returns>
    private static JumpTask ReadTask(ComObject link)
    {
        var task = new JumpTask
        {
            ApplicationPath = ReadText(link, GetPathSlot, RawPath, true),
            Arguments = ReadText(link, GetArgumentsSlot, 0, false),
            Description = ReadText(link, GetDescriptionSlot, 0, false),
            WorkingDirectory = ReadText(link, GetWorkingDirectorySlot, 0, false),
        };
        Span<char> icon = stackalloc char[TextLength];
        var index = 0;
        fixed (char* chars = icon)
        {
            _ = ((delegate* unmanaged[MemberFunction]<nint, char*, int, int*, int>)link.Method(GetIconLocationSlot))(link.Handle, chars, TextLength, &index);
            task.IconResourcePath = new(chars);
        }

        task.IconResourceIndex = index;
        task.Title = ReadTitle(link);
        return task;
    }

    /// <summary>Reads a text property of a shell link through one of its getters.</summary>
    /// <param name="link">The link.</param>
    /// <param name="slot">The slot of the getter.</param>
    /// <param name="flags">The flags of <c>GetPath</c>.</param>
    /// <param name="isPath">Whether the getter is <c>GetPath</c>, which takes a find data structure and flags.</param>
    /// <returns>The text.</returns>
    private static string ReadText(ComObject link, int slot, uint flags, bool isPath)
    {
        Span<char> buffer = stackalloc char[TextLength];
        fixed (char* chars = buffer)
        {
            _ = isPath
                ? ((delegate* unmanaged[MemberFunction]<nint, char*, int, nint, uint, int>)link.Method(slot))(link.Handle, chars, TextLength, 0, flags)
                : ((delegate* unmanaged[MemberFunction]<nint, char*, int, int>)link.Method(slot))(link.Handle, chars, TextLength);
            return new(chars);
        }
    }

    /// <summary>Reads the title of a shell link from its property store.</summary>
    /// <param name="link">The link.</param>
    /// <returns>The title, which is empty when there is none.</returns>
    private static string ReadTitle(ComObject link)
    {
        if (link.QueryInterface(ShellCom.PropertyStoreInterface, out var store) < ComObject.Ok)
        {
            return string.Empty;
        }

        var key = PropertyKey.Title;
        byte* value = stackalloc byte[PropVariantMemory.Size];
        new Span<byte>(value, PropVariantMemory.Size).Clear();
        try
        {
            var hr = ((delegate* unmanaged[MemberFunction]<nint, PropertyKey*, byte*, int>)store.Method(GetValueSlot))(store.Handle, &key, value);
            return hr >= ComObject.Ok ? PropVariantMemory.ReadString(value) ?? string.Empty : string.Empty;
        }
        finally
        {
            _ = UnsafeNativeMethods.PropVariantClear(value);
            store.Release();
        }
    }
}
