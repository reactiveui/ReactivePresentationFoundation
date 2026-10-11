// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextLexicalService.cs.

using System.Globalization;

namespace System.Windows.Media.TextFormatting;

/// <summary>The abstraction of lexical analysis services such as hyphenation (internal in WPF).</summary>
internal abstract class TextLexicalService
{
    /// <summary>Gets whether the service handles a culture.</summary>
    /// <param name="culture">The culture.</param>
    /// <returns>True when text of the culture can be analyzed.</returns>
    internal abstract bool IsCultureSupported(CultureInfo culture);

    /// <summary>Analyzes a word and returns where it may be broken.</summary>
    /// <param name="characterSource">The characters of the word.</param>
    /// <param name="length">The number of characters to analyze.</param>
    /// <param name="textCulture">The culture of the text.</param>
    /// <returns>The breaks, or null when the text has none.</returns>
    internal abstract TextLexicalBreaks? AnalyzeText(char[] characterSource, int length, CultureInfo textCulture);

    /// <summary>Analyzes a word when the service handles the culture of the text.</summary>
    /// <param name="word">The characters of the word.</param>
    /// <param name="textCulture">The culture of the text.</param>
    /// <returns>The breaks, or null when the culture is not handled or the word has none.</returns>
    internal TextLexicalBreaks? TryAnalyze(char[] word, CultureInfo textCulture) =>
        IsCultureSupported(textCulture) ? AnalyzeText(word, word.Length, textCulture) : null;
}
