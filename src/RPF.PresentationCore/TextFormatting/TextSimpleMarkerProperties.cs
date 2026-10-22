// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.13 under the .NET Foundation MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Supplies generated text for a standard bullet or numbered paragraph marker.</summary>
public class TextSimpleMarkerProperties : TextMarkerProperties
{
    /// <summary>Stores the caller's marker offset.</summary>
    private readonly double _offset;

    /// <summary>Stores the generated source, or null for a marker with no text.</summary>
    private readonly TextSource _textSource;

    /// <summary>Initializes a new instance of the <see cref="TextSimpleMarkerProperties"/> class.</summary>
    /// <param name="style">The marker style.</param>
    /// <param name="offset">The distance from line start to the marker end.</param>
    /// <param name="autoNumberingIndex">The positive index used by numbered styles.</param>
    /// <param name="textParagraphProperties">The paragraph supplying default marker formatting.</param>
    public TextSimpleMarkerProperties(TextMarkerStyle style, double offset, int autoNumberingIndex, TextParagraphProperties textParagraphProperties)
    {
        ArgumentNullException.ThrowIfNull(textParagraphProperties);
        _offset = offset;
        if (style == TextMarkerStyle.None)
        {
            return;
        }

        if (!SimpleMarkerSource.IsSymbolStyle(style) && !SimpleMarkerSource.IsIndexStyle(style))
        {
            throw new ArgumentException($"'{typeof(TextMarkerStyle)}' enumeration value is not valid.", nameof(style));
        }

        if (SimpleMarkerSource.IsIndexStyle(style))
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(autoNumberingIndex);
        }

        _textSource = new SimpleMarkerSource(textParagraphProperties, style, autoNumberingIndex);
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves WPF's explicit accessor metadata without a compiler-generated getter.")]
    public sealed override double Offset => _offset;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves WPF's explicit accessor metadata without a compiler-generated getter.")]
    public sealed override TextSource TextSource => _textSource;
}
