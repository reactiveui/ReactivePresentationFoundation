// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Platform.MacOS;

/// <summary>Reports the keyboard input sources of macOS to the input language manager.</summary>
internal sealed partial class MacNativeWindowBackend : INativeInputLanguageBackend
{
    /// <summary>The keyboard input sources as input languages.</summary>
    private readonly MacInputLanguageSource _inputLanguages = new();

    /// <inheritdoc />
    public event EventHandler? InputLanguageChanged
    {
        add => _inputLanguages.Changed += value;
        remove => _inputLanguages.Changed -= value;
    }

    /// <inheritdoc />
    public IReadOnlyList<CultureInfo> GetInputLanguages() => MacInputLanguageSource.GetList();

    /// <inheritdoc />
    public CultureInfo GetCurrentInputLanguage() => MacInputLanguageSource.GetCurrent();

    /// <inheritdoc />
    public bool TrySetInputLanguage(CultureInfo language) => MacInputLanguageSource.TrySelect(language);
}
