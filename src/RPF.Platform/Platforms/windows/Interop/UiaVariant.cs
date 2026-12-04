// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the OLE <c>VARIANT</c> on 64-bit Windows: a type, three reserved words and a union of eight bytes, followed by the second half of the record member.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct UiaVariant
{
    /// <summary>Gets or sets the type, a <c>VT_</c> value.</summary>
    internal ushort Type { get; set; }

    /// <summary>Gets or sets the first reserved word.</summary>
    internal ushort Reserved1 { get; set; }

    /// <summary>Gets or sets the second and third reserved words.</summary>
    internal uint Reserved2 { get; set; }

    /// <summary>Gets or sets the union: the number, the string or the interface pointer.</summary>
    internal long Value { get; set; }

    /// <summary>Gets or sets the second pointer of a record, which is unused here.</summary>
    internal long Extra { get; set; }
}
