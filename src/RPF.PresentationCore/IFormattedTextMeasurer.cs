// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Measures a particular font face.</summary>
public interface IFormattedTextMeasurer : ITextMeasurer
{
    /// <summary>Measures formatted text.</summary>
    /// <param name = "text">The text.</param>
    /// <param name = "fontSize">The font size.</param>
    /// <param name = "typeface">The font face.</param>
    /// <returns>The text size.</returns>
    Size Measure(string text, double fontSize, Typeface typeface);
}
