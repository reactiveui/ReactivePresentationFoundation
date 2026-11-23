// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Reports the keyboard layouts of Windows and the one in use to the input language manager.</summary>
internal sealed partial class WindowsNativeWindowBackend
{
    /// <summary>The most keyboard layouts that are listed.</summary>
    private const int MaximumLayouts = 64;

    /// <summary>The handlers of the change of the keyboard layout; the message arrives at the window, not at the backend.</summary>
    private static EventHandler? _inputLanguageChanged;

    /// <inheritdoc />
    public event EventHandler? InputLanguageChanged
    {
        add => _inputLanguageChanged += value;
        remove => _inputLanguageChanged -= value;
    }

    /// <inheritdoc />
    public IReadOnlyList<CultureInfo> GetInputLanguages()
    {
        Span<nint> layouts = stackalloc nint[MaximumLayouts];
        var count = Math.Min(UnsafeNativeMethods.GetKeyboardLayoutList(MaximumLayouts, ref MemoryMarshal.GetReference(layouts)), MaximumLayouts);
        if (count <= 0)
        {
            return [CultureInfo.CurrentCulture];
        }

        var languages = new CultureInfo[count];
        for (var index = 0; index < count; index++)
        {
            languages[index] = WindowsInputLanguages.FromLayout(layouts[index]);
        }

        return languages;
    }

    /// <inheritdoc />
    public CultureInfo GetCurrentInputLanguage() => WindowsInputLanguages.FromLayout(UnsafeNativeMethods.GetKeyboardLayout(0));

    /// <inheritdoc />
    public bool TrySetInputLanguage(CultureInfo language)
    {
        Span<nint> layouts = stackalloc nint[MaximumLayouts];
        var count = Math.Min(UnsafeNativeMethods.GetKeyboardLayoutList(MaximumLayouts, ref MemoryMarshal.GetReference(layouts)), MaximumLayouts);
        for (var index = 0; index < count; index++)
        {
            if (WindowsInputLanguages.FromLayout(layouts[index]).Equals(language))
            {
                return UnsafeNativeMethods.ActivateKeyboardLayout(layouts[index], 0) != 0;
            }
        }

        return false;
    }

    /// <summary>Tells the input language managers that the keyboard layout changed, which WM_INPUTLANGCHANGE reports to the window in focus.</summary>
    internal static void RaiseInputLanguageChanged() => _inputLanguageChanged?.Invoke(null, EventArgs.Empty);
}
