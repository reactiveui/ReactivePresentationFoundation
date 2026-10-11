// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>COMPOSITIONFORM</c>: where the input method draws its composition window.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct CompositionForm
{
    /// <summary>Gets or sets the CFS_ style flags.</summary>
    internal uint Style { get; set; }

    /// <summary>Gets or sets the position of the composition window in client pixels.</summary>
    internal NativePoint Position { get; set; }

    /// <summary>Gets or sets the clipping rectangle of the composition window.</summary>
    internal NativeRect Area { get; set; }
}
