// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the OLE clipboard, metafile and bitmap creation calls; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Places a data object on the clipboard, or clears the clipboard when the pointer is null.</summary>
    /// <param name="data">The <c>IDataObject</c> interface pointer, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "OleSetClipboard")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int OleSetClipboard(nint data);

    /// <summary>Gets a data object that represents the clipboard.</summary>
    /// <param name="data">Receives the <c>IDataObject</c> interface pointer, which the caller releases.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "OleGetClipboard")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int OleGetClipboard(out nint data);

    /// <summary>Renders every format of the data object on the clipboard so the data outlives the process.</summary>
    /// <returns>The <c>HRESULT</c>.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "OleFlushClipboard")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int OleFlushClipboard();

    /// <summary>Asks whether a data object is the one on the clipboard.</summary>
    /// <param name="data">The <c>IDataObject</c> interface pointer.</param>
    /// <returns><c>S_OK</c> when it is on the clipboard, otherwise <c>S_FALSE</c>.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "OleIsCurrentClipboard")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int OleIsCurrentClipboard(nint data);

    /// <summary>Creates an enhanced metafile from its bits.</summary>
    /// <param name="size">The number of bytes.</param>
    /// <param name="bits">The metafile bytes.</param>
    /// <returns>The <c>HENHMETAFILE</c>, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "SetEnhMetaFileBits")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SetEnhMetaFileBits(uint size, byte* bits);

    /// <summary>Copies the bits of an enhanced metafile.</summary>
    /// <param name="metafile">The <c>HENHMETAFILE</c>.</param>
    /// <param name="size">The size of the buffer, or zero to get the size needed.</param>
    /// <param name="bits">Receives the bytes, or null.</param>
    /// <returns>The size of the metafile in bytes, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "GetEnhMetaFileBits")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetEnhMetaFileBits(nint metafile, uint size, byte* bits);

    /// <summary>Deletes an enhanced metafile.</summary>
    /// <param name="metafile">The <c>HENHMETAFILE</c>.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "DeleteEnhMetaFile")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DeleteEnhMetaFile(nint metafile);

    /// <summary>Creates a Windows-format metafile from its bits.</summary>
    /// <param name="size">The number of bytes.</param>
    /// <param name="bits">The metafile bytes.</param>
    /// <returns>The <c>HMETAFILE</c>, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "SetMetaFileBitsEx")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint SetMetaFileBitsEx(uint size, byte* bits);

    /// <summary>Copies the bits of a Windows-format metafile.</summary>
    /// <param name="metafile">The <c>HMETAFILE</c>.</param>
    /// <param name="size">The size of the buffer, or zero to get the size needed.</param>
    /// <param name="bits">Receives the bytes, or null.</param>
    /// <returns>The size of the metafile in bytes, or zero.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "GetMetaFileBitsEx")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint GetMetaFileBitsEx(nint metafile, uint size, byte* bits);

    /// <summary>Deletes a Windows-format metafile.</summary>
    /// <param name="metafile">The <c>HMETAFILE</c>.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "DeleteMetaFile")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DeleteMetaFile(nint metafile);
}
