// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Supplies desktop colors to RPF. The host captures this source on the thread installing or refreshing it.</summary>
public interface ISystemColorSource
{
    /// <summary>Gets whether the desktop asks applications for light colors, or null when it tells no preference.</summary>
    /// <remarks><see cref="ThemeMode.System"/> follows this value. Without it, RPF judges the brightness of the window color.</remarks>
    bool? PrefersLightColors => null;

    /// <summary>Tries to read a color identified by its <see cref="SystemColors"/> property name.</summary>
    /// <param name="name">The color property name, or InactiveSelectionHighlight or InactiveSelectionHighlightText for the inactive selection brushes.</param>
    /// <param name="color">The desktop color.</param>
    /// <returns>True when the desktop supplies the requested color; otherwise RPF uses its fallback.</returns>
    bool TryGetColor(string name, out Color color);
}
