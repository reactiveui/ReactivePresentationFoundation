// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Supplies registered font measurement for portable text layout.</summary>
public static class TextServices
{
    /// <summary>Gets or sets the measurer.</summary>
    public static ITextMeasurer? Measurer { get; set; }

    /// <summary>Performs the measure operation.</summary>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <returns>The operation result.</returns>
    public static Size Measure(string text, double fontSize) => (Measurer ?? throw new InvalidOperationException("Register a text measurer before measuring text.")).Measure(text, fontSize);
}
