// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Retains a group composition opacity and its optional clock.</summary>
/// <param name="Opacity">The base opacity.</param>
/// <param name="OpacityClock">The optional live clock.</param>
public sealed record OpacityDrawCommand(double Opacity, AnimationClock? OpacityClock = null) : DrawCommand
{
    /// <summary>Samples the retained opacity without altering its base value.</summary>
    /// <returns>The current unbounded opacity value.</returns>
    public double GetOpacity() => OpacityClock is null ? Opacity : (double)OpacityClock.GetCurrentValue(Opacity, Opacity);
}
