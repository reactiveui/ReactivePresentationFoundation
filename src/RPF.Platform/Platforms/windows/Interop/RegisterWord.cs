// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>REGISTERWORDW</c>: the reading and the word that the word registration dialog of an input method shows.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct RegisterWord
{
    /// <summary>Gets or sets the address of the reading, a null terminated UTF-16 string, or zero.</summary>
    internal nint Reading { get; set; }

    /// <summary>Gets or sets the address of the word, a null terminated UTF-16 string, or zero.</summary>
    internal nint Word { get; set; }
}
