// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

namespace System.Windows.Documents;

/// <summary>Handles the explicit supported CSS and embedded image subset.</summary>
internal static partial class RichHtmlCodec
{
    /// <summary>The PNG media type.</summary>
    private const string PngMimeType = "image/png";

    /// <summary>The JPEG media type.</summary>
    private const string JpegMimeType = "image/jpeg";

    /// <summary>The length of a CSS unit suffix.</summary>
    private const int UnitSuffixLength = 2;

    /// <summary>The device independent pixels per typographic point.</summary>
    private const double PixelsPerPoint = 96D / 72D;

    /// <summary>The first character after the RGB function prefix.</summary>
    private const int RgbPrefixLength = 4;

    /// <summary>The length of a three-channel shorthand hexadecimal color.</summary>
    private const int ShortColorLength = 4;

    /// <summary>The PNG file signature.</summary>
    private static readonly byte[] PngSignature = Convert.FromHexString("89504E470D0A1A0A");

    /// <summary>The JPEG file signature prefix.</summary>
    private static readonly byte[] JpegSignature = Convert.FromHexString("FFD8FF");

    /// <summary>Converts supported paragraph alignment.</summary>
    /// <param name = "value">The CSS value.</param>
    /// <returns>The flow alignment.</returns>
    private static string Alignment(string value) => value.ToLowerInvariant() switch
    {
        "left" => "Left",
        "right" => "Right",
        "center" => "Center",
        "justify" => "Justify",
        _ => throw new NotSupportedException("Unsupported HTML alignment."),
    };

    /// <summary>Formats a flow color in CSS channel order.</summary>
    /// <param name = "value">The flow color.</param>
    /// <returns>The CSS color.</returns>
    private static string CssColor(string value)
    {
        var color = Color.Parse(value);
        return $"#{color.R:X2}{color.G:X2}{color.B:X2}{color.A:X2}";
    }

    /// <summary>Formats supported flow text decoration lines.</summary>
    /// <param name = "value">The flow decorations.</param>
    /// <returns>The CSS decorations.</returns>
    private static string CssDecorations(string value)
    {
        var parts = new List<string>();
        foreach (var part in value.Split(','))
        {
            parts.Add(part switch
            {
                "Underline" => "underline",
                "Strikethrough" => "line-through",
                "OverLine" => "overline",
                _ => throw new NotSupportedException("Unsupported decoration."),
            });
        }

        return string.Join(" ", parts);
    }

    /// <summary>Maps supported flow formatting to CSS properties.</summary>
    /// <param name = "property">The flow property.</param>
    /// <returns>The CSS property.</returns>
    private static string CssName(string property) => property switch
    {
        nameof(FontFamily) => "font-family",
        nameof(TextElement.FontSize) => "font-size",
        nameof(TextElement.FontWeight) => "font-weight",
        nameof(TextElement.FontStyle) => "font-style",
        nameof(TextElement.Foreground) => "color",
        nameof(TextElement.Background) => "background-color",
        nameof(TextDecorations) => "text-decoration",
        nameof(TextAlignment) => "text-align",
        _ => throw new NotSupportedException($"Unsupported HTML formatting '{property}'."),
    };

    /// <summary>Formats a supported flow property as CSS.</summary>
    /// <param name = "property">The flow property.</param>
    /// <param name = "value">The flow value.</param>
    /// <returns>The CSS value.</returns>
    private static string CssValue(string property, string value) => property switch
    {
        nameof(TextElement.Foreground) or nameof(TextElement.Background) => CssColor(value),
        nameof(TextDecorations) => CssDecorations(value),
        nameof(TextElement.FontSize) => $"{value}px",
        nameof(FontFamily) => FontFamilyText(value),
        _ => value,
    };

    /// <summary>Converts supported decoration lines.</summary>
    /// <param name = "value">The CSS value.</param>
    /// <returns>The XAML value.</returns>
    private static string Decorations(string value)
    {
        var parts = new List<string>();
        foreach (var part in value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            parts.Add(ReadDecoration(part));
        }

        return string.Join(",", parts);
    }

    /// <summary>Converts absolute CSS lengths to device independent pixels.</summary>
    /// <param name = "value">The CSS length.</param>
    /// <returns>The normalized length.</returns>
    private static string Dimension(string value)
    {
        var scale = 1D;
        if (value.EndsWith("px", StringComparison.OrdinalIgnoreCase))
        {
            value = value[..^UnitSuffixLength];
        }
        else if (value.EndsWith("pt", StringComparison.OrdinalIgnoreCase))
        {
            value = value[..^UnitSuffixLength];
            scale = PixelsPerPoint;
        }

        var number = double.Parse(value, CultureInfo.InvariantCulture) * scale;
        if (!double.IsFinite(number) || number <= 0)
        {
            throw new FormatException("CSS dimensions must be finite positive lengths.");
        }

        return number.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Expands three-channel CSS hexadecimal shorthand.</summary>
    /// <param name = "value">The CSS color.</param>
    /// <returns>The full CSS color.</returns>
    private static string ExpandColor(string value) => value.Length == ShortColorLength && value[0] == '#' ? $"#{value[1]}{value[1]}{value[2]}{value[2]}{value[3]}{value[3]}" : value;

    /// <summary>Rejects CSS delimiters inside a font family value.</summary>
    /// <param name = "value">The family value.</param>
    /// <returns>The passive family text.</returns>
    private static string FontFamilyText(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new NotSupportedException("A font family is required.");
        }

        foreach (var character in value)
        {
            if (char.IsControl(character) || character is ';' or ':' or '{' or '}' or '\\')
            {
                throw new NotSupportedException("The font family cannot be represented safely in inline CSS.");
            }
        }

        return value;
    }

    /// <summary>Maps supported flow elements to HTML tags.</summary>
    /// <param name = "name">The flow element name.</param>
    /// <returns>The HTML tag.</returns>
    private static string HtmlName(string name) => name switch
    {
        nameof(Section) => DivisionTag,
        nameof(Paragraph) => ParagraphTag,
        nameof(Span) or nameof(Run) => "span",
        nameof(Bold) => "b",
        nameof(Italic) => "i",
        nameof(Underline) => "u",
        nameof(Hyperlink) => AnchorTag,
        nameof(LineBreak) => "br",
        nameof(Figure) or nameof(Floater) => "figure",
        _ => throw new NotSupportedException("Unsupported HTML document element."),
    };

    /// <summary>Validates the encoded bitmap signature.</summary>
    /// <param name = "bytes">The encoded image.</param>
    /// <returns>The MIME type.</returns>
    private static string ImageType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith(PngSignature))
        {
            return PngMimeType;
        }

        if (bytes.StartsWith(JpegSignature))
        {
            return JpegMimeType;
        }

        throw new NotSupportedException("Only PNG and JPEG embedded images are supported.");
    }

    /// <summary>Finds an element's single child.</summary>
    /// <param name = "source">The containing element.</param>
    /// <returns>The only child.</returns>
    private static XElement OnlyElement(XElement source)
    {
        XElement? result = null;
        foreach (var child in source.Elements())
        {
            if (result is not null)
            {
                throw new FormatException("An image container must have exactly one child.");
            }

            result = child;
        }

        return result ?? throw new FormatException("An image container must have a child.");
    }

    /// <summary>Converts CSS color channels into unambiguous ARGB.</summary>
    /// <param name = "value">The CSS color.</param>
    /// <returns>The XAML color.</returns>
    private static string ReadColor(string value)
    {
        if (value.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase) && value.EndsWith(')'))
        {
            var channels = value[RgbPrefixLength..^1].Split(',', StringSplitOptions.TrimEntries);
            if (channels.Length != 3)
            {
                throw new FormatException("Invalid CSS RGB color.");
            }

            return $"#FF{byte.Parse(channels[0], CultureInfo.InvariantCulture):X2}{byte.Parse(channels[1], CultureInfo.InvariantCulture):X2}{byte.Parse(channels[2], CultureInfo.InvariantCulture):X2}";
        }

        var color = value.ToLowerInvariant() switch
        {
            "blue" => Color.Parse("#0000FF"),
            "green" => Color.Parse("#008000"),
            "yellow" => Color.Parse("#FFFF00"),
            _ => Color.Parse(ExpandColor(value)),
        };
        if (value.Length == 9 && value[0] == '#')
        {
            color = Color.FromArgb(color.B, color.A, color.R, color.G);
        }

        return $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    /// <summary>Converts one CSS text decoration.</summary>
    /// <param name = "value">The CSS decoration.</param>
    /// <returns>The flow decoration.</returns>
    private static string ReadDecoration(string value) => value.ToLowerInvariant() switch
    {
        "none" => string.Empty,
        "underline" => "Underline",
        "overline" => "OverLine",
        "line-through" => "Strikethrough",
        _ => throw new NotSupportedException("Unsupported HTML text decoration."),
    };

    /// <summary>Converts a CSS font style.</summary>
    /// <param name = "value">The CSS value.</param>
    /// <returns>The flow font style.</returns>
    private static string ReadFontStyle(string value) => value.ToLowerInvariant() switch
    {
        "normal" => "Normal",
        "italic" => "Italic",
        "oblique" => "Oblique",
        _ => throw new NotSupportedException("Unsupported CSS font style."),
    };

    /// <summary>Reads only embedded PNG or JPEG images.</summary>
    /// <param name = "value">The image URI.</param>
    /// <returns>The bitmap.</returns>
    private static BitmapSource ReadImage(string value)
    {
        var comma = value.IndexOf(',');
        if (comma < 0 || value[..comma] is not ("data:image/png;base64" or "data:image/jpeg;base64"))
        {
            throw new NotSupportedException("HTML supports only embedded PNG and JPEG images.");
        }

        var bytes = Convert.FromBase64String(value[(comma + 1)..]);
        if (bytes.Length > RichXamlCodec.MaximumBytes || value[..comma] != $"data:{ImageType(bytes)};base64")
        {
            throw new FormatException("The embedded image type or size is invalid.");
        }

        return ImageType(bytes) == PngMimeType ? RichImageCodec.ReadPng(bytes) : BitmapSource.Decode(bytes);
    }

    /// <summary>Materializes HTML character backgrounds and decoration ranges on imported runs.</summary>
    /// <param name="element">The imported flow element.</param>
    /// <param name="background">The nearest enclosing HTML background.</param>
    /// <param name="decorations">The enclosing HTML decoration ranges.</param>
    private static void MaterializeHtmlFormatting(TextElement element, Brush? background, TextDecorationCollection? decorations)
    {
        background = element.Background ?? background;
        if (element.HasLocalValue(TextElement.TextDecorationsProperty) && element.TextDecorations is { Count: > 0 } ownDecorations)
        {
            decorations = CombineDecorations(decorations, ownDecorations);
        }

        if (element is Run run)
        {
            if (background is not null)
            {
                run.Background = background;
            }

            if (decorations is { Count: > 0 })
            {
                run.SetValue(TextElement.TextDecorationsProperty, TextElement.CloneFormattingValue(decorations));
            }
        }

        foreach (var child in element.Children)
        {
            MaterializeHtmlFormatting(child, background, decorations);
        }
    }

    /// <summary>Combines ancestor and local HTML decoration locations.</summary>
    /// <param name="inherited">The ancestor ranges.</param>
    /// <param name="own">The local ranges.</param>
    /// <returns>The distinct combined ranges.</returns>
    private static TextDecorationCollection CombineDecorations(TextDecorationCollection? inherited, TextDecorationCollection own)
    {
        var combined = new TextDecorationCollection();
        if (inherited is not null)
        {
            AppendDistinctDecorations(combined, inherited);
        }

        AppendDistinctDecorations(combined, own);
        return combined;
    }

    /// <summary>Copies decoration locations that are not already present.</summary>
    /// <param name="target">The combined collection.</param>
    /// <param name="source">The source ranges.</param>
    private static void AppendDistinctDecorations(TextDecorationCollection target, TextDecorationCollection source)
    {
        foreach (var decoration in source)
        {
            var present = false;
            foreach (var existing in target)
            {
                present |= existing.Location == decoration.Location;
            }

            if (!present)
            {
                target.Add(decoration.CloneCurrentValue());
            }
        }
    }

    /// <summary>Reads declarations in the bounded inline style grammar.</summary>
    /// <param name = "style">The declarations.</param>
    /// <param name = "target">The destination.</param>
    private static void ReadStyle(string style, XElement target)
    {
        foreach (var declaration in style.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var colon = declaration.IndexOf(':');
            if (colon < 1)
            {
                throw new FormatException("Invalid CSS declaration.");
            }

            var property = declaration[..colon].Trim().ToLowerInvariant();
            var value = declaration[(colon + 1)..].Trim();
            var name = StyleProperty(property, value, target);
            if (value.Equals("inherit", StringComparison.OrdinalIgnoreCase) || name.Length == 0)
            {
                continue;
            }

            target.SetAttributeValue(name, StyleValue(name, value));
        }
    }

    /// <summary>Converts a CSS font weight.</summary>
    /// <param name = "value">The CSS value.</param>
    /// <returns>The flow font weight.</returns>
    private static string ReadWeight(string value) => value.ToLowerInvariant() switch
    {
        "normal" => "Normal",
        "bold" => "Bold",
        _ => FontWeight.FromOpenTypeWeight(int.Parse(value, CultureInfo.InvariantCulture)).ToString(),
    };

    /// <summary>Maps supported CSS declarations to flow properties.</summary>
    /// <param name = "property">The CSS property.</param>
    /// <param name = "value">The CSS value.</param>
    /// <param name = "target">The destination element.</param>
    /// <returns>The flow property name.</returns>
    private static string StyleProperty(string property, string value, XElement target) => property switch
    {
        "color" => nameof(TextElement.Foreground),
        "background-color" => nameof(TextElement.Background),
        "font-family" => nameof(FontFamily),
        "font-size" => nameof(TextElement.FontSize),
        "font-weight" => nameof(TextElement.FontWeight),
        "font-style" => nameof(TextElement.FontStyle),
        "text-decoration" or "text-decoration-line" => nameof(TextDecorations),
        "text-align" when target.Name.LocalName is nameof(Paragraph) or nameof(Section) => nameof(TextAlignment),
        "white-space" when value.Equals("pre-wrap", StringComparison.OrdinalIgnoreCase) => string.Empty,
        _ => throw new NotSupportedException($"CSS property '{property}' is not supported."),
    };

    /// <summary>Converts a supported CSS value.</summary>
    /// <param name = "name">The destination property.</param>
    /// <param name = "value">The CSS value.</param>
    /// <returns>The flow property value.</returns>
    private static string StyleValue(string name, string value) => name switch
    {
        nameof(TextElement.Foreground) or nameof(TextElement.Background) => ReadColor(value),
        nameof(TextElement.FontSize) => Dimension(value),
        nameof(FontFamily) => FontFamilyText(value.Trim('"', '\'')),
        nameof(TextElement.FontWeight) => ReadWeight(value),
        nameof(TextElement.FontStyle) => ReadFontStyle(value),
        nameof(TextAlignment) => Alignment(value),
        nameof(TextDecorations) => Decorations(value),
        _ => value,
    };

    /// <summary>Writes a flow attribute as HTML or inline CSS.</summary>
    /// <param name = "target">The HTML element.</param>
    /// <param name = "style">The CSS declarations.</param>
    /// <param name = "attribute">The flow attribute.</param>
    private static void WriteAttribute(XElement target, StringBuilder style, XAttribute attribute)
    {
        var property = attribute.Name.LocalName;
        var html = property switch
        {
            nameof(Image.Source) => "src",
            nameof(Image.Width) => "width",
            nameof(Image.Height) => "height",
            "NavigateUri" => "href",
            "TargetName" => TargetAttributeName,
            _ => null,
        };
        if (html is not null)
        {
            target.SetAttributeValue(html, attribute.Value);
            return;
        }

        if (property is "space" or "HasTrailingParagraphBreakOnPaste")
        {
            return;
        }

        _ = style.Append(CssName(property)).Append(':').Append(CssValue(property, attribute.Value)).Append(';');
    }

    /// <summary>Serializes XAML nodes to semantic HTML.</summary>
    /// <param name = "source">The supported XAML node.</param>
    /// <returns>The HTML element.</returns>
    private static XElement WriteElement(XElement source)
    {
        var name = source.Name.LocalName;
        return name switch
        {
            nameof(Image) => WriteImageElement(source),
            nameof(InlineUIContainer) => source.HasElements ? WriteElement(OnlyElement(source)) : new XElement("span"),
            nameof(BlockUIContainer) => WriteBlockContainer(source),
            _ when IsTableOrListElement(name) => WriteTableOrList(source),
            _ => WriteTextElement(source, name),
        };
    }

    /// <summary>Wraps the element of a block container in a paragraph.</summary>
    /// <param name = "source">The block container node.</param>
    /// <returns>The HTML paragraph.</returns>
    private static XElement WriteBlockContainer(XElement source)
    {
        var paragraph = new XElement(HtmlName(nameof(Paragraph)));
        paragraph.SetAttributeValue(StyleAttributeName, "white-space:pre-wrap;");
        paragraph.Add(WriteElement(OnlyElement(source)));
        return paragraph;
    }

    /// <summary>Writes a text element with its attributes as style and its children.</summary>
    /// <param name = "source">The XAML node.</param>
    /// <param name = "name">The local name of the node.</param>
    /// <returns>The HTML element.</returns>
    private static XElement WriteTextElement(XElement source, string name)
    {
        var target = new XElement(HtmlName(name));
        var style = new StringBuilder("white-space:pre-wrap;");
        foreach (var attribute in source.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration)
            {
                WriteAttribute(target, style, attribute);
            }
        }

        target.SetAttributeValue(StyleAttributeName, style.ToString());
        foreach (var node in source.Nodes())
        {
            if (node is XElement child)
            {
                target.Add(WriteElement(child));
            }
            else if (node is XText text)
            {
                target.Add(new XText(text.Value));
            }
        }

        return target;
    }

    /// <summary>Writes bitmap bytes as a passive data URI.</summary>
    /// <param name = "bitmap">The bitmap.</param>
    /// <returns>The data URI.</returns>
    private static string WriteImage(BitmapSource bitmap)
    {
        var bytes = RichImageCodec.WritePng(bitmap);
        return $"data:{ImageType(bytes)};base64,{Convert.ToBase64String(bytes)}";
    }

    /// <summary>Writes an embedded image and its dimensions.</summary>
    /// <param name = "source">The flow image.</param>
    /// <returns>The HTML image.</returns>
    private static XElement WriteImageElement(XElement source)
    {
        var bitmap = OnlyElement(OnlyElement(source));
        var uri = bitmap.Attribute("UriSource")?.Value ?? throw new FormatException("An image URI is required.");
        var image = new XElement(ImageTag, new XAttribute("src", uri));
        foreach (var dimension in source.Attributes())
        {
            if (dimension.Name.LocalName is nameof(Image.Width) or nameof(Image.Height))
            {
                image.SetAttributeValue(dimension.Name.LocalName.ToLowerInvariant(), dimension.Value);
            }
        }

        return image;
    }
}
