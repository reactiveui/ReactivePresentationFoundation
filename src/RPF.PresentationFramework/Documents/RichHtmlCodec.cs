// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Controls;
using System.Xml.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace System.Windows.Documents;

/// <summary>Converts passive HTML fragments through the supported flow document grammar.</summary>
internal static partial class RichHtmlCodec
{
    /// <summary>The maximum supported nesting depth.</summary>
    private const int MaximumDepth = 128;

    /// <summary>The HTML paragraph tag.</summary>
    private const string ParagraphTag = "p";

    /// <summary>The legacy HTML font tag.</summary>
    private const string FontTag = "font";

    /// <summary>The HTML anchor tag.</summary>
    private const string AnchorTag = "a";

    /// <summary>The HTML image tag.</summary>
    private const string ImageTag = "img";

    /// <summary>The HTML division tag.</summary>
    private const string DivisionTag = "div";

    /// <summary>The HTML section tag.</summary>
    private const string SectionTag = "section";

    /// <summary>The HTML inline style attribute.</summary>
    private const string StyleAttributeName = "style";

    /// <summary>The HTML navigation target attribute.</summary>
    private const string TargetAttributeName = "target";

    /// <summary>Stores the strict UTF-8 decoder.</summary>
    private static readonly UTF8Encoding Utf8 = new(false, true);

    /// <summary>Reads a bounded HTML fragment without network or script services.</summary>
    /// <param name = "bytes">UTF-8 fragment bytes.</param>
    /// <returns>The flow document.</returns>
    internal static FlowDocument Read(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > RichXamlCodec.MaximumBytes)
        {
            throw new FormatException("The HTML fragment exceeds the size limit.");
        }

        using var html = new HtmlParser().ParseDocument(Utf8.GetString(bytes));
        ValidateHead(html.Head);
        var root = Xaml(nameof(Section));
        if (html.Body is { } body)
        {
            ReadAttributes(body, root);
            ReadBlocks(body, root, 0);
            if (!EndsWithParagraph(body))
            {
                root.SetAttributeValue("HasTrailingParagraphBreakOnPaste", false);
            }
        }

        var document = RichXamlCodec.ReadTree(root, ReadImage);
        MaterializeHtmlFormatting(document, null, null);
        return document;
    }

    /// <summary>Writes a passive HTML fragment with explicit effective formatting.</summary>
    /// <param name = "document">The flow document.</param>
    /// <returns>The UTF-8 fragment.</returns>
    internal static byte[] Write(FlowDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var xaml = RichXamlCodec.WriteTree(document, WriteImage);
        if (xaml.Attribute("HasTrailingParagraphBreakOnPaste")?.Value == "false" && LastParagraph(xaml) is { } last)
        {
            var wrapper = Xaml(nameof(Section));
            foreach (var attribute in last.Attributes())
            {
                wrapper.SetAttributeValue(attribute.Name, attribute.Value);
            }

            var span = Xaml(nameof(Span));
            span.Add(last.Nodes());
            wrapper.Add(span);
            last.ReplaceWith(wrapper);
        }

        var html = WriteElement(xaml);
        if (xaml.Name.LocalName == nameof(Section))
        {
            html.Name = "body";
        }

        var result = Utf8.GetBytes(html.ToString(SaveOptions.DisableFormatting));
        if (result.Length > RichXamlCodec.MaximumBytes)
        {
            throw new FormatException("The HTML fragment exceeds the size limit.");
        }

        return result;
    }

    /// <summary>Collapses adjacent HTML whitespace characters.</summary>
    /// <param name = "value">The source text.</param>
    /// <returns>The normalized text.</returns>
    private static string CollapseWhitespace(string value)
    {
        var normalized = new StringBuilder();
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

    /// <summary>Identifies an explicit trailing paragraph boundary.</summary>
    /// <param name = "source">The HTML container.</param>
    /// <returns>Whether its last meaningful child closes a paragraph.</returns>
    private static bool EndsWithParagraph(INode source)
    {
        INode? last = null;
        foreach (var child in source.ChildNodes)
        {
            if (!IsIgnorable(child))
            {
                last = child;
            }
        }

        return last is IElement element && BlockEndsWithParagraph(element);
    }

    /// <summary>Tests whether an HTML block ends with a paragraph.</summary>
    /// <param name="element">The HTML block.</param>
    /// <returns>Whether the block is a paragraph, or a container, table or list whose last block ends with one.</returns>
    private static bool BlockEndsWithParagraph(IElement element) => element.LocalName switch
    {
        ParagraphTag => true,
        DivisionTag or SectionTag or ListItemTag or CellTag => EndsWithParagraph(element),
        TableTag => TableEndsWithParagraph(element),
        UnorderedListTag or OrderedListTag => ListEndsWithParagraph(element),
        _ => false,
    };

    /// <summary>Maps supported inline tags to flow elements.</summary>
    /// <param name = "tag">The HTML tag.</param>
    /// <returns>The XAML element name.</returns>
    private static string InlineName(string tag) => tag switch
    {
        "span" or FontTag or "s" or "strike" => nameof(Span),
        "b" or "strong" => nameof(Bold),
        "i" or "em" => nameof(Italic),
        "u" => nameof(Underline),
        AnchorTag => nameof(Hyperlink),
        "br" => nameof(LineBreak),
        ImageTag => nameof(InlineUIContainer),
        _ => throw new NotSupportedException($"HTML element '{tag}' is not supported."),
    };

    /// <summary>Tests whether a node carries no meaningful content.</summary>
    /// <param name = "node">The HTML node.</param>
    /// <returns>Whether the node is a comment or whitespace.</returns>
    private static bool IsIgnorable(INode node) => node is IComment || (node is IText text && string.IsNullOrWhiteSpace(text.Data));

    /// <summary>Recognizes metadata that does not change rendered content.</summary>
    /// <param name = "source">The HTML element.</param>
    /// <param name = "attribute">The HTML attribute.</param>
    /// <returns>Whether the attribute can be ignored safely.</returns>
    private static bool IsPassiveAttribute(IElement source, IAttr attribute) => attribute.Name switch
    {
        "title" or "lang" or "id" => true,
        "src" or "width" or "height" => source.LocalName == ImageTag,
        "alt" => source.LocalName == ImageTag && attribute.Value.Length == 0,
        _ => false,
    };

    /// <summary>Finds the paragraph that ends a fragment, which is the last paragraph of the last block chain through sections, tables and lists.</summary>
    /// <param name="root">The XAML root.</param>
    /// <returns>The final paragraph, if the last block is one.</returns>
    private static XElement? LastParagraph(XElement root)
    {
        var current = LastBlockChild(root);
        while (current is not null && current.Name.LocalName != nameof(Paragraph))
        {
            current = current.Name.LocalName is nameof(Section) or nameof(Table) or nameof(TableRowGroup) or nameof(TableRow) or nameof(TableCell) or nameof(List) or nameof(ListItem)
                ? LastBlockChild(current)
                : null;
        }

        return current;
    }

    /// <summary>Finds the last child element that is no column definition.</summary>
    /// <param name="parent">The XAML element.</param>
    /// <returns>The last child, or null.</returns>
    private static XElement? LastBlockChild(XElement parent)
    {
        XElement? last = null;
        foreach (var child in parent.Elements())
        {
            if (child.Name.LocalName != TableColumnsName)
            {
                last = child;
            }
        }

        return last;
    }

    /// <summary>Enforces a safe nesting bound.</summary>
    /// <param name = "depth">The nesting depth.</param>
    private static void ParagraphBoundary(int depth)
    {
        if (depth <= MaximumDepth)
        {
            return;
        }

        throw new FormatException("The HTML nesting depth exceeds the limit.");
    }

    /// <summary>Checks inherited preformatted whitespace.</summary>
    /// <param name = "source">The source node.</param>
    /// <returns>Whether an ancestor requests preserved whitespace.</returns>
    private static bool PreservesWhitespace(INode source)
    {
        for (var parent = source.ParentElement; parent is not null; parent = parent.ParentElement)
        {
            if (parent.GetAttribute(StyleAttributeName)?.Contains("pre-wrap", StringComparison.OrdinalIgnoreCase) == true)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Converts a supported HTML attribute to a flow attribute.</summary>
    /// <param name = "source">The HTML element.</param>
    /// <param name = "attribute">The HTML attribute.</param>
    /// <returns>The flow attribute.</returns>
    private static XAttribute ReadAttribute(IElement source, IAttr attribute) => attribute.Name switch
    {
        "href" when source.LocalName == AnchorTag => new XAttribute("NavigateUri", RichXamlCodec.ReadNavigationUri(attribute.Value).OriginalString),
        TargetAttributeName when source.LocalName == AnchorTag => new XAttribute("TargetName", attribute.Value),
        "color" when source.LocalName == FontTag => new XAttribute(nameof(TextElement.Foreground), ReadColor(attribute.Value)),
        "face" when source.LocalName == FontTag => new XAttribute(nameof(FontFamily), attribute.Value),
        "align" when source.LocalName is ParagraphTag or DivisionTag or SectionTag => new XAttribute(nameof(TextAlignment), Alignment(attribute.Value)),
        _ => throw new NotSupportedException($"HTML attribute '{attribute.Name}' is not supported."),
    };

    /// <summary>Reads supported attributes and rejects executable or unsupported attributes.</summary>
    /// <param name = "source">The HTML element.</param>
    /// <param name = "target">The XAML destination.</param>
    private static void ReadAttributes(IElement source, XElement target)
    {
        foreach (var attribute in source.Attributes)
        {
            if (attribute.Name == StyleAttributeName)
            {
                ReadStyle(attribute.Value, target);
                continue;
            }

            if (IsPassiveAttribute(source, attribute))
            {
                continue;
            }

            var converted = ReadAttribute(source, attribute);
            target.SetAttributeValue(converted.Name, converted.Value);
        }
    }

    /// <summary>Reads a paragraph or nested section.</summary>
    /// <param name = "element">The HTML block.</param>
    /// <param name = "depth">The nesting depth.</param>
    /// <returns>The XAML block.</returns>
    private static XElement ReadBlock(IElement element, int depth)
    {
        var paragraph = element.LocalName == ParagraphTag;
        var block = Xaml(paragraph ? nameof(Paragraph) : nameof(Section));
        ReadAttributes(element, block);
        if (paragraph)
        {
            ReadInlines(element, block, depth + 1);
        }
        else
        {
            ReadBlocks(element, block, depth + 1);
        }

        return block;
    }

    /// <summary>Groups adjacent inline content into paragraphs.</summary>
    /// <param name = "source">The HTML parent.</param>
    /// <param name = "target">The XAML section.</param>
    /// <param name = "depth">The nesting depth.</param>
    private static void ReadBlocks(INode source, XElement target, int depth)
    {
        ParagraphBoundary(depth);
        XElement? paragraph = null;
        foreach (var child in source.ChildNodes)
        {
            if (TryReadBlockElement(child, target, depth))
            {
                paragraph = null;
                continue;
            }

            if (child is IComment || (paragraph is null && IsIgnorable(child)))
            {
                continue;
            }

            if (paragraph is null)
            {
                paragraph = Xaml(nameof(Paragraph));
                target.Add(paragraph);
            }

            ReadInline(child, paragraph, depth + 1);
        }
    }

    /// <summary>Reads a child that is a paragraph, a division, a section, a table or a list as a block.</summary>
    /// <param name = "child">The HTML child.</param>
    /// <param name = "target">The XAML section that receives the block.</param>
    /// <param name = "depth">The nesting depth.</param>
    /// <returns>Whether the child was a block element.</returns>
    private static bool TryReadBlockElement(INode child, XElement target, int depth)
    {
        if (child is not IElement element)
        {
            return false;
        }

        if (element.LocalName is ParagraphTag or DivisionTag or SectionTag)
        {
            target.Add(ReadBlock(element, depth));
            return true;
        }

        if (!IsStructureTag(element.LocalName))
        {
            return false;
        }

        target.Add(ReadStructure(element, depth));
        return true;
    }

    /// <summary>Copies one supported image dimension.</summary>
    /// <param name = "element">The HTML image.</param>
    /// <param name = "image">The XAML image.</param>
    /// <param name = "attribute">The HTML attribute.</param>
    /// <param name = "property">The XAML property.</param>
    private static void ReadImageDimension(IElement element, XElement image, string attribute, string property)
    {
        if (element.GetAttribute(attribute) is not { } value)
        {
            return;
        }

        image.SetAttributeValue(property, Dimension(value));
    }

    /// <summary>Reads passive image attributes.</summary>
    /// <param name = "element">The HTML image.</param>
    /// <returns>The XAML image.</returns>
    private static XElement ReadImageElement(IElement element)
    {
        var image = Xaml(nameof(Image));
        image.SetAttributeValue(nameof(Image.Source), element.GetAttribute("src") ?? throw new FormatException("An image source is required."));
        ReadImageDimension(element, image, "width", nameof(Image.Width));
        ReadImageDimension(element, image, "height", nameof(Image.Height));
        return image;
    }

    /// <summary>Reads an allowed inline element or text.</summary>
    /// <param name = "source">The source node.</param>
    /// <param name = "target">The XAML destination.</param>
    /// <param name = "depth">The nesting depth.</param>
    private static void ReadInline(INode source, XElement target, int depth)
    {
        ParagraphBoundary(depth);
        if (source is IText text)
        {
            target.Add(new XText(PreservesWhitespace(source) ? text.Data : CollapseWhitespace(text.Data)));
            return;
        }

        if (source is not IElement element)
        {
            return;
        }

        var node = Xaml(InlineName(element.LocalName));
        if (element.LocalName is "s" or "strike")
        {
            node.SetAttributeValue(nameof(TextDecorations), "Strikethrough");
        }

        ReadAttributes(element, node);
        if (element.LocalName == ImageTag)
        {
            node.Add(ReadImageElement(element));
        }
        else
        {
            ReadInlines(element, node, depth + 1);
        }

        target.Add(node);
    }

    /// <summary>Reads inline children.</summary>
    /// <param name = "source">The HTML parent.</param>
    /// <param name = "target">The XAML destination.</param>
    /// <param name = "depth">The nesting depth.</param>
    private static void ReadInlines(INode source, XElement target, int depth)
    {
        foreach (var child in source.ChildNodes)
        {
            ReadInline(child, target, depth);
        }
    }

    /// <summary>Rejects unsupported document head content.</summary>
    /// <param name = "head">The optional document head.</param>
    private static void ValidateHead(IElement? head)
    {
        if (head is null)
        {
            return;
        }

        foreach (var child in head.Children)
        {
            if (child.LocalName != "meta")
            {
                throw new NotSupportedException("HTML stylesheets and head content are not supported.");
            }
        }
    }

    /// <summary>Creates a presentation element.</summary>
    /// <param name = "name">The element name.</param>
    /// <returns>The element.</returns>
    private static XElement Xaml(string name) => new(XName.Get(name, RichXamlCodec.PresentationNamespace));
}
