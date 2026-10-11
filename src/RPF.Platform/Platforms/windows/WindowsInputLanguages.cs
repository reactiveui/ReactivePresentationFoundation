// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Platform.Windows;

/// <summary>Maps the keyboard layout handles of Windows to the languages they type.</summary>
internal static class WindowsInputLanguages
{
    /// <summary>The mask of the language identifier in the low word of a keyboard layout handle.</summary>
    private const ulong LanguageMask = 0xFFFF;

    /// <summary>Gets the language identifier of a keyboard layout.</summary>
    /// <param name="layout">The handle of the layout: the language identifier in its low word and the device in its high word.</param>
    /// <returns>The language identifier.</returns>
    internal static int LanguageId(nint layout) => (int)((ulong)layout & LanguageMask);

    /// <summary>Gets the language a keyboard layout types.</summary>
    /// <param name="layout">The handle of the layout.</param>
    /// <returns>The culture of the language identifier; the current culture when the system does not know it.</returns>
    internal static CultureInfo FromLayout(nint layout)
    {
        try
        {
            return CultureInfo.GetCultureInfo(LanguageId(layout));
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.CurrentCulture;
        }
    }
}
