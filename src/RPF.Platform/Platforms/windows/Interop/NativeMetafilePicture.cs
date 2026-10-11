// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>METAFILEPICT</c> that <c>CF_METAFILEPICT</c> global memory holds.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct NativeMetafilePicture
{
    /// <summary>Gets or sets the mapping mode.</summary>
    internal int Mapping { get; set; }

    /// <summary>Gets or sets the horizontal extent.</summary>
    internal int Width { get; set; }

    /// <summary>Gets or sets the vertical extent.</summary>
    internal int Height { get; set; }

    /// <summary>Gets or sets the <c>HMETAFILE</c> of the picture.</summary>
    internal nint Metafile { get; set; }
}
