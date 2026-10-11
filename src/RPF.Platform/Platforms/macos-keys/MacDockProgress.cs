// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.MacOS;

/// <summary>The progress bar of the dock tile that a progress state and value ask for.</summary>
/// <param name="Visible">Whether a bar is drawn.</param>
/// <param name="Fraction">The part of the track that is filled, from 0 to 1.</param>
/// <param name="Striped">Whether the fill is a moving stripe pattern that shows no value.</param>
/// <param name="Color">The colour of the fill.</param>
/// <param name="RequestsAttention">Whether the application asks for the attention of the user with a bouncing dock icon.</param>
internal readonly record struct MacDockProgress(bool Visible, double Fraction, bool Striped, MacDockBarColor Color, bool RequestsAttention)
{
    /// <summary>Gets the state that draws no bar.</summary>
    internal static MacDockProgress Hidden { get; } = new(false, 0, false, MacDockBarColor.Normal, false);

    /// <summary>Maps a progress state of a taskbar item.</summary>
    /// <param name="state">The state.</param>
    /// <param name="value">The completed fraction; NaN counts as 0 and values outside 0 to 1 are limited.</param>
    /// <returns>The bar. Normal and paused show the value; an error shows the value in red and asks for attention; indeterminate fills the track with moving stripes.</returns>
    internal static MacDockProgress From(TaskbarItemProgressState state, double value)
    {
        var fraction = double.IsNaN(value) ? 0 : Math.Clamp(value, 0, 1);
        return state switch
        {
            TaskbarItemProgressState.Normal => new(true, fraction, false, MacDockBarColor.Normal, false),
            TaskbarItemProgressState.Paused => new(true, fraction, false, MacDockBarColor.Paused, false),
            TaskbarItemProgressState.Error => new(true, fraction, false, MacDockBarColor.Error, true),
            TaskbarItemProgressState.Indeterminate => new(true, 1, true, MacDockBarColor.Normal, false),
            _ => Hidden,
        };
    }
}
