// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Xml;

namespace System.Windows.Documents;

/// <summary>Reads the CSS and legacy attribute values of pasted HTML, dropping every value it does not understand.</summary>
internal static class RichHtmlStyle
{
    /// <summary>The flow value for normal font style or weight.</summary>
    private const string NormalFormatting = nameof(FontStyles.Normal);

    /// <summary>The device independent pixels per typographic point.</summary>
    private const double PixelsPerPoint = 96D / 72D;

    /// <summary>The device independent pixels per em of the default font.</summary>
    private const double PixelsPerEm = 16D;

    /// <summary>The percent that maps to the full range.</summary>
    private const double Percent = 100D;

    /// <summary>The device independent pixels per percent of the default font size.</summary>
    private const double PixelsPerPercent = PixelsPerEm / Percent;

    /// <summary>The largest accepted CSS length in device independent pixels.</summary>
    private const double MaximumLength = 10_000D;

    /// <summary>The legacy font size of level one in pixels.</summary>
    private const double LegacySize1 = 10D;

    /// <summary>The legacy font size of level two in pixels.</summary>
    private const double LegacySize2 = 13D;

    /// <summary>The legacy font size of level four in pixels.</summary>
    private const double LegacySize4 = 18D;

    /// <summary>The legacy font size of level five in pixels.</summary>
    private const double LegacySize5 = 24D;

    /// <summary>The legacy font size of level six in pixels.</summary>
    private const double LegacySize6 = 32D;

    /// <summary>The legacy font size of level seven in pixels.</summary>
    private const double LegacySize7 = 48D;

    /// <summary>The number of channels of a color function without alpha.</summary>
    private const int RgbChannelCount = 3;

    /// <summary>The number of channels of a color function with alpha.</summary>
    private const int RgbaChannelCount = 4;

    /// <summary>The largest value of a color channel.</summary>
    private const int MaximumChannel = 255;

    /// <summary>The number of hexadecimal digits of a color with three channels.</summary>
    private const int ShortRgbDigits = 3;

    /// <summary>The number of hexadecimal digits of a color with three channels and alpha.</summary>
    private const int ShortRgbaDigits = 4;

    /// <summary>The number of hexadecimal digits of a color with six digits.</summary>
    private const int LongRgbDigits = 6;

    /// <summary>The number of hexadecimal digits of a color with six digits and alpha.</summary>
    private const int LongRgbaDigits = 8;

    /// <summary>The number of hexadecimal digits of a channel written with six or eight digits.</summary>
    private const int LongDigitsPerChannel = 2;

    /// <summary>The number of bits of a hexadecimal digit.</summary>
    private const int NibbleBits = 4;

    /// <summary>The mask of a hexadecimal digit.</summary>
    private const uint NibbleMask = 0xF;

    /// <summary>The number of legacy font size levels.</summary>
    private const int LegacyFontLevels = 7;

    /// <summary>The legacy font size level that means the default size.</summary>
    private const int LegacyDefaultLevel = 3;

    /// <summary>The heaviest accepted numeric font weight.</summary>
    private const int MaximumWeight = 1000;

    /// <summary>The bold font weight in the flow document attribute grammar.</summary>
    private const string BoldWeight = "Bold";

    /// <summary>The CSS keyword that switches a property off.</summary>
    private const string NoneKeyword = "none";

    /// <summary>The CSS keyword of the normal font weight and style.</summary>
    private const string NormalKeyword = "normal";

    /// <summary>The name of the style attribute.</summary>
    private const string StyleAttribute = "style";

    /// <summary>The number of UTF-16 units of a surrogate pair.</summary>
    private const int SurrogatePairWidth = 2;

    /// <summary>The comma that separates CSS list items.</summary>
    private const char Comma = ',';

    /// <summary>The CSS length units, longest suffix first, with their size in pixels.</summary>
    private static readonly (string Unit, double Scale)[] Units =
    [
        ("rem", PixelsPerEm),
        ("px", 1D),
        ("pt", PixelsPerPoint),
        ("em", PixelsPerEm),
        ("%", PixelsPerPercent),
    ];

    /// <summary>The sizes of the legacy font levels one to seven in pixels.</summary>
    private static readonly double[] LegacySizes = [LegacySize1, LegacySize2, PixelsPerEm, LegacySize4, LegacySize5, LegacySize6, LegacySize7];

    /// <summary>The declarations that set one attribute from one value.</summary>
    private static readonly Dictionary<string, (string Property, TryConvert Convert)> Declarations = new(StringComparer.Ordinal)
    {
        ["color"] = (nameof(TextElement.Foreground), TryColor),
        ["text-align"] = (nameof(TextAlignment), TryAlignment),
        ["font-family"] = (nameof(FontFamily), TryFontFamily),
        ["font-size"] = (nameof(TextElement.FontSize), TryLengthText),
        ["font-weight"] = (nameof(TextElement.FontWeight), TryWeight),
        ["font-style"] = (nameof(TextElement.FontStyle), TryFontStyle),
        ["text-decoration"] = (nameof(TextDecorations), TryDecorations),
        ["text-decoration-line"] = (nameof(TextDecorations), TryDecorations),
        ["vertical-align"] = (nameof(Inline.BaselineAlignment), TryBaseline),
    };

    /// <summary>The characters that separate the arguments of a color function.</summary>
    private static readonly char[] ColorSeparators = [Comma, ' ', '/'];

    /// <summary>Converts the value of a declaration.</summary>
    /// <param name="value">The CSS value.</param>
    /// <param name="result">The flow attribute value.</param>
    /// <returns>Whether the value was understood.</returns>
    private delegate bool TryConvert(string value, out string result);

    /// <summary>Applies passive CSS and legacy presentation attributes to a detached flow element.</summary>
    /// <param name="source">The HTML element.</param>
    /// <param name="target">The flow element.</param>
    /// <param name="block">Whether alignment is allowed.</param>
    /// <returns>Whether any declarations were applied.</returns>
    internal static bool Apply(AngleSharp.Dom.IElement source, TextElement target, bool block)
    {
        var applied = false;
        if (block && source.GetAttribute("align") is { } align && TryAlignment(align, out var alignment))
        {
            SetFormatting(target, nameof(TextAlignment), alignment);
            applied = true;
        }

        if (source.GetAttribute(StyleAttribute) is not { } style)
        {
            return applied;
        }

        foreach (var declaration in style.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (SplitDeclaration(declaration, out var name, out var value) && !value.Equals("inherit", StringComparison.OrdinalIgnoreCase))
            {
                applied |= ApplyDeclaration(name, value, target, block);
            }
        }

        return applied;
    }

    /// <summary>Assigns a normalized, whitelisted HTML formatting value.</summary>
    /// <param name="target">The detached flow element.</param>
    /// <param name="name">The formatting property.</param>
    /// <param name="value">The validated scalar value.</param>
    internal static void SetFormatting(TextElement target, string name, string value)
    {
        (DependencyProperty? Property, object? Value) formatting = name switch
        {
            nameof(FontFamily) => (TextElement.FontFamilyProperty, new FontFamily(value)),
            nameof(TextElement.FontSize) => (TextElement.FontSizeProperty, double.Parse(value, CultureInfo.InvariantCulture)),
            nameof(TextElement.FontWeight) => (TextElement.FontWeightProperty, new FontWeightConverter().ConvertFromInvariantString(value)),
            nameof(TextElement.FontStyle) => (TextElement.FontStyleProperty, ReadFontStyle(value)),
            nameof(TextElement.Foreground) => (TextElement.ForegroundProperty, new SolidColorBrush(Color.Parse(value))),
            nameof(TextElement.Background) => (TextElement.BackgroundProperty, new SolidColorBrush(Color.Parse(value))),
            nameof(TextDecorations) => (TextElement.TextDecorationsProperty, ReadDecorations(value)),
            nameof(Inline.BaselineAlignment) when target is Inline => (Inline.BaselineAlignmentProperty, Enum.Parse<BaselineAlignment>(value, true)),
            nameof(TextAlignment) when target is TableCell => (TableCell.TextAlignmentProperty, Enum.Parse<TextAlignment>(value, true)),
            nameof(TextAlignment) => (Block.TextAlignmentProperty, Enum.Parse<TextAlignment>(value, true)),
            _ => default,
        };
        if (formatting.Property is { } property)
        {
            target.SetValue(property, formatting.Value);
        }
    }

    /// <summary>Tests whether an element hides itself.</summary>
    /// <param name="source">The HTML element.</param>
    /// <returns>Whether the element is not rendered.</returns>
    internal static bool IsHidden(AngleSharp.Dom.IElement source) =>
        source.HasAttribute("hidden") || HasDeclaration(source, "display", static value => value.Equals(NoneKeyword, StringComparison.OrdinalIgnoreCase));

    /// <summary>Tests whether an element asks for preserved whitespace.</summary>
    /// <param name="source">The HTML element.</param>
    /// <returns>Whether its style keeps spaces and line breaks.</returns>
    internal static bool PreservesWhitespace(AngleSharp.Dom.IElement source) =>
        HasDeclaration(source, "white-space", static value => value.StartsWith("pre", StringComparison.OrdinalIgnoreCase));

    /// <summary>Removes characters that XML cannot carry.</summary>
    /// <param name="value">The text.</param>
    /// <returns>The text without invalid characters.</returns>
    internal static string XmlSafe(string value)
    {
        var first = 0;
        while (first < value.Length && XmlWidth(value, first) > 0)
        {
            first += XmlWidth(value, first);
        }

        if (first == value.Length)
        {
            return value;
        }

        var builder = new StringBuilder(value.Length);
        for (var index = 0; index < value.Length; index++)
        {
            var width = XmlWidth(value, index);
            if (width > 0)
            {
                _ = builder.Append(value, index, width);
                index += width - 1;
            }
        }

        return builder.ToString();
    }

    /// <summary>Reads a CSS color as an ARGB value.</summary>
    /// <param name="value">The CSS color.</param>
    /// <param name="color">The XAML color, <c>#AARRGGBB</c>.</param>
    /// <returns>Whether the color is visible and understood.</returns>
    internal static bool TryColor(string value, out string color)
    {
        color = string.Empty;
        value = value.Trim();
        if (value.Length == 0 || value.Equals("transparent", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (value[0] == '#')
        {
            return TryHexColor(value.AsSpan(1), out color);
        }

        return value.StartsWith("rgb", StringComparison.OrdinalIgnoreCase) ? TryFunctionColor(value, out color) : TryNamedColor(value, out color);
    }

    /// <summary>Reads a CSS length as device independent pixels.</summary>
    /// <param name="value">The CSS length.</param>
    /// <param name="pixels">The length in pixels.</param>
    /// <returns>Whether the value is a positive finite length.</returns>
    internal static bool TryLength(string value, out double pixels)
    {
        pixels = 0;
        value = value.Trim();
        var scale = 1D;
        foreach (var (unit, factor) in Units)
        {
            if (value.EndsWith(unit, StringComparison.OrdinalIgnoreCase))
            {
                value = value[..^unit.Length];
                scale = factor;
                break;
            }
        }

        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            return false;
        }

        pixels = parsed * scale;
        return double.IsFinite(pixels) && pixels > 0 && pixels <= MaximumLength;
    }

    /// <summary>Reads the size of a legacy <c>font</c> element.</summary>
    /// <param name="value">The <c>size</c> attribute.</param>
    /// <param name="pixels">The size in pixels.</param>
    /// <returns>Whether the attribute is a level from one to seven or a relative level.</returns>
    internal static bool TryLegacyFontSize(string value, out double pixels)
    {
        pixels = 0;
        value = value.Trim();
        if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var level))
        {
            return false;
        }

        level = Math.Clamp(value[0] is '+' or '-' ? level + LegacyDefaultLevel : level, 1, LegacyFontLevels);
        pixels = LegacySizes[level - 1];
        return true;
    }

    /// <summary>Reads a text alignment.</summary>
    /// <param name="value">The CSS or attribute value.</param>
    /// <param name="alignment">The flow alignment name.</param>
    /// <returns>Whether the value names an alignment.</returns>
    internal static bool TryAlignment(string value, out string alignment)
    {
        alignment = value.Trim().ToLowerInvariant() switch
        {
            "left" or "start" => "Left",
            "right" or "end" => "Right",
            "center" or "middle" => "Center",
            "justify" => "Justify",
            _ => string.Empty,
        };
        return alignment.Length != 0;
    }

    /// <summary>Reduces a CSS font family list to its first usable family.</summary>
    /// <param name="value">The CSS or attribute value.</param>
    /// <param name="family">The family name.</param>
    /// <returns>Whether a family remains.</returns>
    internal static bool TryFontFamily(string value, out string family)
    {
        family = string.Empty;
        foreach (var candidate in value.Split(Comma, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var name = candidate.Trim('"', '\'', ' ');
            if (name.Length == 0 || ContainsDelimiter(name))
            {
                continue;
            }

            family = name.ToLowerInvariant() switch
            {
                "serif" => "Times New Roman",
                "sans-serif" => "Arial",
                "monospace" => "Courier New",
                "cursive" or "fantasy" or "system-ui" or "inherit" or "initial" => string.Empty,
                _ => name,
            };
            if (family.Length != 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads a CSS list marker.</summary>
    /// <param name="value">The <c>list-style-type</c> value or <c>type</c> attribute.</param>
    /// <param name="marker">The marker style name.</param>
    /// <returns>Whether the value names a marker style.</returns>
    internal static bool TryMarker(string value, out string marker)
    {
        value = value.Trim();
        marker = value switch
        {
            "A" => "UpperLatin",
            "I" => "UpperRoman",
            _ => value.ToLowerInvariant() switch
            {
                "disc" => "Disc",
                "circle" => "Circle",
                "square" => "Square",
                NoneKeyword => "None",
                "decimal" or "1" => "Decimal",
                "lower-alpha" or "lower-latin" or "a" => "LowerLatin",
                "upper-alpha" or "upper-latin" => "UpperLatin",
                "lower-roman" or "i" => "LowerRoman",
                "upper-roman" => "UpperRoman",
                _ => string.Empty,
            },
        };
        return marker.Length != 0;
    }

    /// <summary>Gets the number of UTF-16 units of the valid XML character at an index.</summary>
    /// <param name="value">The text.</param>
    /// <param name="index">The index.</param>
    /// <returns>One for a valid character, two for a valid surrogate pair, zero when the character is not valid XML.</returns>
    private static int XmlWidth(string value, int index)
    {
        if (XmlConvert.IsXmlChar(value[index]))
        {
            return 1;
        }

        return index + 1 < value.Length && XmlConvert.IsXmlSurrogatePair(value[index + 1], value[index]) ? SurrogatePairWidth : 0;
    }

    /// <summary>Tests whether any declaration of an element's style attribute with a name has a value that satisfies a test.</summary>
    /// <param name="source">The HTML element.</param>
    /// <param name="property">The lower case property name.</param>
    /// <param name="test">The test of the value.</param>
    /// <returns>Whether a declaration matches.</returns>
    private static bool HasDeclaration(AngleSharp.Dom.IElement source, string property, Func<string, bool> test)
    {
        if (source.GetAttribute(StyleAttribute) is not { } style)
        {
            return false;
        }

        foreach (var declaration in style.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (SplitDeclaration(declaration, out var name, out var value) && name == property && test(value))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Applies one declaration.</summary>
    /// <param name="name">The lower case property name.</param>
    /// <param name="value">The value.</param>
    /// <param name="target">The flow element.</param>
    /// <param name="block">Whether the flow element permits alignment.</param>
    /// <returns>Whether the declaration was recognized.</returns>
    private static bool ApplyDeclaration(string name, string value, TextElement target, bool block)
    {
        if (name is "background-color" or "background")
        {
            return SetBackground(target, value);
        }

        if ((name == "text-align" && !block) || !Declarations.TryGetValue(name, out var declaration) || !declaration.Convert(value, out var result))
        {
            return false;
        }

        SetFormatting(target, declaration.Property, result);
        return true;
    }

    /// <summary>Sets the background from a <c>background</c> shorthand or color.</summary>
    /// <param name="target">The flow element.</param>
    /// <param name="value">The CSS value.</param>
    /// <returns>Whether the declaration contained a supported color.</returns>
    private static bool SetBackground(TextElement target, string value)
    {
        if (TryColor(value, out var color))
        {
            SetFormatting(target, nameof(TextElement.Background), color);
            return true;
        }

        foreach (var token in value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (TryColor(token, out color))
            {
                SetFormatting(target, nameof(TextElement.Background), color);
                return true;
            }
        }

        return false;
    }

    /// <summary>Converts a previously normalized CSS font style.</summary>
    /// <param name="value">The normalized style name.</param>
    /// <returns>The flow font style.</returns>
    private static FontStyle ReadFontStyle(string value) => value switch
    {
        NormalFormatting => FontStyles.Normal,
        nameof(Italic) => FontStyles.Italic,
        _ => FontStyles.Oblique,
    };

    /// <summary>Creates the flow decorations for normalized CSS locations.</summary>
    /// <param name="value">The comma-separated locations.</param>
    /// <returns>The local decorations to publish.</returns>
    private static TextDecorationCollection ReadDecorations(string value)
    {
        var decorations = new TextDecorationCollection();
        foreach (var location in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            decorations.Add(new TextDecoration { Location = Enum.Parse<TextDecorationLocation>(location, true) });
        }

        return decorations;
    }

    /// <summary>Reads a CSS length as the text of a pixel size.</summary>
    /// <param name="value">The CSS length.</param>
    /// <param name="text">The size in pixels.</param>
    /// <returns>Whether the value is a positive finite length.</returns>
    private static bool TryLengthText(string value, out string text)
    {
        var understood = TryLength(value, out var pixels);
        text = pixels.ToString("R", CultureInfo.InvariantCulture);
        return understood;
    }

    /// <summary>Splits a declaration at its colon.</summary>
    /// <param name="declaration">The declaration.</param>
    /// <param name="name">The lower case property name.</param>
    /// <param name="value">The value without a trailing <c>!important</c>.</param>
    /// <returns>Whether the declaration has a name and a value.</returns>
    private static bool SplitDeclaration(string declaration, out string name, out string value)
    {
        name = string.Empty;
        value = string.Empty;
        var colon = declaration.IndexOf(':');
        if (colon < 1)
        {
            return false;
        }

        name = declaration[..colon].Trim().ToLowerInvariant();
        value = declaration[(colon + 1)..].Trim();
        var important = value.IndexOf('!');
        if (important >= 0)
        {
            value = value[..important].TrimEnd();
        }

        return value.Length != 0;
    }

    /// <summary>Reads a CSS font weight.</summary>
    /// <param name="value">The CSS value.</param>
    /// <param name="weight">The flow font weight.</param>
    /// <returns>Whether the value is a weight.</returns>
    private static bool TryWeight(string value, out string weight)
    {
        weight = value.Trim().ToLowerInvariant() switch
        {
            NormalKeyword or "lighter" => NormalFormatting,
            "bold" or "bolder" => BoldWeight,
            _ => string.Empty,
        };
        if (weight.Length != 0)
        {
            return true;
        }

        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number is < 1 or > MaximumWeight)
        {
            return false;
        }

        weight = FontWeight.FromOpenTypeWeight(number).ToString();
        return true;
    }

    /// <summary>Reads a CSS font style.</summary>
    /// <param name="value">The CSS value.</param>
    /// <param name="style">The flow font style.</param>
    /// <returns>Whether the value is a style.</returns>
    private static bool TryFontStyle(string value, out string style)
    {
        style = value.Trim().ToLowerInvariant() switch
        {
            NormalKeyword => NormalFormatting,
            "italic" => "Italic",
            "oblique" => "Oblique",
            _ => string.Empty,
        };
        return style.Length != 0;
    }

    /// <summary>Reads CSS decoration lines.</summary>
    /// <param name="value">The CSS value.</param>
    /// <param name="decorations">The comma separated flow decorations; empty for none.</param>
    /// <returns>Whether the value names at least one decoration or none.</returns>
    private static bool TryDecorations(string value, out string decorations)
    {
        var parts = new List<string>();
        var understood = false;
        foreach (var token in value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var part = token.ToLowerInvariant() switch
            {
                "underline" => "Underline",
                "overline" => "OverLine",
                "line-through" => "Strikethrough",
                NoneKeyword => string.Empty,
                _ => null,
            };
            understood |= part is not null;
            if (!string.IsNullOrEmpty(part) && !parts.Contains(part))
            {
                parts.Add(part);
            }
        }

        decorations = string.Join(Comma, parts);
        return understood;
    }

    /// <summary>Reads a vertical alignment.</summary>
    /// <param name="value">The CSS value.</param>
    /// <param name="baseline">The baseline alignment name.</param>
    /// <returns>Whether the value is a subscript or superscript.</returns>
    private static bool TryBaseline(string value, out string baseline)
    {
        baseline = value.Trim().ToLowerInvariant() switch
        {
            "sub" => "Subscript",
            "super" => "Superscript",
            _ => string.Empty,
        };
        return baseline.Length != 0;
    }

    /// <summary>Tests whether a family name holds characters that cannot be written safely.</summary>
    /// <param name="value">The family name.</param>
    /// <returns>Whether a delimiter or control character occurs.</returns>
    private static bool ContainsDelimiter(string value)
    {
        foreach (var character in value)
        {
            if (char.IsControl(character) || character is ';' or ':' or '{' or '}' or '\\')
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Formats channels as XAML color text.</summary>
    /// <param name="alpha">The alpha channel.</param>
    /// <param name="red">The red channel.</param>
    /// <param name="green">The green channel.</param>
    /// <param name="blue">The blue channel.</param>
    /// <returns>The color text.</returns>
    private static string Format(int alpha, int red, int green, int blue) => $"#{alpha:X2}{red:X2}{green:X2}{blue:X2}";

    /// <summary>Reads a named color.</summary>
    /// <param name="value">The color name.</param>
    /// <param name="color">The XAML color.</param>
    /// <returns>Whether the name is known and the color visible.</returns>
    private static bool TryNamedColor(string value, out string color)
    {
        color = string.Empty;
        try
        {
            var named = Color.Parse(value);
            color = Format(named.A, named.R, named.G, named.B);
            return named.A != 0;
        }
        catch (Exception exception) when (exception is NotSupportedException or FormatException or ArgumentException or OverflowException)
        {
            return false;
        }
    }

    /// <summary>Reads a hexadecimal CSS color without its hash.</summary>
    /// <param name="digits">The digits.</param>
    /// <param name="color">The XAML color.</param>
    /// <returns>Whether the digits form a visible color.</returns>
    private static bool TryHexColor(ReadOnlySpan<char> digits, out string color)
    {
        color = string.Empty;
        if (digits.Length is not (ShortRgbDigits or ShortRgbaDigits or LongRgbDigits or LongRgbaDigits)
            || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        Span<int> channels = stackalloc int[RgbaChannelCount];
        var count = ReadHexChannels(number, digits.Length, channels);
        return TryFormat(channels, count, out color);
    }

    /// <summary>Splits a packed hexadecimal color into its channels.</summary>
    /// <param name="number">The packed digits.</param>
    /// <param name="digitCount">The number of digits, which is three, four, six or eight.</param>
    /// <param name="channels">Receives red, green, blue and, with four or eight digits, alpha.</param>
    /// <returns>The number of channels.</returns>
    private static int ReadHexChannels(uint number, int digitCount, Span<int> channels)
    {
        var perChannel = digitCount is ShortRgbDigits or ShortRgbaDigits ? 1 : LongDigitsPerChannel;
        var count = digitCount / perChannel;
        var mask = perChannel == 1 ? NibbleMask : MaximumChannel;
        for (var channel = 0; channel < count; channel++)
        {
            var raw = (int)((number >> ((count - 1 - channel) * perChannel * NibbleBits)) & mask);
            channels[channel] = perChannel == 1 ? (raw << NibbleBits) | raw : raw;
        }

        return count;
    }

    /// <summary>Formats parsed channels as a XAML color.</summary>
    /// <param name="channels">Red, green, blue and optionally alpha.</param>
    /// <param name="count">The number of channels that were parsed.</param>
    /// <param name="color">The XAML color.</param>
    /// <returns>Whether the color is visible.</returns>
    private static bool TryFormat(ReadOnlySpan<int> channels, int count, out string color)
    {
        var alpha = count == RgbaChannelCount ? channels[RgbChannelCount] : MaximumChannel;
        color = Format(alpha, channels[0], channels[1], channels[2]);
        return alpha != 0;
    }

    /// <summary>Reads an <c>rgb()</c> or <c>rgba()</c> color.</summary>
    /// <param name="value">The CSS function.</param>
    /// <param name="color">The XAML color.</param>
    /// <returns>Whether the function is a visible color.</returns>
    private static bool TryFunctionColor(string value, out string color)
    {
        color = string.Empty;
        var open = value.IndexOf('(');
        var close = value.LastIndexOf(')');
        if (open < 0 || close < open)
        {
            return false;
        }

        var arguments = value[(open + 1)..close].Split(ColorSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (arguments.Length is not (RgbChannelCount or RgbaChannelCount))
        {
            return false;
        }

        Span<int> channels = stackalloc int[RgbaChannelCount];
        for (var index = 0; index < arguments.Length; index++)
        {
            if (!TryChannel(arguments[index], index == RgbChannelCount, out channels[index]))
            {
                return false;
            }
        }

        return TryFormat(channels, arguments.Length, out color);
    }

    /// <summary>Reads one argument of a color function.</summary>
    /// <param name="text">The argument.</param>
    /// <param name="fraction">Whether a plain number is a fraction of one, as the alpha of <c>rgba</c> is.</param>
    /// <param name="channel">The channel value from zero to 255.</param>
    /// <returns>Whether the text is a number or a percentage.</returns>
    private static bool TryChannel(string text, bool fraction, out int channel)
    {
        channel = 0;
        var percent = text.EndsWith('%');
        if (!double.TryParse(percent ? text[..^1] : text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
        {
            return false;
        }

        var unit = number / MaximumChannel;
        if (fraction)
        {
            unit = number;
        }

        if (percent)
        {
            unit = number / Percent;
        }

        channel = (int)Math.Round(Math.Clamp(unit, 0, 1) * MaximumChannel);
        return true;
    }
}
