// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/InputMethod.cs.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Shows the configuration and word registration dialogs of the IMM32 input method that is in use.</summary>
internal sealed unsafe partial class WindowsNativeWindowBackend : INativeInputMethodUiBackend
{
    /// <inheritdoc />
    public bool CanShowConfigurationUI => UnsafeNativeMethods.ImmIsIme(UnsafeNativeMethods.GetKeyboardLayout(0)) != 0;

    /// <inheritdoc />
    public bool CanShowRegisterWordUI => UnsafeNativeMethods.ImmIsIme(UnsafeNativeMethods.GetKeyboardLayout(0)) != 0;

    /// <inheritdoc />
    public int ShowConfigureUI(ulong handle)
    {
        var layout = UnsafeNativeMethods.GetKeyboardLayout(0);
        if (UnsafeNativeMethods.ImmIsIme(layout) == 0)
        {
            return Unsupported;
        }

        // There is no API to ask an IMM32 input method whether it has the dialog; WPF assumes it has.
        return UnsafeNativeMethods.ImmConfigureIme(layout, OwnerWindow(handle), Imm32.ImeConfigGeneral, null) != 0 ? 0 : Unsupported;
    }

    /// <inheritdoc />
    public int ShowRegisterWordUI(ulong handle, string registeredText)
    {
        ArgumentNullException.ThrowIfNull(registeredText);
        var layout = UnsafeNativeMethods.GetKeyboardLayout(0);
        if (UnsafeNativeMethods.ImmIsIme(layout) == 0)
        {
            return Unsupported;
        }

        fixed (char* word = registeredText)
        {
            var registration = new RegisterWord { Reading = 0, Word = (nint)word };
            return UnsafeNativeMethods.ImmConfigureIme(layout, OwnerWindow(handle), Imm32.ImeConfigRegisterWord, &registration) != 0 ? 0 : Unsupported;
        }
    }

    /// <summary>Gets the native window that owns a dialog.</summary>
    /// <param name="handle">The window identity, or zero.</param>
    /// <returns>The window handle, or zero when the window is unknown.</returns>
    private nint OwnerWindow(ulong handle) => _windows.TryGetValue(handle, out var window) && window.IsOpen ? window.Handle : 0;
}
