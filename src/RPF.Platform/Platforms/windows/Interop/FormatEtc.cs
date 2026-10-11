// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the OLE <c>FORMATETC</c>: a clipboard format, a target device, an aspect, a part index and the storage kinds accepted.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct FormatEtc
{
    /// <summary>Gets or sets the clipboard format (<c>CLIPFORMAT</c>, 16 bits).</summary>
    internal ushort Format { get; set; }

    /// <summary>Gets or sets the target device, which is always null here.</summary>
    internal nint Device { get; set; }

    /// <summary>Gets or sets the aspect, <c>DVASPECT_CONTENT</c> for data.</summary>
    internal uint Aspect { get; set; }

    /// <summary>Gets or sets the part of the aspect, minus one for all of it.</summary>
    internal int Index { get; set; }

    /// <summary>Gets or sets the storage kinds, a combination of the <c>TYMED_</c> values.</summary>
    internal uint Medium { get; set; }

    /// <summary>Creates a request for the content of a format.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <param name="medium">The storage kinds accepted.</param>
    /// <returns>The structure.</returns>
    internal static FormatEtc ForContent(ushort format, uint medium) => new()
    {
        Format = format,
        Aspect = OleConstants.AspectContent,
        Index = -1,
        Medium = medium,
    };
}
