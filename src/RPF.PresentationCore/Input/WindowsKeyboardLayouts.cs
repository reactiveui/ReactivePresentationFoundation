// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using RPF.Presentation.Native.Gdi;

namespace System.Windows.Input;

/// <summary>Reads the keyboard layouts of Windows for an input language manager that has no registered source.</summary>
[SupportedOSPlatform("windows")]
internal static class WindowsKeyboardLayouts
{
    /// <summary>The mask of the language identifier in the low word of a keyboard layout handle.</summary>
    private const ulong LanguageMask = 0xFFFF;

    /// <summary>The most layouts that are read.</summary>
    private const int MaximumLayouts = 256;

    /// <summary>Gets the language of the layout of the calling thread.</summary>
    /// <returns>The culture of the layout.</returns>
    internal static CultureInfo Current() => FromLayout(UnsafeNativeMethods.GetKeyboardLayout(0));

    /// <summary>Gets the languages of the layouts that are installed for the user.</summary>
    /// <returns>The cultures, in the order of the layouts.</returns>
    internal static CultureInfo[] Available()
    {
        Span<nint> layouts = stackalloc nint[MaximumLayouts];
        var count = Math.Min(UnsafeNativeMethods.GetKeyboardLayoutList(MaximumLayouts, ref MemoryMarshal.GetReference(layouts)), MaximumLayouts);
        var result = new CultureInfo[Math.Max(count, 0)];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = FromLayout(layouts[i]);
        }

        return result;
    }

    /// <summary>Gets the language a keyboard layout types.</summary>
    /// <param name="layout">The handle of the layout.</param>
    /// <returns>The culture of the language identifier; the current culture when the system does not know it.</returns>
    private static CultureInfo FromLayout(nint layout)
    {
        try
        {
            return CultureInfo.GetCultureInfo((int)((ulong)layout & LanguageMask));
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.CurrentCulture;
        }
    }
}
