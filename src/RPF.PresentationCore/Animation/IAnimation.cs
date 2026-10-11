// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

#nullable disable annotations

/// <summary>Defines an animation that computes a current property value.</summary>
public interface IAnimation
{
    /// <summary>Computes the animated value using the suggested origin and destination.</summary>
    /// <param name="defaultOriginValue">The suggested origin value.</param>
    /// <param name="defaultDestinationValue">The suggested destination value.</param>
    /// <param name="animationClock">The clock providing the animation timing.</param>
    /// <returns>The current animated value.</returns>
    object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock);
}
