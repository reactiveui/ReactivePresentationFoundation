// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>
/// Supplies the metrics and fonts of the desktop to <c>SystemParameters</c> and <c>SystemFonts</c>. RPF reads Windows, GNOME, KDE, GTK and
/// macOS itself, and a platform host adds what only it knows, such as the screens of a Wayland compositor. A source that has no value for a
/// metric reports that, and the next source or the portable default applies. A source is read from any thread and must be thread safe.
/// </summary>
public interface ISystemMetricsSource
{
    /// <summary>Reads a metric.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The value, in the unit the metric names.</param>
    /// <returns>True when the source has the metric.</returns>
    bool TryGetMetric(SystemMetric metric, out double value);

    /// <summary>Reads a font.</summary>
    /// <param name="role">The font.</param>
    /// <param name="font">The font; the family may not be installed, in which case the next candidate or the portable default applies.</param>
    /// <returns>True when the source has the font.</returns>
    bool TryGetFont(SystemFontRole role, out SystemFontDescription font);
}
