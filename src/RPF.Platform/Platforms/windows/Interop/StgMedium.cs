// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the OLE <c>STGMEDIUM</c>: a storage kind, the handle or interface pointer it holds and an object that releases it.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct StgMedium
{
    /// <summary>Gets or sets the storage kind, one of the <c>TYMED_</c> values.</summary>
    internal uint Medium { get; set; }

    /// <summary>Gets or sets the global memory handle, GDI handle or interface pointer, by storage kind.</summary>
    internal nint Handle { get; set; }

    /// <summary>Gets or sets the object that releases the storage, or null when the receiver releases it with <c>ReleaseStgMedium</c>.</summary>
    internal nint Owner { get; set; }
}
