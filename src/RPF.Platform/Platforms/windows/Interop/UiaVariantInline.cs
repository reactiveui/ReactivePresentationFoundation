// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>The first 16 bytes of a <c>VARIANT</c>, which is all that 32-bit Windows pushes on the stack when a <c>VARIANT</c> is passed by value.</summary>
/// <remarks>On x64 and ARM64 a <c>VARIANT</c> is 24 bytes and is passed by reference to a copy, so those platforms use <see cref="UiaVariant"/> behind a pointer.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal record struct UiaVariantInline
{
    /// <summary>Gets or sets the type, a <c>VT_</c> value.</summary>
    internal ushort Type { get; set; }

    /// <summary>Gets or sets the first reserved word.</summary>
    internal ushort Reserved1 { get; set; }

    /// <summary>Gets or sets the second and third reserved words.</summary>
    internal uint Reserved2 { get; set; }

    /// <summary>Gets or sets the union: the number, the string or the interface pointer.</summary>
    internal long Value { get; set; }

    /// <summary>Cuts a variant down to the 16 bytes that 32-bit Windows passes by value.</summary>
    /// <param name="variant">The variant.</param>
    /// <returns>The inline variant.</returns>
    internal static UiaVariantInline Narrow(UiaVariant variant) =>
        new() { Type = variant.Type, Reserved1 = variant.Reserved1, Reserved2 = variant.Reserved2, Value = variant.Value };

    /// <summary>Widens the inline variant to a full variant.</summary>
    /// <returns>The variant; the part that 32-bit Windows does not pass is zero.</returns>
    internal readonly UiaVariant Widen() => new() { Type = Type, Reserved1 = Reserved1, Reserved2 = Reserved2, Value = Value };
}
