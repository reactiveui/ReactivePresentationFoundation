// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Xml.Linq;
using AngleSharp.Dom;

namespace System.Windows.Documents;

/// <summary>Converts the inline content of pasted HTML.</summary>
internal sealed partial class RichHtmlImporter
{
    /// <summary>The yellow of a marked run.</summary>
    private const string MarkColor = "#FFFFFF00";

    /// <summary>The flow text decoration that strikes text through.</summary>
    private const string StrikethroughValue = "Strikethrough";

    /// <summary>The XAML inline element of the tags that map to one.</summary>
    private static readonly Dictionary<string, string> InlineNames = new(StringComparer.Ordinal)
    {
        ["b"] = nameof(Bold),
        ["strong"] = nameof(Bold),
        ["i"] = nameof(Italic),
        ["em"] = nameof(Italic),
        ["cite"] = nameof(Italic),
        ["dfn"] = nameof(Italic),
        ["var"] = nameof(Italic),
        ["u"] = nameof(Underline),
        ["ins"] = nameof(Underline),
    };

    /// <summary>The span attribute that a presentational tag implies.</summary>
    private static readonly Dictionary<string, (string Name, string Value)> TagFormatting = new(StringComparer.Ordinal)
    {
        ["s"] = (nameof(TextDecorations), StrikethroughValue),
        ["strike"] = (nameof(TextDecorations), StrikethroughValue),
        ["del"] = (nameof(TextDecorations), StrikethroughValue),
        ["sub"] = (nameof(Inline.BaselineAlignment), "Subscript"),
        ["sup"] = (nameof(Inline.BaselineAlignment), "Superscript"),
        ["code"] = (nameof(FontFamily), MonospaceFamily),
        ["kbd"] = (nameof(FontFamily), MonospaceFamily),
        ["samp"] = (nameof(FontFamily), MonospaceFamily),
        ["tt"] = (nameof(FontFamily), MonospaceFamily),
        ["mark"] = (nameof(TextElement.Background), MarkColor),
    };

    /// <summary>Creates the XAML inline of an HTML element with the formatting its tag implies.</summary>
    /// <param name="element">The HTML element.</param>
    /// <returns>The XAML inline.</returns>
    private static XElement CreateInline(IElement element)
    {
        var tag = element.LocalName;
        if (InlineNames.TryGetValue(tag, out var name))
        {
            return Xaml(name);
        }

        if (tag == "a")
        {
            return CreateAnchor(element);
        }

        if (tag == "font")
        {
            return CreateFont(element);
        }

        var span = Xaml(nameof(Span));
        if (TagFormatting.TryGetValue(tag, out var formatting))
        {
            span.SetAttributeValue(formatting.Name, formatting.Value);
        }

        return span;
    }

    /// <summary>Creates the hyperlink of an anchor, or a span when its destination is unusable.</summary>
    /// <param name="element">The HTML anchor.</param>
    /// <returns>The hyperlink or span.</returns>
    private static XElement CreateAnchor(IElement element)
    {
        if (element.GetAttribute("href") is not { } href || !TryNavigationUri(href, out var uri))
        {
            return Xaml(nameof(Span));
        }

        var link = Xaml(nameof(Hyperlink));
        link.SetAttributeValue("NavigateUri", uri);
        if (element.GetAttribute("target") is { Length: > 0 } name)
        {
            link.SetAttributeValue("TargetName", RichHtmlStyle.XmlSafe(name));
        }

        return link;
    }

    /// <summary>Creates the span of a legacy font element.</summary>
    /// <param name="element">The HTML font element.</param>
    /// <returns>The XAML span.</returns>
    private static XElement CreateFont(IElement element)
    {
        var span = Xaml(nameof(Span));
        if (element.GetAttribute("color") is { } color && RichHtmlStyle.TryColor(color, out var foreground))
        {
            span.SetAttributeValue(nameof(TextElement.Foreground), foreground);
        }

        if (element.GetAttribute("face") is { } face && RichHtmlStyle.TryFontFamily(face, out var family))
        {
            span.SetAttributeValue(nameof(FontFamily), family);
        }

        if (element.GetAttribute("size") is { } size && RichHtmlStyle.TryLegacyFontSize(size, out var pixels))
        {
            span.SetAttributeValue(nameof(TextElement.FontSize), pixels.ToString(CultureInfo.InvariantCulture));
        }

        return span;
    }

    /// <summary>Validates a navigation destination without throwing.</summary>
    /// <param name="href">The href attribute.</param>
    /// <param name="uri">The destination text.</param>
    /// <returns>Whether the destination is relative, HTTP, HTTPS or mailto.</returns>
    private static bool TryNavigationUri(string href, out string uri)
    {
        uri = string.Empty;
        try
        {
            uri = RichXamlCodec.ReadNavigationUri(RichHtmlStyle.XmlSafe(href.Trim())).OriginalString;
            return uri.Length != 0;
        }
        catch (Exception exception) when (exception is FormatException or UriFormatException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Adds an embedded image, or nothing when the source is not an image RPF decodes.</summary>
    /// <param name="element">The HTML image.</param>
    /// <param name="target">The XAML destination.</param>
    private static void AddImage(IElement element, XElement target)
    {
        if (element.GetAttribute("src") is not { } source || !RichHtmlCodec.CanDecodeImage(source))
        {
            return;
        }

        var image = Xaml(nameof(Controls.Image));
        image.SetAttributeValue(nameof(Controls.Image.Source), source.Trim());
        SetDimension(element, image, "width", nameof(Controls.Image.Width));
        SetDimension(element, image, "height", nameof(Controls.Image.Height));
        var container = Xaml(nameof(InlineUIContainer));
        container.Add(image);
        target.Add(container);
    }

    /// <summary>Copies a valid image dimension.</summary>
    /// <param name="element">The HTML image.</param>
    /// <param name="image">The XAML image.</param>
    /// <param name="attribute">The HTML attribute.</param>
    /// <param name="property">The XAML property.</param>
    private static void SetDimension(IElement element, XElement image, string attribute, string property)
    {
        if (element.GetAttribute(attribute) is not { } value || !RichHtmlStyle.TryLength(value, out var pixels))
        {
            return;
        }

        image.SetAttributeValue(property, pixels.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Adds text, collapsing whitespace as HTML renders it unless it is preserved.</summary>
    /// <param name="target">The XAML destination.</param>
    /// <param name="value">The text.</param>
    /// <param name="preserve">Whether whitespace and line breaks are kept.</param>
    private static void AddText(XElement target, string value, bool preserve)
    {
        var text = RichHtmlStyle.XmlSafe(value);
        if (preserve)
        {
            AddPreformatted(target, text);
            return;
        }

        text = CollapseWhitespace(text);
        if (target.LastNode is null or XElement { Name.LocalName: nameof(LineBreak) })
        {
            text = text.TrimStart(' ');
        }

        if (text.Length == 0)
        {
            return;
        }

        target.Add(new XText(text));
    }

    /// <summary>Adds text that keeps its spaces, turning line breaks into line break elements.</summary>
    /// <param name="target">The XAML destination.</param>
    /// <param name="text">The text.</param>
    private static void AddPreformatted(XElement target, string text)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0)
            {
                target.Add(Xaml(nameof(LineBreak)));
            }

            if (lines[index].Length != 0)
            {
                target.Add(new XText(lines[index]));
            }
        }
    }

    /// <summary>Collapses adjacent HTML whitespace characters to one space.</summary>
    /// <param name="value">The source text.</param>
    /// <returns>The normalized text.</returns>
    private static string CollapseWhitespace(string value)
    {
        var normalized = new StringBuilder(value.Length);
        var whitespace = false;
        foreach (var character in value)
        {
            var current = character is ' ' or '\t' or '\r' or '\n' or '\f';
            if (!current || !whitespace)
            {
                _ = normalized.Append(current ? ' ' : character);
            }

            whitespace = current;
        }

        return normalized.ToString();
    }

    /// <summary>Converts the children of an element as inline content.</summary>
    /// <param name="source">The HTML parent.</param>
    /// <param name="target">The XAML destination.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadInlines(INode source, XElement target, int depth, bool preserve)
    {
        foreach (var child in source.ChildNodes)
        {
            ReadInline(child, target, depth, preserve);
        }
    }

    /// <summary>Converts one node as inline content.</summary>
    /// <param name="source">The HTML node.</param>
    /// <param name="target">The XAML destination.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadInline(INode source, XElement target, int depth, bool preserve)
    {
        if (source is IText text)
        {
            AddText(target, text.Data, preserve);
            return;
        }

        if (source is not IElement element || IsSkipped(element))
        {
            return;
        }

        if (depth >= MaximumDepth)
        {
            AddText(target, PlainText(element), preserve);
            return;
        }

        var tag = element.LocalName;
        if (tag == "br")
        {
            target.Add(Xaml(nameof(LineBreak)));
            return;
        }

        if (tag == "img")
        {
            AddImage(element, target);
            return;
        }

        if (tag == "wbr")
        {
            return;
        }

        ReadInlineElement(element, target, depth, preserve);
    }

    /// <summary>Converts an element with inline or flattened block content.</summary>
    /// <param name="element">The HTML element.</param>
    /// <param name="target">The XAML destination.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadInlineElement(IElement element, XElement target, int depth, bool preserve)
    {
        preserve |= RichHtmlStyle.PreservesWhitespace(element);
        if (IsBlock(element))
        {
            ReadInlines(element, target, depth + 1, preserve || element.LocalName == PreTag);
            target.Add(Xaml(nameof(LineBreak)));
            return;
        }

        var node = CreateInline(element);
        RichHtmlStyle.Apply(element, node, false);
        target.Add(node);
        ReadInlines(element, node, depth + 1, preserve);
    }
}
