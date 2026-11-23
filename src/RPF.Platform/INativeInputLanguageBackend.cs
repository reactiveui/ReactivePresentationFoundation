// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Platform;

/// <summary>Reports the keyboard layouts of the platform and the one in use, for the input language manager.</summary>
internal interface INativeInputLanguageBackend
{
    /// <summary>Occurs when the layout in use or the set of layouts changed; the event may come from any thread.</summary>
    event EventHandler? InputLanguageChanged;

    /// <summary>Gets the keyboard layouts the user can switch between, as the language of each.</summary>
    /// <returns>The languages; the current culture when the platform lists none.</returns>
    IReadOnlyList<CultureInfo> GetInputLanguages();

    /// <summary>Gets the language of the layout in use.</summary>
    /// <returns>The language; the current culture when the platform does not tell.</returns>
    CultureInfo GetCurrentInputLanguage();

    /// <summary>Asks the platform to switch to the layout of a language.</summary>
    /// <param name="language">The language.</param>
    /// <returns>True when the platform switched; false when it has no such layout or does not let an application switch the layout.</returns>
    bool TrySetInputLanguage(CultureInfo language);
}
