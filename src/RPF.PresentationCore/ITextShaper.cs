// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Shapes text into positioned font clusters.</summary>
public interface ITextShaper : IFormattedTextMeasurer
{
    /// <summary>Shapes a text run using a font face.</summary>
    /// <param name = "text">The complete text run.</param>
    /// <param name = "fontSize">The font size.</param>
    /// <param name = "typeface">The font face.</param>
    /// <returns>The positioned UTF-16 clusters.</returns>
    IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface);
}
