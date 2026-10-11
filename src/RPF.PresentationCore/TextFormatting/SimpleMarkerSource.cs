// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.13 TextMarkerSource.cs under the .NET Foundation MIT license.
namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Supplies the retained characters and formatting of a generated marker.</summary>
internal sealed class SimpleMarkerSource : TextSource
{
    /// <summary>Stores the generated marker buffer.</summary>
    private readonly char[] _characters;

    /// <summary>Stores retained index formatting or a snapshot of symbol formatting.</summary>
    private readonly TextRunProperties _properties;

    /// <summary>Initializes a new instance of the <see cref="SimpleMarkerSource"/> class.</summary>
    /// <param name="paragraph">The paragraph supplying default formatting.</param>
    /// <param name="style">The already validated nonempty marker style.</param>
    /// <param name="index">The positive numbered index, ignored for symbols.</param>
    internal SimpleMarkerSource(TextParagraphProperties paragraph, TextMarkerStyle style, int index)
    {
        var defaults = paragraph.DefaultTextRunProperties;
        PixelsPerDip = defaults.PixelsPerDip;
        if (IsSymbolStyle(style))
        {
            _characters = [SymbolCharacter(style)];
            _properties = new MarkerRunProperties(defaults, PixelsPerDip);
        }
        else
        {
            _properties = defaults;
            _characters = SimpleMarkerNumbers.Create(style, index);
        }
    }

    /// <inheritdoc/>
    public override TextRun GetTextRun(int textSourceCharacterIndex)
    {
        if (textSourceCharacterIndex >= _characters.Length)
        {
            return new TextEndOfParagraph(1);
        }

        _properties.PixelsPerDip = PixelsPerDip;
        return new TextCharacters(_characters, textSourceCharacterIndex, _characters.Length - textSourceCharacterIndex, _properties);
    }

    /// <inheritdoc/>
    public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit)
    {
        var range = textSourceCharacterIndexLimit > 0
            ? new CharacterBufferRange(_characters, 0, Math.Min(_characters.Length, textSourceCharacterIndexLimit))
            : CharacterBufferRange.Empty;
        return new(textSourceCharacterIndexLimit, new(TextCultureMapper.GetSpecificCulture(_properties.CultureInfo), range));
    }

    /// <inheritdoc/>
    public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => throw new NotSupportedException();

    /// <summary>Determines whether a style produces a symbol-font bullet.</summary>
    /// <param name="style">The supplied marker style.</param>
    /// <returns>Whether the style is a known symbol style.</returns>
    internal static bool IsSymbolStyle(TextMarkerStyle style) => style is TextMarkerStyle.Disc or TextMarkerStyle.Circle or TextMarkerStyle.Square or TextMarkerStyle.Box;

    /// <summary>Determines whether a style produces a positive numbered marker.</summary>
    /// <param name="style">The supplied marker style.</param>
    /// <returns>Whether the style is a known indexed style.</returns>
    internal static bool IsIndexStyle(TextMarkerStyle style) => style is TextMarkerStyle.Decimal or TextMarkerStyle.LowerLatin or TextMarkerStyle.UpperLatin
        or TextMarkerStyle.LowerRoman or TextMarkerStyle.UpperRoman;

    /// <summary>Maps standard symbols to WPF's Wingdings character codes.</summary>
    /// <param name="style">The symbol marker style.</param>
    /// <returns>The retained symbol character.</returns>
    private static char SymbolCharacter(TextMarkerStyle style) => style switch
    {
        TextMarkerStyle.Disc => '\x9f',
        TextMarkerStyle.Circle => '\xa1',
        TextMarkerStyle.Square => '\x71',
        TextMarkerStyle.Box => '\xa7',
        _ => throw new ArgumentOutOfRangeException(nameof(style)),
    };
}
