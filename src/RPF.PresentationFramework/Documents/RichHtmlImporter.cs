// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace System.Windows.Documents;

/// <summary>Maps pasted HTML to flow content, ignoring unsupported markup.</summary>
internal sealed partial class RichHtmlImporter
{
    /// <summary>The deepest HTML nesting that is converted structurally; deeper content becomes plain text.</summary>
    private const int MaximumDepth = 96;

    /// <summary>The preformatted text tag.</summary>
    private const string PreTag = "pre";

    /// <summary>The font size of a first level heading.</summary>
    private const double Heading1Size = 32D;

    /// <summary>The font size of a second level heading.</summary>
    private const double Heading2Size = 24D;

    /// <summary>The font size of a third level heading.</summary>
    private const double Heading3Size = 19D;

    /// <summary>The font size of a fourth level heading.</summary>
    private const double Heading4Size = 16D;

    /// <summary>The font size of a fifth level heading.</summary>
    private const double Heading5Size = 13D;

    /// <summary>The font size of a sixth level heading.</summary>
    private const double Heading6Size = 11D;

    /// <summary>The monospace family used for preformatted text and code.</summary>
    private const string MonospaceFamily = "Consolas";

    /// <summary>The table tag.</summary>
    private const string TableTag = "table";

    /// <summary>The horizontal rule tag.</summary>
    private const string RuleTag = "hr";

    /// <summary>The block quotation tag.</summary>
    private const string QuoteTag = "blockquote";

    /// <summary>The list elements.</summary>
    private static readonly HashSet<string> ListTags = [with(comparer: StringComparer.Ordinal), "ul", "ol", "menu", "dir"];

    /// <summary>The elements that convert to one paragraph.</summary>
    private static readonly HashSet<string> ParagraphTags =
    [
        with(comparer: StringComparer.Ordinal),
        "p",
        PreTag,
        "h1",
        "h2",
        "h3",
        "h4",
        "h5",
        "h6",
        "caption",
        "legend",
        "summary",
        "dt",
    ];

    /// <summary>The paragraph elements that are bold.</summary>
    private static readonly HashSet<string> BoldBlockTags = [with(comparer: StringComparer.Ordinal), "legend", "summary", "dt"];

    /// <summary>Elements whose content never renders.</summary>
    private static readonly HashSet<string> IgnoredTags =
    [
        with(comparer: StringComparer.Ordinal),
        "script",
        "style",
        "head",
        "title",
        "meta",
        "link",
        "template",
        "noscript",
        "svg",
        "math",
        "iframe",
        "object",
        "embed",
        "canvas",
        "video",
        "audio",
        "select",
        "option",
        "datalist",
        "textarea",
        "input",
        "button",
        "map",
        "area",
        "base",
        "applet",
        "frame",
        "frameset",
        "param",
        "source",
        "track",
    ];

    /// <summary>Elements that start a new block.</summary>
    private static readonly HashSet<string> BlockTags =
    [
        with(comparer: StringComparer.Ordinal),
        ..ParagraphTags,
        ..ListTags,
        TableTag,
        RuleTag,
        QuoteTag,
        "div",
        "section",
        "article",
        "aside",
        "header",
        "footer",
        "main",
        "nav",
        "address",
        "figure",
        "figcaption",
        "form",
        "fieldset",
        "details",
        "center",
        "dl",
        "dd",
        "li",
        "tr",
        "body",
        "html",
        "hgroup",
        "search",
    ];

    /// <summary>Whether the last block of the root came from loose inline content, so that it joins the paragraph it is pasted into.</summary>
    private bool _endsInline;

    /// <summary>Converts an HTML fragment or document directly into flow content.</summary>
    /// <param name="html">The HTML text.</param>
    /// <returns>The converted document.</returns>
    internal static FlowDocument Import(string html)
    {
        using var parsed = new HtmlParser().ParseDocument(html);
        var importer = new RichHtmlImporter();
        var document = new FlowDocument();
        if (parsed.Body is { } body)
        {
            _ = RichHtmlStyle.Apply(body, document, true);
            var alignment = document.ReadLocalValue(Block.TextAlignmentProperty) is TextAlignment rootAlignment ? rootAlignment : (TextAlignment?)null;
            if (alignment is not null)
            {
                document.ClearValue(Block.TextAlignmentProperty);
            }

            importer.ReadBlocks(body, document.Blocks, 0, RichHtmlStyle.PreservesWhitespace(body));
            ApplyBlockAlignment(document, alignment, false);
            if (importer._endsInline)
            {
                document.FragmentLength = Math.Max(0, document.PlainText.Length - "\r\n".Length);
            }
        }

        return document;
    }

    /// <summary>Applies explicit ancestor alignment to blocks outside a list item.</summary>
    /// <param name="element">The element being visited.</param>
    /// <param name="alignment">The nearest explicit ancestor alignment.</param>
    /// <param name="inListItem">Whether a list item supplies its own alignment behavior.</param>
    private static void ApplyBlockAlignment(TextElement element, TextAlignment? alignment, bool inListItem)
    {
        if (element is Inline)
        {
            return;
        }

        var property = element is TableCell ? TableCell.TextAlignmentProperty : Block.TextAlignmentProperty;
        if (element.ReadLocalValue(property) is TextAlignment local)
        {
            alignment = local;
        }
        else if (!inListItem && element is Block block && alignment is { } inherited)
        {
            block.TextAlignment = inherited;
        }

        inListItem |= element is ListItem;
        foreach (var child in element.Children)
        {
            ApplyBlockAlignment(child, alignment, inListItem);
        }
    }

    /// <summary>Tests whether an element starts a block.</summary>
    /// <param name="element">The HTML element.</param>
    /// <returns>Whether the element is block level.</returns>
    private static bool IsBlock(IElement element) => BlockTags.Contains(element.LocalName);

    /// <summary>Tests whether a node is skipped completely.</summary>
    /// <param name="node">The HTML node.</param>
    /// <returns>Whether the node is a comment, an ignored element or a hidden element.</returns>
    private static bool IsSkipped(INode node) =>
        node is IComment or IProcessingInstruction || (node is IElement element && (IgnoredTags.Contains(element.LocalName) || RichHtmlStyle.IsHidden(element)));

    /// <summary>Gets the heading font size of a heading tag.</summary>
    /// <param name="tag">The tag name.</param>
    /// <returns>The size in pixels, or zero when the tag is no heading.</returns>
    private static double HeadingSize(string tag) => tag switch
    {
        "h1" => Heading1Size,
        "h2" => Heading2Size,
        "h3" => Heading3Size,
        "h4" => Heading4Size,
        "h5" => Heading5Size,
        "h6" => Heading6Size,
        _ => 0D,
    };

    /// <summary>Collects the text below a node in document order without recursion, so that hostile nesting cannot exhaust the stack.</summary>
    /// <param name="root">The HTML node.</param>
    /// <returns>The text.</returns>
    private static string PlainText(INode root)
    {
        var text = new System.Text.StringBuilder();
        var pending = new Stack<INode>();
        pending.Push(root);
        while (pending.Count != 0)
        {
            var node = pending.Pop();
            if (node is IText characters)
            {
                _ = text.Append(characters.Data);
                continue;
            }

            if (node is IComment or IProcessingInstruction || (node is IElement element && IgnoredTags.Contains(element.LocalName)))
            {
                continue;
            }

            for (var index = node.ChildNodes.Length - 1; index >= 0; index--)
            {
                pending.Push(node.ChildNodes[index]);
            }
        }

        return text.ToString();
    }

    /// <summary>Adds the text of an element that is nested too deeply to convert structurally.</summary>
    /// <param name="element">The HTML element.</param>
    /// <param name="target">The destination blocks.</param>
    private static void AddFlattened(IElement element, BlockCollection target)
    {
        var text = RichHtmlStyle.XmlSafe(PlainText(element));
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        target.Add(new Paragraph(new Run(text)));
    }

    /// <summary>Appends an implicit paragraph once all its inline children have been built.</summary>
    /// <param name="target">The destination blocks.</param>
    /// <param name="paragraph">The pending paragraph, if any.</param>
    private static void CompleteParagraph(BlockCollection target, Paragraph? paragraph)
    {
        if (paragraph is not null)
        {
            target.Add(paragraph);
        }
    }

    /// <summary>Groups adjacent inline content into paragraphs and converts block elements.</summary>
    /// <param name="source">The HTML parent.</param>
    /// <param name="target">The destination blocks.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadBlocks(INode source, BlockCollection target, int depth, bool preserve)
    {
        Paragraph? paragraph = null;
        foreach (var child in source.ChildNodes)
        {
            if (IsSkipped(child))
            {
                continue;
            }

            if (child is IElement element && IsBlock(element))
            {
                CompleteParagraph(target, paragraph);
                paragraph = null;
                ReadBlockElement(element, target, depth, preserve);
                _endsInline = false;
                continue;
            }

            if (paragraph is null && !preserve && IsBlankText(child))
            {
                continue;
            }

            if (paragraph is null)
            {
                paragraph = new();
                _endsInline = true;
            }

            ReadInline(child, paragraph.Inlines, depth + 1, preserve);
        }

        CompleteParagraph(target, paragraph);
    }

    /// <summary>Converts one block level element.</summary>
    /// <param name="element">The HTML element.</param>
    /// <param name="target">The destination blocks.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadBlockElement(IElement element, BlockCollection target, int depth, bool preserve)
    {
        if (depth >= MaximumDepth)
        {
            AddFlattened(element, target);
            return;
        }

        var tag = element.LocalName;
        preserve |= tag == PreTag || RichHtmlStyle.PreservesWhitespace(element);
        if (ListTags.Contains(tag))
        {
            ReadList(element, target, depth, preserve);
        }
        else if (tag == TableTag)
        {
            ReadTable(element, target, depth, preserve);
        }
        else if (tag == RuleTag)
        {
            target.Add(new Paragraph());
        }
        else if (ParagraphTags.Contains(tag))
        {
            ReadParagraph(element, target, depth, preserve);
        }
        else
        {
            ReadContainer(element, target, depth, preserve);
        }
    }

    /// <summary>Converts a paragraph, heading or preformatted block.</summary>
    /// <param name="element">The HTML element.</param>
    /// <param name="target">The destination blocks.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadParagraph(IElement element, BlockCollection target, int depth, bool preserve)
    {
        var paragraph = new Paragraph();
        var size = HeadingSize(element.LocalName);
        if (size > 0)
        {
            paragraph.FontSize = size;
        }

        if (size > 0 || BoldBlockTags.Contains(element.LocalName))
        {
            paragraph.FontWeight = FontWeights.Bold;
        }

        if (element.LocalName == PreTag)
        {
            paragraph.FontFamily = new(MonospaceFamily);
        }

        _ = RichHtmlStyle.Apply(element, paragraph, true);
        ReadInlines(element, paragraph.Inlines, depth + 1, preserve);
        target.Add(paragraph);
    }

    /// <summary>Converts a generic container; a container without formatting adds no section of its own.</summary>
    /// <param name="element">The HTML element.</param>
    /// <param name="target">The destination blocks.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadContainer(IElement element, BlockCollection target, int depth, bool preserve)
    {
        var section = new Section();
        var styled = RichHtmlStyle.Apply(element, section, true);
        if (element.LocalName is QuoteTag or "dd" || styled)
        {
            ReadBlocks(element, section.Blocks, depth + 1, preserve);
            target.Add(section);
            return;
        }

        ReadBlocks(element, target, depth + 1, preserve);
    }
}
