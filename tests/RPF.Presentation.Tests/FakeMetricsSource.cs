// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
namespace RPF.Presentation.Tests;

/// <summary>A source of system metrics that has only the metrics and fonts a test sets.</summary>
internal sealed class FakeMetricsSource : ISystemMetricsSource
{
    /// <summary>Guards the values, which a refresh reads from another thread.</summary>
    private readonly Lock _gate = new();

    /// <summary>The metrics the source has.</summary>
    private readonly Dictionary<SystemMetric, double> _values = [];

    /// <summary>The fonts the source has.</summary>
    private readonly Dictionary<SystemFontRole, SystemFontDescription> _fonts = [];

    /// <summary>Gets or sets a metric.</summary>
    /// <param name="metric">The metric.</param>
    /// <returns>The value; zero when the source does not have it.</returns>
    public double this[SystemMetric metric]
    {
        get
        {
            lock (_gate)
            {
                return _values.GetValueOrDefault(metric);
            }
        }

        set
        {
            lock (_gate)
            {
                _values[metric] = value;
            }
        }
    }

    /// <inheritdoc/>
    public bool TryGetMetric(SystemMetric metric, out double value)
    {
        lock (_gate)
        {
            return _values.TryGetValue(metric, out value);
        }
    }

    /// <inheritdoc/>
    public bool TryGetFont(SystemFontRole role, out SystemFontDescription font)
    {
        lock (_gate)
        {
            return _fonts.TryGetValue(role, out font);
        }
    }

    /// <summary>Sets a font.</summary>
    /// <param name="role">The font.</param>
    /// <param name="font">The description.</param>
    internal void SetFont(SystemFontRole role, in SystemFontDescription font)
    {
        lock (_gate)
        {
            _fonts[role] = font;
        }
    }
}
#endif
