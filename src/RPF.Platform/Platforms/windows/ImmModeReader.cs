// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Reads the open status and the conversion mode from the IMM32 input context of a window.</summary>
/// <param name="window">The window whose input context is read.</param>
internal sealed unsafe class ImmModeReader(nint window) : IImeModeReader
{
    /// <inheritdoc />
    public bool TryRead(out int open, out int conversion, out int sentence)
    {
        open = 0;
        conversion = 0;
        sentence = 0;
        var context = UnsafeNativeMethods.ImmGetContext(window);
        if (context == 0)
        {
            return false;
        }

        try
        {
            uint conversionBits = 0;
            uint sentenceBits = 0;
            open = UnsafeNativeMethods.ImmGetOpenStatus(context) != 0 ? 1 : 0;
            if (UnsafeNativeMethods.ImmGetConversionStatus(context, &conversionBits, &sentenceBits) == 0)
            {
                return false;
            }

            conversion = (int)conversionBits;
            sentence = (int)sentenceBits;
            return true;
        }
        finally
        {
            _ = UnsafeNativeMethods.ImmReleaseContext(window, context);
        }
    }
}
