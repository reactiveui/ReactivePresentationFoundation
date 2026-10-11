// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Media;

/// <summary>Supplies font baselines for a portable text measurement backend.</summary>
public interface ITextBaselineProvider
{
    /// <summary>Measures the distance from the formatted line's top to its baseline.</summary>
    /// <param name="text">The formatted text.</param>
    /// <param name="fontSize">The font size in device-independent units.</param>
    /// <param name="typeface">The requested font face.</param>
    /// <returns>A finite, nonnegative baseline distance.</returns>
    double MeasureBaseline(string text, double fontSize, Typeface typeface);
}
