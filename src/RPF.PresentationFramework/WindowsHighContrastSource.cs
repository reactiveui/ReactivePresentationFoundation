// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Reads the high contrast setting of Windows, the one WPF reads.</summary>
internal sealed class WindowsHighContrastSource : IHighContrastSource
{
    /// <summary>The system parameter that holds the high contrast information.</summary>
    private const uint GetHighContrast = 0x0042;

    /// <summary>The flag that is set while high contrast is on.</summary>
    private const uint HighContrastOn = 0x0001;

    /// <summary>The size of the two integers the HIGHCONTRASTW structure starts with: its own size and its flags.</summary>
    private const int HeaderSize = 2 * sizeof(uint);

    /// <summary>The size of the HIGHCONTRASTW structure where pointers are widest.</summary>
    private const int LargestSize = HeaderSize + sizeof(ulong);

    /// <inheritdoc/>
    public bool IsHighContrast
    {
        get
        {
            // The structure is its size, its flags and a pointer to the name of a color scheme, which is not read here.
            Span<byte> buffer = stackalloc byte[LargestSize];
            buffer.Clear();
            var info = buffer[..(HeaderSize + nint.Size)];
            MemoryMarshal.Write(info, (uint)info.Length);
            return NativeMethods.GetHighContrastInfo(GetHighContrast, (uint)info.Length, ref MemoryMarshal.GetReference(info), 0)
                && (MemoryMarshal.Read<uint>(info[sizeof(uint)..]) & HighContrastOn) != 0;
        }
    }
}
