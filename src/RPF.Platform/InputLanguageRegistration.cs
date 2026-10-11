// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Registers the keyboard layouts of the platform with the input language manager of each thread that shows a window.</summary>
internal static class InputLanguageRegistration
{
    /// <summary>Whether the source of the platform was registered on the calling thread.</summary>
    [ThreadStatic]
    private static bool _registered;

    /// <summary>Registers the source on the calling thread once, when the backend knows the keyboard layouts.</summary>
    /// <param name="backend">The native window services.</param>
    internal static void EnsureRegistered(INativeWindowBackend backend)
    {
        if (_registered)
        {
            return;
        }

        _registered = true;
        if (backend is INativeInputLanguageBackend languages)
        {
            InputLanguageManager.Current.RegisterInputLanguageSource(new PlatformInputLanguageSource(languages));
        }

        if (backend is INativeInputMethodUiBackend dialogs)
        {
            InputMethodServices.Register(new PlatformInputMethodService(dialogs));
        }
    }
}
