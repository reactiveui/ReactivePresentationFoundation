// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Supplies desktop colors to RPF. The host captures this source on the thread installing or refreshing it.</summary>
public interface ISystemColorSource
{
    /// <summary>Tries to read a color identified by its <see cref="System.Windows.SystemColors"/> property name.</summary>
    /// <param name="name">The color property name, or InactiveSelectionHighlight or InactiveSelectionHighlightText for the inactive selection brushes.</param>
    /// <param name="color">The desktop color.</param>
    /// <returns>True when the desktop supplies the requested color; otherwise RPF uses its fallback.</returns>
    bool TryGetColor(string name, out Color color);
}
