// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows;

/// <summary>
/// Holds the high contrast setting of the desktop. WPF reads it from Windows once and again when Windows reports that a setting changed;
/// here the value is read from the source of the running desktop and is at most a second old.
/// </summary>
internal static class SystemHighContrast
{
    /// <summary>The age in milliseconds after which the setting is read again.</summary>
    private const long MaximumAge = 1000;

    /// <summary>Guards the state.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The source a host or a test supplied; null to read the desktop.</summary>
    private static IHighContrastSource? _source;

    /// <summary>The source of the running desktop, once it was needed.</summary>
    private static IHighContrastSource? _desktop;

    /// <summary>The setting as it was last read.</summary>
    private static bool _value;

    /// <summary>The setting last compared by a notification refresh; reading Current does not acknowledge a change.</summary>
    private static bool _notifiedValue;

    /// <summary>The time the setting was last read; null before the first read and after the source changed.</summary>
    private static long? _readAt;

    /// <summary>Gets or sets the source that replaces the one of the running desktop.</summary>
    internal static IHighContrastSource? Source
    {
        get
        {
            lock (Gate)
            {
                return _source;
            }
        }

        set
        {
            lock (Gate)
            {
                _source = value;
            }
        }
    }

    /// <summary>Gets a value indicating whether high contrast is on.</summary>
    internal static bool Current
    {
        get
        {
            lock (Gate)
            {
                if (_readAt is { } readAt && Environment.TickCount64 - readAt < MaximumAge)
                {
                    return _value;
                }
            }

            _ = Read(acknowledgeChange: false);
            lock (Gate)
            {
                return _value;
            }
        }
    }

    /// <summary>Reads the setting now.</summary>
    /// <returns>True when the setting differs from the last notification refresh.</returns>
    internal static bool Refresh() => Read(acknowledgeChange: true);

    /// <summary>Reads the setting, optionally acknowledging it before listeners are called.</summary>
    /// <param name="acknowledgeChange">Whether this read belongs to a notification refresh.</param>
    /// <returns>Whether a notification refresh observed a changed setting.</returns>
    private static bool Read(bool acknowledgeChange)
    {
        IHighContrastSource source;
        lock (Gate)
        {
            source = _source ?? (_desktop ??= CreateDesktopSource());
        }

        var value = source.IsHighContrast;
        lock (Gate)
        {
            var changed = acknowledgeChange && _readAt is not null && value != _notifiedValue;
            if (acknowledgeChange || _readAt is null)
            {
                _notifiedValue = value;
            }

            _value = value;
            _readAt = Environment.TickCount64;
            return changed;
        }
    }

    /// <summary>Creates the source of the running desktop.</summary>
    /// <returns>The source.</returns>
    private static IHighContrastSource CreateDesktopSource()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsHighContrastSource();
        }

        return OperatingSystem.IsMacOS() ? new MacHighContrastSource() : new GnomeHighContrastSource();
    }
}
