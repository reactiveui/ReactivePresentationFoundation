// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using AngleSharp.Dom;

namespace System.Windows.Documents;

/// <summary>Converts the inline content of pasted HTML.</summary>
internal sealed partial class RichHtmlImporter
{
    /// <summary>The yellow of a marked run.</summary>
    private const string MarkColor = "#FFFFFF00";

    /// <summary>The flow text decoration that strikes text through.</summary>
    private const string StrikethroughValue = "Strikethrough";

    /// <summary>The flow inline element of the tags that map to one.</summary>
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

    /// <summary>Creates the flow inline of an HTML element with the formatting its tag implies.</summary>
    /// <param name="element">The HTML element.</param>
    /// <returns>The flow inline.</returns>
    private static Span CreateInline(IElement element)
    {
        var tag = element.LocalName;
        if (InlineNames.TryGetValue(tag, out var name))
        {
            return name switch
            {
                nameof(Bold) => InitializeInline(new Bold()),
                nameof(Italic) => InitializeInline(new Italic()),
                _ => InitializeInline(new Underline()),
            };
        }

        if (tag == "a")
        {
            return CreateAnchor(element);
        }

        if (tag == "font")
        {
            return CreateFont(element);
        }

        var span = InitializeInline(new Span());
        if (TagFormatting.TryGetValue(tag, out var formatting))
        {
            RichHtmlStyle.SetFormatting(span, formatting.Name, formatting.Value);
        }

        return span;
    }

    /// <summary>Creates the hyperlink of an anchor, or a span when its destination is unusable.</summary>
    /// <param name="element">The HTML anchor.</param>
    /// <returns>The hyperlink or span.</returns>
    private static Span CreateAnchor(IElement element)
    {
        if (element.GetAttribute("href") is not { } href || !TryNavigationUri(href, out var uri))
        {
            return InitializeInline(new Span());
        }

        var link = InitializeInline(new Hyperlink());
        link.NavigateUri = uri;
        if (element.GetAttribute("target") is { Length: > 0 } name)
        {
            link.TargetName = RichHtmlStyle.XmlSafe(name);
        }

        return link;
    }

    /// <summary>Creates the span of a legacy font element.</summary>
    /// <param name="element">The HTML font element.</param>
    /// <returns>The flow span.</returns>
    private static Span CreateFont(IElement element)
    {
        var span = InitializeInline(new Span());
        if (element.GetAttribute("color") is { } color && RichHtmlStyle.TryColor(color, out var foreground))
        {
            RichHtmlStyle.SetFormatting(span, nameof(TextElement.Foreground), foreground);
        }

        if (element.GetAttribute("face") is { } face && RichHtmlStyle.TryFontFamily(face, out var family))
        {
            span.FontFamily = new(family);
        }

        if (element.GetAttribute("size") is { } size && RichHtmlStyle.TryLegacyFontSize(size, out var pixels))
        {
            span.FontSize = pixels;
        }

        return span;
    }

    /// <summary>Validates a navigation destination without throwing.</summary>
    /// <param name="href">The href attribute.</param>
    /// <param name="uri">The destination text.</param>
    /// <returns>Whether the destination is relative, HTTP, HTTPS or mailto.</returns>
    private static bool TryNavigationUri(string href, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Uri? uri)
    {
        uri = null;
        try
        {
            uri = RichXamlCodec.ReadNavigationUri(RichHtmlStyle.XmlSafe(href.Trim()));
            return uri.OriginalString.Length != 0;
        }
        catch (Exception exception) when (exception is FormatException or UriFormatException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Adds an embedded image, or nothing when the source is not an image RPF decodes.</summary>
    /// <param name="element">The HTML image.</param>
    /// <param name="target">The destination inlines.</param>
    private static void AddImage(IElement element, InlineCollection target)
    {
        if (element.GetAttribute("src") is not { } source || !RichHtmlCodec.TryReadEmbeddedImage(source, out var bitmap))
        {
            return;
        }

        var image = new Image { Source = bitmap };
        if (element.GetAttribute("width") is { } width && RichHtmlStyle.TryLength(width, out var pixelWidth))
        {
            image.Width = pixelWidth;
        }

        if (element.GetAttribute("height") is { } height && RichHtmlStyle.TryLength(height, out var pixelHeight))
        {
            image.Height = pixelHeight;
        }

        target.Add(InitializeInline(new InlineUIContainer(image)));
    }

    /// <summary>Applies the theme style before assigning explicit HTML formatting.</summary>
    /// <typeparam name="TInline">The built-in inline type.</typeparam>
    /// <param name="inline">The detached inline.</param>
    /// <returns>The initialized inline.</returns>
    private static TInline InitializeInline<TInline>(TInline inline)
        where TInline : Inline
    {
        inline.CompleteInitialization();
        return inline;
    }

    /// <summary>Adds text, collapsing whitespace as HTML renders it unless it is preserved.</summary>
    /// <param name="target">The destination inlines.</param>
    /// <param name="value">The text.</param>
    /// <param name="preserve">Whether whitespace and line breaks are kept.</param>
    private static void AddText(InlineCollection target, string value, bool preserve)
    {
        var text = RichHtmlStyle.XmlSafe(value);
        if (preserve)
        {
            AddPreformatted(target, text);
            return;
        }

        text = CollapseWhitespace(text);
        if (target.LastInline is null or LineBreak)
        {
            text = text.TrimStart(' ');
        }

        if (text.Length == 0)
        {
            return;
        }

        target.Add(new Run(text));
    }

    /// <summary>Adds text that keeps its spaces, turning line breaks into line break elements.</summary>
    /// <param name="target">The destination inlines.</param>
    /// <param name="text">The text.</param>
    private static void AddPreformatted(InlineCollection target, string text)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0)
            {
                target.Add(InitializeInline(new LineBreak()));
            }

            if (lines[index].Length != 0)
            {
                target.Add(new Run(lines[index]));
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
    /// <param name="target">The destination inlines.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadInlines(INode source, InlineCollection target, int depth, bool preserve)
    {
        foreach (var child in source.ChildNodes)
        {
            ReadInline(child, target, depth, preserve);
        }
    }

    /// <summary>Converts one node as inline content.</summary>
    /// <param name="source">The HTML node.</param>
    /// <param name="target">The destination inlines.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadInline(INode source, InlineCollection target, int depth, bool preserve)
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
            target.Add(InitializeInline(new LineBreak()));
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
    /// <param name="target">The destination inlines.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadInlineElement(IElement element, InlineCollection target, int depth, bool preserve)
    {
        preserve |= RichHtmlStyle.PreservesWhitespace(element);
        if (IsBlock(element))
        {
            ReadInlines(element, target, depth + 1, preserve || element.LocalName == PreTag);
            target.Add(InitializeInline(new LineBreak()));
            return;
        }

        var node = CreateInline(element);
        _ = RichHtmlStyle.Apply(element, node, false);
        ReadInlines(element, node.Inlines, depth + 1, preserve);
        target.Add(node);
    }
}
