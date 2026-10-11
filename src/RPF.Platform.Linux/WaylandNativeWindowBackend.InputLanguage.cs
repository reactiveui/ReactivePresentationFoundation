// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Platform.Linux;

/// <summary>Reports the layouts of the keymap of the compositor and the layout in use to the input language manager.</summary>
internal sealed partial class WaylandNativeWindowBackend
{
    /// <inheritdoc />
    public event EventHandler? InputLanguageChanged
    {
        add => Client().KeyboardLayoutChanged += value;
        remove => Client().KeyboardLayoutChanged -= value;
    }

    /// <inheritdoc />
    public IReadOnlyList<CultureInfo> GetInputLanguages()
    {
        var layouts = Client().KeyboardLayouts;
        if (layouts.Count == 0)
        {
            return [CultureInfo.CurrentCulture];
        }

        var languages = new CultureInfo[layouts.Count];
        for (var index = 0; index < languages.Length; index++)
        {
            languages[index] = KeyboardLayoutCultures.FromLayoutName(layouts[index]);
        }

        return languages;
    }

    /// <inheritdoc />
    public CultureInfo GetCurrentInputLanguage()
    {
        var client = Client();
        var layouts = client.KeyboardLayouts;
        var group = client.KeyboardGroup;
        return (uint)group < (uint)layouts.Count ? KeyboardLayoutCultures.FromLayoutName(layouts[group]) : CultureInfo.CurrentCulture;
    }

    /// <summary>Wayland has no request with which a client switches the layout of the keyboard: the compositor owns it.</summary>
    /// <param name="language">The language.</param>
    /// <returns>Always false.</returns>
    public bool TrySetInputLanguage(CultureInfo language) => false;
}
