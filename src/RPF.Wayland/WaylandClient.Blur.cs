// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Binds the blur manager of KDE Plasma.</summary>
internal sealed partial class WaylandClient
{
    /// <summary>The manager that creates the blur objects of surfaces.</summary>
    private KwinBlurManager? _blurManager;

    /// <summary>Gets a value indicating whether the compositor can blur what is behind a surface.</summary>
    internal bool SupportsBlur => _globals.ContainsKey(KwinBlurManager.InterfaceName);

    /// <summary>Gets the blur manager.</summary>
    /// <returns>The manager, or null when the compositor does not offer the KDE blur protocol.</returns>
    internal KwinBlurManager? GetBlurManager()
    {
        if (_blurManager is null && TryBindGlobal("org_kde_kwin_blur_manager"u8, KwinBlurManager.InterfaceName, 1, static c => new KwinBlurManager(c), out var manager))
        {
            _blurManager = manager;
        }

        return _blurManager;
    }
}
