// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Media;

/// <summary>Measures and shapes a run of text with an explicit direction and OpenType features.</summary>
public interface ITextRunShaper
{
    /// <summary>Measures a run.</summary>
    /// <param name="text">The text of the run.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="options">The direction and features.</param>
    /// <returns>The advance width and line height.</returns>
    Size Measure(string text, double fontSize, Typeface typeface, TextShapingOptions options);

    /// <summary>Shapes a run into positioned clusters.</summary>
    /// <param name="text">The text of the run.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="options">The direction and features.</param>
    /// <returns>The clusters in logical order with their visual positions.</returns>
    IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface, TextShapingOptions options);
}
