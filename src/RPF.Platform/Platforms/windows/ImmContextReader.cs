// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Reads composition strings from the IMM32 input context of a window.</summary>
/// <param name="window">The window whose input context is read.</param>
internal sealed unsafe class ImmContextReader(nint window) : IImeContextReader
{
    /// <inheritdoc />
    public string ReadString(uint index)
    {
        var bytes = ReadBytes(index);
        return bytes.Length == 0 ? string.Empty : Encoding.Unicode.GetString(bytes);
    }

    /// <inheritdoc />
    public byte[] ReadAttributes() => ReadBytes(Imm32.GcsCompAttr);

    /// <inheritdoc />
    public int ReadCursor()
    {
        var context = UnsafeNativeMethods.ImmGetContext(window);
        if (context == 0)
        {
            return 0;
        }

        try
        {
            return UnsafeNativeMethods.ImmGetCompositionString(context, Imm32.GcsCursorPos, null, 0);
        }
        finally
        {
            _ = UnsafeNativeMethods.ImmReleaseContext(window, context);
        }
    }

    /// <summary>Reads the bytes of one kind of composition information.</summary>
    /// <param name="index">The GCS_ index.</param>
    /// <returns>The bytes, which are empty when the input context has none.</returns>
    private byte[] ReadBytes(uint index)
    {
        var context = UnsafeNativeMethods.ImmGetContext(window);
        if (context == 0)
        {
            return [];
        }

        try
        {
            var size = UnsafeNativeMethods.ImmGetCompositionString(context, index, null, 0);
            if (size <= 0)
            {
                return [];
            }

            var buffer = new byte[size];
            fixed (byte* pointer = buffer)
            {
                var read = UnsafeNativeMethods.ImmGetCompositionString(context, index, pointer, (uint)size);
                if (read <= 0)
                {
                    return [];
                }

                return read == size ? buffer : buffer[..read];
            }
        }
        finally
        {
            _ = UnsafeNativeMethods.ImmReleaseContext(window, context);
        }
    }
}
