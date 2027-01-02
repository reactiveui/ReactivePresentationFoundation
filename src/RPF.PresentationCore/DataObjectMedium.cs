// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/winforms v11.0.0, src/System.Private.Windows.Core/src/System/Private/Windows/Ole/DragDropFormat.cs.
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;

namespace System.Windows;

/// <summary>
/// A storage medium other than global memory that a caller stored in a <see cref="DataObject"/> through OLE while it is in the drag loop of the shell.
/// The data object owns the medium and releases it when the format is set again or the holder is finalized.
/// </summary>
internal sealed partial class DataObjectMedium : IDisposable
{
    /// <summary>The flags that OLE duplicates a handle with: movable and zero filled.</summary>
    private const uint DuplicateFlags = 0x0002 | 0x0040;

    /// <summary>The clipboard format of the medium.</summary>
    private ushort _format;

    /// <summary>The medium.</summary>
    private STGMEDIUM _medium;

    /// <summary>Initializes a new instance of the <see cref="DataObjectMedium"/> class.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <param name="medium">The medium.</param>
    /// <param name="copy">Whether the caller keeps the medium, so that the holder stores a copy; otherwise the holder takes it over.</param>
    internal DataObjectMedium(ushort format, STGMEDIUM medium, bool copy)
    {
        _format = format;
        _medium = copy ? Copy(format, medium) : medium;
    }

    /// <summary>Finalizes an instance of the <see cref="DataObjectMedium"/> class.</summary>
    ~DataObjectMedium() => Release(ref _medium);

    /// <inheritdoc/>
    public void Dispose()
    {
        Release(ref _medium);
        GC.SuppressFinalize(this);
    }

    /// <summary>Gets a copy of the medium, which the caller releases.</summary>
    /// <returns>The copy, or an empty medium when the handle cannot be copied.</returns>
    internal STGMEDIUM GetData() => Copy(_format, _medium);

    /// <summary>Releases the medium and stores another one.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <param name="medium">The medium.</param>
    /// <param name="copy">Whether the caller keeps the medium.</param>
    internal void Refresh(ushort format, STGMEDIUM medium, bool copy)
    {
        Release(ref _medium);
        _format = format;
        _medium = copy ? Copy(format, medium) : medium;
    }

    /// <summary>Copies a medium: handles are duplicated, streams and storages gain a reference.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <param name="source">The medium.</param>
    /// <returns>The copy, or an empty medium when the handle cannot be copied.</returns>
    private static STGMEDIUM Copy(ushort format, STGMEDIUM source)
    {
        nint? handle = source.tymed switch
        {
            TYMED.TYMED_HGLOBAL or TYMED.TYMED_FILE or TYMED.TYMED_ENHMF or TYMED.TYMED_GDI or TYMED.TYMED_MFPICT => Duplicate(source.unionmember, format),
            TYMED.TYMED_ISTORAGE or TYMED.TYMED_ISTREAM => AddReference(source.unionmember),
            _ => 0,
        };

        return handle is { } copied ? new STGMEDIUM { tymed = source.tymed, unionmember = copied, pUnkForRelease = source.pUnkForRelease } : default;
    }

    /// <summary>Duplicates a handle, which only Windows can do; elsewhere the copy fails, as it does in WPF when the duplication fails.</summary>
    /// <param name="handle">The handle.</param>
    /// <param name="format">The clipboard format.</param>
    /// <returns>The duplicate, or null when the handle cannot be duplicated.</returns>
    private static nint? Duplicate(nint handle, ushort format)
    {
        var copy = OperatingSystem.IsWindows() && handle != 0 ? UnsafeNativeMethods.OleDuplicateData(handle, format, DuplicateFlags) : 0;
        return copy == 0 ? null : copy;
    }

    /// <summary>Adds a reference to a stream or storage.</summary>
    /// <param name="pointer">The interface pointer.</param>
    /// <returns>The pointer, or null when there is none.</returns>
    private static nint? AddReference(nint pointer)
    {
        if (pointer == 0)
        {
            return null;
        }

        _ = Marshal.AddRef(pointer);
        return pointer;
    }

    /// <summary>Releases a medium and empties it.</summary>
    /// <param name="medium">The medium.</param>
    private static void Release(ref STGMEDIUM medium)
    {
        // A medium with an owner object is freed by that owner when its last reference goes.
        if (medium.pUnkForRelease is null && medium.unionmember != 0)
        {
            if (OperatingSystem.IsWindows())
            {
                // The native STGMEDIUM is three pointer-sized words: the kind of medium (a DWORD, padded), the handle, and the owner object.
                Span<nint> native = [(nint)medium.tymed, medium.unionmember, 0];
                UnsafeNativeMethods.ReleaseStgMedium(native);
            }
            else if (medium.tymed is TYMED.TYMED_ISTREAM or TYMED.TYMED_ISTORAGE)
            {
                _ = Marshal.Release(medium.unionmember);
            }
        }

        medium = default;
    }

    /// <summary>The OLE functions that copy and release a medium on Windows.</summary>
    [SupportedOSPlatform("windows")]
    private static partial class UnsafeNativeMethods
    {
        /// <summary>Duplicates the handle of a medium (<c>OleDuplicateData</c>).</summary>
        /// <param name="source">The handle.</param>
        /// <param name="format">The clipboard format.</param>
        /// <param name="flags">The allocation flags.</param>
        /// <returns>The duplicate, or zero.</returns>
        [LibraryImport("ole32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint OleDuplicateData(nint source, ushort format, uint flags);

        /// <summary>Releases a medium (<c>ReleaseStgMedium</c>).</summary>
        /// <param name="medium">The medium.</param>
        [LibraryImport("ole32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial void ReleaseStgMedium(Span<nint> medium);
    }
}
