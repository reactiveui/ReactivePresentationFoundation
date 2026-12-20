// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the OLE drag and drop calls and the code page and bitmap calls they need; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Initializes OLE on the calling thread as a single-threaded apartment.</summary>
    /// <param name="reserved">Reserved, must be zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "OleInitialize")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int OleInitialize(nint reserved);

    /// <summary>Closes OLE on the calling thread after a successful <c>OleInitialize</c>.</summary>
    [LibraryImport("ole32.dll", EntryPoint = "OleUninitialize")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial void OleUninitialize();

    /// <summary>Makes a window a drop target.</summary>
    /// <param name="window">The window.</param>
    /// <param name="target">The <c>IDropTarget</c> interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "RegisterDragDrop")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int RegisterDragDrop(nint window, nint target);

    /// <summary>Stops a window from being a drop target.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "RevokeDragDrop")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int RevokeDragDrop(nint window);

    /// <summary>Runs a drag and drop operation until the data is dropped or the drag is cancelled.</summary>
    /// <param name="data">The <c>IDataObject</c> interface pointer.</param>
    /// <param name="source">The <c>IDropSource</c> interface pointer.</param>
    /// <param name="allowedEffects">The effects the source allows.</param>
    /// <param name="effect">Receives the effect the target applied.</param>
    /// <returns>The <c>HRESULT</c>: <c>DRAGDROP_S_DROP</c>, <c>DRAGDROP_S_CANCEL</c> or an error.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "DoDragDrop")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DoDragDrop(nint data, nint source, uint allowedEffects, uint* effect);

    /// <summary>Duplicates the handle of a medium for a clipboard format.</summary>
    /// <param name="source">The handle.</param>
    /// <param name="format">The clipboard format id.</param>
    /// <param name="flags">The <c>GMEM_</c> allocation flags of a global memory duplicate.</param>
    /// <returns>The duplicate, or zero.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "OleDuplicateData")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint OleDuplicateData(nint source, ushort format, uint flags);

    /// <summary>Frees the storage of a medium that was received from <c>IDataObject::GetData</c>.</summary>
    /// <param name="medium">The medium.</param>
    [LibraryImport("ole32.dll", EntryPoint = "ReleaseStgMedium")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial void ReleaseStgMedium(StgMedium* medium);

    /// <summary>Gets the ANSI code page of the system.</summary>
    /// <returns>The code page.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GetACP")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetAnsiCodePage();

    /// <summary>Gets the OEM code page of the system.</summary>
    /// <returns>The code page.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GetOEMCP")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetOemCodePage();

    /// <summary>Gets the description of a GDI object.</summary>
    /// <param name="handle">The GDI object.</param>
    /// <param name="size">The size of the buffer.</param>
    /// <param name="buffer">Receives the description.</param>
    /// <returns>The number of bytes written, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "GetObjectW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetObject(nint handle, int size, NativeBitmap* buffer);

    /// <summary>Copies the pixels of a bitmap in the format of a device-independent bitmap.</summary>
    /// <param name="device">The device context.</param>
    /// <param name="bitmap">The bitmap.</param>
    /// <param name="start">The first scan line.</param>
    /// <param name="lines">The number of scan lines.</param>
    /// <param name="bits">Receives the pixels.</param>
    /// <param name="header">The format of the pixels.</param>
    /// <param name="usage">The colour usage.</param>
    /// <returns>The number of scan lines copied, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "GetDIBits")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetDIBits(nint device, nint bitmap, uint start, uint lines, byte* bits, BitmapInfoHeader* header, uint usage);
}
