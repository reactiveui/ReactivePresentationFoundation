// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides data for a calendar display mode change.</summary>
public class CalendarModeChangedEventArgs : RoutedEventArgs
{
    /// <summary>Stores the previous display mode.</summary>
    private readonly CalendarMode _oldMode;

    /// <summary>Stores the current display mode.</summary>
    private readonly CalendarMode _newMode;

    /// <summary>Initializes a new instance of the <see cref="CalendarModeChangedEventArgs"/> class.</summary>
    /// <param name="oldMode">The previous display mode.</param>
    /// <param name="newMode">The current display mode.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit storage preserves canonical getter metadata.")]
    public CalendarModeChangedEventArgs(CalendarMode oldMode, CalendarMode newMode)
    {
        _oldMode = oldMode;
        _newMode = newMode;
    }

    /// <summary>Gets the current display mode.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit storage preserves canonical getter metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit storage preserves canonical getter metadata.")]
    public CalendarMode NewMode { get => _newMode; }

    /// <summary>Gets the previous display mode.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit storage preserves canonical getter metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit storage preserves canonical getter metadata.")]
    public CalendarMode OldMode { get => _oldMode; }
}
