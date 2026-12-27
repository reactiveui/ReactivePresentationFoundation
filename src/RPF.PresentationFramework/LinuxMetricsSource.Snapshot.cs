// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows;

/// <summary>
/// Answers from one snapshot of all settings while the places the desktop keeps them in were not written to, so that a refresh of an
/// unchanged desktop reads no setting and allocates nothing, and a changed desktop is read once, each setting once.
/// </summary>
internal sealed partial class LinuxMetricsSource
{
    /// <summary>The number of metrics.</summary>
    private const int MetricCount = (int)SystemMetric.MenuHeight + 1;

    /// <summary>The number of fonts.</summary>
    private const int FontCount = (int)SystemFontRole.Icon + 1;

    /// <summary>The snapshot that was read last.</summary>
    private Snapshot? _snapshot;

    /// <inheritdoc/>
    public bool TryGetMetric(SystemMetric metric, out double value)
    {
        if (_settings is not ILinuxChangeStamp stamped)
        {
            return ReadMetric(metric, out value);
        }

        var snapshot = Current(stamped.ChangeStamp);
        var index = (int)metric;
        value = snapshot.Values[index];
        return snapshot.Present[index];
    }

    /// <inheritdoc/>
    public bool TryGetFont(SystemFontRole role, out SystemFontDescription font)
    {
        if (_settings is not ILinuxChangeStamp stamped)
        {
            return ReadFont(role, out font);
        }

        var snapshot = Current(stamped.ChangeStamp);
        var index = (int)role;
        font = snapshot.Fonts[index];
        return snapshot.FontPresent[index];
    }

    /// <summary>Reports that a font has no setting of its own.</summary>
    /// <param name="font">The empty font.</param>
    /// <returns>False.</returns>
    private static bool NoFont(out SystemFontDescription font)
    {
        font = default;
        return false;
    }

    /// <summary>Reads a metric from the settings.</summary>
    /// <param name="metric">The metric.</param>
    /// <param name="value">The value.</param>
    /// <returns>True when a setting has the metric.</returns>
    private bool ReadMetric(SystemMetric metric, out double value)
    {
        // The animation switches are the last metrics of the enumeration.
        if (metric is >= SystemMetric.ClientAreaAnimation and <= SystemMetric.UIEffects)
        {
            return TryGetAnimationMetric(out value);
        }

        if (IsPointerMetric(metric))
        {
            return TryGetPointerMetric(metric, out value);
        }

        if (IsKeyboardMetric(metric))
        {
            return TryGetKeyboardMetric(metric, out value);
        }

        if (IsShellMetric(metric))
        {
            return TryGetShellMetric(metric, out value);
        }

        value = 0;
        return false;
    }

    /// <summary>Gets the snapshot for a change stamp, reading the settings when the stamp differs from the one of the last snapshot.</summary>
    /// <param name="stamp">The change stamp of the places the settings live in.</param>
    /// <returns>The snapshot.</returns>
    private Snapshot Current(long stamp)
    {
        var known = Volatile.Read(ref _snapshot);
        if (known is not null && known.Stamp == stamp)
        {
            return known;
        }

        var snapshot = Read(stamp);
        Volatile.Write(ref _snapshot, snapshot);
        return snapshot;
    }

    /// <summary>Reads every setting once.</summary>
    /// <param name="stamp">The change stamp the settings are read at.</param>
    /// <returns>The snapshot.</returns>
    private Snapshot Read(long stamp)
    {
        var snapshot = new Snapshot(stamp);

        // The eleven animation switches share one setting, which is read once.
        var animated = TryGetAnimationMetric(out var animation);
        for (var index = 0; index < MetricCount; index++)
        {
            var metric = (SystemMetric)index;
            if (metric is >= SystemMetric.ClientAreaAnimation and <= SystemMetric.UIEffects)
            {
                snapshot.Values[index] = animation;
                snapshot.Present[index] = animated;
                continue;
            }

            // A desktop icon is square. Resolve the active containment only once per settings change.
            if (metric == SystemMetric.IconHeight)
            {
                snapshot.Present[index] = snapshot.Present[(int)SystemMetric.IconWidth];
                snapshot.Values[index] = snapshot.Values[(int)SystemMetric.IconWidth];
                continue;
            }

            snapshot.Present[index] = ReadMetric(metric, out snapshot.Values[index]);
        }

        // Most fonts are the font of the interface, which is read once.
        var hasInterface = TryGetInterfaceFont(out var interfaceFont);
        for (var index = 0; index < FontCount; index++)
        {
            var present = TryReadSpecificFont((SystemFontRole)index, out snapshot.Fonts[index]);
            if (!present)
            {
                snapshot.Fonts[index] = interfaceFont;
                present = hasInterface;
            }

            snapshot.FontPresent[index] = present;
        }

        return snapshot;
    }

    /// <summary>Reads a font that has a setting of its own: the caption fonts and the menu font.</summary>
    /// <param name="role">The role the font has.</param>
    /// <param name="font">The font.</param>
    /// <returns>True when a setting has the font apart from the font of the interface.</returns>
    private bool TryReadSpecificFont(SystemFontRole role, out SystemFontDescription font) => role switch
    {
        SystemFontRole.Caption or SystemFontRole.SmallCaption => TryGetCaptionFont(out font),
        SystemFontRole.Menu => TryGetMenuFont(out font),
        _ => NoFont(out font),
    };

    /// <summary>The metrics and fonts of the desktop as they were read at one change stamp.</summary>
    /// <param name="Stamp">The change stamp of the places the settings live in.</param>
    private sealed record Snapshot(long Stamp)
    {
        /// <summary>Gets the metrics.</summary>
        internal double[] Values { get; } = new double[MetricCount];

        /// <summary>Gets whether the desktop has each metric.</summary>
        internal bool[] Present { get; } = new bool[MetricCount];

        /// <summary>Gets the fonts.</summary>
        internal SystemFontDescription[] Fonts { get; } = new SystemFontDescription[FontCount];

        /// <summary>Gets whether the desktop has each font.</summary>
        internal bool[] FontPresent { get; } = new bool[FontCount];
    }
}
