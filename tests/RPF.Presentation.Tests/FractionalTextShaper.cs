// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Media;

namespace RPF.Presentation.Tests;

/// <summary>A fractional measurer that also takes shaping options and records the languages it is asked for.</summary>
internal sealed class FractionalTextShaper : FractionalTextMeasurer, ITextRunShaper
{
    /// <summary>Gets the language of the last measure or shape request that carried shaping options.</summary>
    internal string? LastLanguage { get; private set; }

    /// <summary>Gets the number of requests that carried a language.</summary>
    internal int LanguageRequests { get; private set; }

    /// <inheritdoc/>
    public Size Measure(string text, double fontSize, Typeface typeface, TextShapingOptions options)
    {
        Record(options);
        return Measure(text, fontSize, typeface);
    }

    /// <inheritdoc/>
    public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface, TextShapingOptions options)
    {
        Record(options);
        var clusters = new List<TextCluster>(text.Length);
        var x = 0.0;
        for (var index = 0; index < text.Length; index++)
        {
            var width = fontSize * AdvanceRatio;
            clusters.Add(new(index, 1, x, width, false));
            x += width;
        }

        return clusters;
    }

    /// <summary>Remembers the language of a request.</summary>
    /// <param name="options">The shaping options of the request.</param>
    private void Record(in TextShapingOptions options)
    {
        LastLanguage = options.Language;
        LanguageRequests += options.Language is null ? 0 : 1;
    }
}
