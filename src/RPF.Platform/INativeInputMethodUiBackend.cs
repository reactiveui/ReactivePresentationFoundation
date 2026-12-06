// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Shows the dialogs of the native input method that is in use. A backend that has none does not implement it.</summary>
internal interface INativeInputMethodUiBackend
{
    /// <summary>Gets a value indicating whether the current input method has a configuration dialog.</summary>
    bool CanShowConfigurationUI { get; }

    /// <summary>Gets a value indicating whether the current input method has a word registration dialog.</summary>
    bool CanShowRegisterWordUI { get; }

    /// <summary>Shows the configuration dialog of the current input method.</summary>
    /// <param name="handle">The window that owns the dialog, or zero for none.</param>
    /// <returns>Zero on success or a negative status.</returns>
    int ShowConfigureUI(ulong handle);

    /// <summary>Shows the word registration dialog of the current input method.</summary>
    /// <param name="handle">The window that owns the dialog, or zero for none.</param>
    /// <param name="registeredText">The word to register.</param>
    /// <returns>Zero on success or a negative status.</returns>
    int ShowRegisterWordUI(ulong handle, string registeredText);
}
