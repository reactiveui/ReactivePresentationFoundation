// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>CANDIDATEFORM</c>: where the input method draws its candidate window.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct CandidateForm
{
    /// <summary>Gets or sets the index of the candidate window.</summary>
    internal uint Index { get; set; }

    /// <summary>Gets or sets the CFS_ style flags.</summary>
    internal uint Style { get; set; }

    /// <summary>Gets or sets the position of the candidate window in client pixels.</summary>
    internal NativePoint Position { get; set; }

    /// <summary>Gets or sets the rectangle that the candidate window stays outside of.</summary>
    internal NativeRect Area { get; set; }
}
