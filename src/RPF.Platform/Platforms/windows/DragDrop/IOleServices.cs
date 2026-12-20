// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The operating system services that OLE drag and drop uses: global memory, clipboard format names, code pages and window coordinates. Tests replace them.</summary>
internal unsafe interface IOleServices
{
    /// <summary>Gets the ANSI code page of the system.</summary>
    int AnsiCodePage { get; }

    /// <summary>Gets the OEM code page of the system.</summary>
    int OemCodePage { get; }

    /// <summary>Allocates moveable global memory.</summary>
    /// <param name="size">The size in bytes.</param>
    /// <returns>The handle, or zero.</returns>
    nint AllocateGlobal(nuint size);

    /// <summary>Locks global memory.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The address, or zero.</returns>
    nint LockGlobal(nint handle);

    /// <summary>Unlocks global memory.</summary>
    /// <param name="handle">The handle.</param>
    void UnlockGlobal(nint handle);

    /// <summary>Gets the size of global memory.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The size in bytes.</returns>
    nuint GlobalSize(nint handle);

    /// <summary>Frees global memory.</summary>
    /// <param name="handle">The handle.</param>
    void FreeGlobal(nint handle);

    /// <summary>Frees the storage of a medium received from <c>IDataObject::GetData</c>.</summary>
    /// <param name="medium">The medium.</param>
    void ReleaseMedium(StgMedium* medium);

    /// <summary>Duplicates the handle of a medium for a format, as <c>OleDuplicateData</c> does; this default copies global memory.</summary>
    /// <param name="handle">The handle.</param>
    /// <param name="format">The clipboard format id.</param>
    /// <returns>The duplicate, or zero.</returns>
    nint DuplicateData(nint handle, ushort format)
    {
        var size = GlobalSize(handle);
        var source = LockGlobal(handle);
        if (source == 0)
        {
            return 0;
        }

        try
        {
            var copy = AllocateGlobal(size == 0 ? 1 : size);
            var target = copy == 0 ? 0 : LockGlobal(copy);
            if (target == 0)
            {
                if (copy != 0)
                {
                    FreeGlobal(copy);
                }

                return 0;
            }

            Buffer.MemoryCopy((void*)source, (void*)target, (long)size, (long)size);
            UnlockGlobal(copy);
            return copy;
        }
        finally
        {
            UnlockGlobal(handle);
        }
    }

    /// <summary>Registers a clipboard format by name.</summary>
    /// <param name="name">The format name.</param>
    /// <returns>The format id, or zero.</returns>
    ushort RegisterFormat(string name);

    /// <summary>Gets the name of a registered clipboard format.</summary>
    /// <param name="format">The format id.</param>
    /// <returns>The name, or null for a standard or unknown format.</returns>
    string? FormatName(ushort format);

    /// <summary>Converts a screen point to the client area of a window.</summary>
    /// <param name="window">The window handle.</param>
    /// <param name="point">The screen point.</param>
    /// <returns>The point in device pixels of the client area.</returns>
    PointL ScreenToClient(nint window, PointL point);

    /// <summary>Creates an enhanced metafile from the bytes of an <c>.emf</c> file.</summary>
    /// <param name="bits">The metafile bytes.</param>
    /// <returns>The <c>HENHMETAFILE</c>, or zero.</returns>
    nint CreateEnhancedMetafile(byte[] bits);

    /// <summary>Reads the bytes of an enhanced metafile, as <c>GetEnhMetaFileBits</c> returns them.</summary>
    /// <param name="metafile">The <c>HENHMETAFILE</c>.</param>
    /// <returns>The bytes, or null.</returns>
    byte[]? ReadEnhancedMetafile(nint metafile);

    /// <summary>Creates the global memory that holds a <c>METAFILEPICT</c> and the metafile it refers to.</summary>
    /// <param name="picture">The picture.</param>
    /// <returns>The global memory handle, or zero.</returns>
    nint CreateMetafilePicture(in MetafilePicture picture);

    /// <summary>Reads the <c>METAFILEPICT</c> in global memory and the bits of the metafile it refers to.</summary>
    /// <param name="memory">The global memory handle.</param>
    /// <returns>The picture, or null.</returns>
    MetafilePicture? ReadMetafilePicture(nint memory);

    /// <summary>Reads the pixels of a GDI bitmap as the bytes of a device-independent bitmap.</summary>
    /// <param name="bitmap">The <c>HBITMAP</c>.</param>
    /// <returns>The header followed by the pixels, or null.</returns>
    byte[]? ReadBitmap(nint bitmap);
}
