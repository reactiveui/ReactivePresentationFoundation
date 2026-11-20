// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Decodes the mouse button messages of Windows into the host button identities.</summary>
internal static class WindowsMouseButtons
{
    /// <summary>The host identity of the first extra button.</summary>
    internal const uint ExtraOne = 4;

    /// <summary>The host identity of the second extra button.</summary>
    internal const uint ExtraTwo = 5;

    /// <summary>The bit position of the high word of a message parameter.</summary>
    private const int HighWordShift = 16;

    /// <summary>The mask of one word.</summary>
    private const uint WordMask = 0xFFFF;

    /// <summary>The XBUTTON1 value of the high word of the word parameter.</summary>
    private const uint ExtraOneWord = 1;

    /// <summary>The XBUTTON2 value of the high word of the word parameter.</summary>
    private const uint ExtraTwoWord = 2;

    /// <summary>Decodes the extra button of a WM_XBUTTONDOWN or WM_XBUTTONUP message.</summary>
    /// <param name="wordParameter">The word parameter of the message.</param>
    /// <returns>The host identity of the button, or zero when the message names no known extra button.</returns>
    internal static uint ExtraButton(nuint wordParameter) => ((uint)(wordParameter >> HighWordShift) & WordMask) switch
    {
        ExtraOneWord => ExtraOne,
        ExtraTwoWord => ExtraTwo,
        _ => 0,
    };
}
