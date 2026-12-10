// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Linq;

namespace System.Windows.Documents;

/// <summary>Reads a whitelist of flow document elements without instantiating XAML types.</summary>
internal static partial class RichXamlCodec
{
    /// <summary>The WPF presentation namespace.</summary>
    internal const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The bounded input size.</summary>
    internal const int MaximumBytes = 33_554_432;

    /// <summary>The two characters in a paragraph separator.</summary>
    private const int ParagraphSeparatorLength = 2;

    /// <summary>The maximum nesting accepted by the passive parser.</summary>
    private const int MaximumDepth = 128;

    /// <summary>The last numbered native stylistic set.</summary>
    private const int MaximumStylisticSet = 20;

    /// <summary>The native attribute prefix for numbered stylistic sets.</summary>
    private const string StylisticSetPrefix = "Typography.StylisticSet";

    /// <summary>The native typography flags enabled by default.</summary>
    private static readonly HashSet<string> EnabledTypography =
    [
        with(comparer: StringComparer.Ordinal),
        "Typography.StandardLigatures",
        "Typography.ContextualLigatures",
        "Typography.ContextualAlternates",
        "Typography.Kerning",
    ];

    /// <summary>The native typography flags disabled by default.</summary>
    private static readonly HashSet<string> DisabledTypography =
    [
        with(comparer: StringComparer.Ordinal),
        "Typography.DiscretionaryLigatures",
        "Typography.HistoricalLigatures",
        "Typography.HistoricalForms",
        "Typography.CapitalSpacing",
        "Typography.CaseSensitiveForms",
        "Typography.SlashedZero",
        "Typography.MathematicalGreek",
        "Typography.EastAsianExpertForms",
    ];

    /// <summary>The native typography counters whose default value is zero.</summary>
    private static readonly HashSet<string> NumericTypography =
    [
        with(comparer: StringComparer.Ordinal),
        "Typography.AnnotationAlternates",
        "Typography.StandardSwashes",
        "Typography.ContextualSwashes",
        "Typography.StylisticAlternates",
    ];

    /// <summary>The native typography modes whose default value is Normal.</summary>
    private static readonly HashSet<string> NormalTypography =
    [
        with(comparer: StringComparer.Ordinal),
        "Typography.Fraction",
        "Typography.Variants",
        "Typography.Capitals",
        "Typography.NumeralStyle",
        "Typography.NumeralAlignment",
        "Typography.EastAsianWidths",
        "Typography.EastAsianLanguage",
    ];

    /// <summary>The native defaults for formatting effects absent from the document model.</summary>
    private static readonly Dictionary<string, string> UnsupportedFormattingDefaults = new(StringComparer.Ordinal)
    {
        ["FontStretch"] = "Normal",
        ["LineHeight"] = "Auto",
        ["IsHyphenationEnabled"] = "False",
        ["FlowDirection"] = "LeftToRight",
        ["NumberSubstitution.CultureSource"] = "Text",
        ["NumberSubstitution.Substitution"] = "AsCulture",
    };

    /// <summary>Parses a flow fragment with external resolution disabled.</summary>
    /// <param name = "text">The presentation XAML.</param>
    /// <param name = "imageReader">The optional package image reader.</param>
    /// <returns>The parsed document.</returns>
    internal static FlowDocument Read(string text, Func<string, BitmapSource>? imageReader = null)
    {
        using var input = new StringReader(text);
        using var reader = XmlReader.Create(input, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaximumBytes,
            MaxCharactersFromEntities = 0,
        });
        return ReadTree(XElement.Load(reader, LoadOptions.PreserveWhitespace), imageReader);
    }

    /// <summary>Materializes an already parsed flow fragment.</summary>
    /// <param name="root">The presentation element tree.</param>
    /// <param name="imageReader">The optional image reader.</param>
    /// <returns>The parsed document.</returns>
    internal static FlowDocument ReadTree(XElement root, Func<string, BitmapSource>? imageReader = null)
    {
        CheckElement(root, 0);
        var document = new FlowDocument();
        if (root.Name.LocalName is nameof(Span) or nameof(Run) or nameof(Bold) or nameof(Italic) or nameof(Underline) or nameof(Hyperlink))
        {
            document.Blocks.Add(new Paragraph(ReadInline(root, imageReader, 0)));
            document.FragmentLength = document.PlainText.Length - ParagraphSeparatorLength;
        }
        else
        {
            ReadRootBlocks(root, document, imageReader);
        }

        if (root.Attribute("HasTrailingParagraphBreakOnPaste")is { } trailing)
        {
            document.FragmentLength = Math.Max(0, document.PlainText.Length - (XmlConvert.ToBoolean(trailing.Value.ToLowerInvariant()) ? 0 : ParagraphSeparatorLength));
        }

        return document;
    }

    /// <summary>Validates passive navigation destinations.</summary>
    /// <param name = "value">The URI text.</param>
    /// <returns>The validated URI.</returns>
    internal static Uri ReadNavigationUri(string value)
    {
        if (ContainsInvalidUriCharacter(value) || !Uri.TryCreate(value, UriKind.RelativeOrAbsolute, out var uri) || (uri.IsAbsoluteUri && uri.Scheme is not ("http" or "https" or "mailto")))
        {
            throw new FormatException("Only relative, HTTP, HTTPS, and mailto navigation destinations are supported.");
        }

        return uri;
    }

    /// <summary>Serializes a flow fragment.</summary>
    /// <param name = "document">The fragment.</param>
    /// <param name = "imageWriter">The optional package image writer.</param>
    /// <param name = "preserveTextElements">Whether custom text element types are written under their own name instead of their closest standard base type.</param>
    /// <returns>The presentation XAML.</returns>
    internal static string Write(FlowDocument document, Func<BitmapSource, string>? imageWriter = null, bool preserveTextElements = false) =>
        WriteTree(document, imageWriter, preserveTextElements).ToString(SaveOptions.DisableFormatting);

    /// <summary>Builds the tree for a flow fragment without serializing it.</summary>
    /// <param name="document">The fragment.</param>
    /// <param name="imageWriter">The optional image writer.</param>
    /// <param name="preserveTextElements">Whether to preserve custom element names.</param>
    /// <returns>The presentation element tree.</returns>
    internal static XElement WriteTree(FlowDocument document, Func<BitmapSource, string>? imageWriter = null, bool preserveTextElements = false)
    {
        var inlineFragment = document.Blocks.Count == 1 && document.Blocks[0] is Paragraph && document.FragmentLength < document.PlainText.Length;
        var root = new XElement(XName.Get(inlineFragment ? nameof(Span) : nameof(Section), PresentationNamespace), new XAttribute(XNamespace.Xml + "space", "preserve"));
        if (!inlineFragment && document.FragmentLength < document.PlainText.Length)
        {
            root.SetAttributeValue("HasTrailingParagraphBreakOnPaste", false);
        }

        WriteFormatting(root, document);
        WriteRootChildren(root, document, inlineFragment, imageWriter, preserveTextElements);
        return root;
    }

    /// <summary>Writes the blocks of a fragment, or the inlines of its only paragraph when the fragment is part of a paragraph, under the root.</summary>
    /// <param name="root">The root element.</param>
    /// <param name="document">The fragment.</param>
    /// <param name="inlineFragment">Whether the fragment is part of a paragraph.</param>
    /// <param name="imageWriter">The optional image writer.</param>
    /// <param name="preserveTextElements">Whether to preserve custom element names.</param>
    private static void WriteRootChildren(XElement root, FlowDocument document, bool inlineFragment, Func<BitmapSource, string>? imageWriter, bool preserveTextElements)
    {
        foreach (var block in document.Blocks)
        {
            if (inlineFragment && block is Paragraph paragraph)
            {
                foreach (var inline in paragraph.Inlines)
                {
                    root.Add(WriteElement(inline, imageWriter, preserveTextElements));
                }
            }
            else if (IsWritable(block, imageWriter))
            {
                root.Add(WriteElement(block, imageWriter, preserveTextElements));
            }
        }
    }

    /// <summary>Rejects foreign namespaces and excessive nesting.</summary>
    /// <param name = "node">The element.</param>
    /// <param name = "depth">The nesting depth.</param>
    private static void CheckElement(XElement node, int depth)
    {
        if (node.Name.NamespaceName != PresentationNamespace || depth > MaximumDepth)
        {
            throw new FormatException("The XAML namespace or nesting depth is invalid.");
        }

        foreach (var attribute in node.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration && attribute.Name.NamespaceName.Length != 0 && attribute.Name.Namespace != XNamespace.Xml)
            {
                throw new NotSupportedException("XAML directives and attached properties are not supported.");
            }

            ValidateUnsupportedFormatting(attribute);
        }
    }

    /// <summary>Formats a color without culture dependence.</summary>
    /// <param name = "color">The color.</param>
    /// <returns>The ARGB hexadecimal value.</returns>
    private static string ColorText(Color color) => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    /// <summary>Checks for whitespace or control characters in a navigation URI.</summary>
    /// <param name = "value">The URI text.</param>
    /// <returns>Whether a forbidden character occurs.</returns>
    private static bool ContainsInvalidUriCharacter(string value)
    {
        foreach (var character in value)
        {
            if (char.IsControl(character) || char.IsWhiteSpace(character))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the nearest inherited formatting attribute.</summary>
    /// <param name = "node">The starting element.</param>
    /// <param name = "name">The attribute name.</param>
    /// <returns>The nearest attribute, or null.</returns>
    private static XAttribute? FindInheritedAttribute(XElement node, string name)
    {
        for (XElement? current = node; current is not null; current = current.Parent)
        {
            if (current.Attribute(name)is { } attribute)
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>Reads a whitelisted block.</summary>
    /// <param name = "node">The XML element.</param>
    /// <param name = "imageReader">The image reader.</param>
    /// <param name = "depth">The nesting depth.</param>
    /// <returns>The content block.</returns>
    private static Block ReadBlock(XElement node, Func<string, BitmapSource>? imageReader, int depth)
    {
        CheckElement(node, depth);
        Block block;
        if (node.Name.LocalName == nameof(Paragraph))
        {
            var paragraph = new Paragraph();
            ReadInlines(node, paragraph.Inlines, imageReader, depth + 1);
            block = paragraph;
        }
        else if (node.Name.LocalName == nameof(Section))
        {
            var section = new Section();
            foreach (var child in node.Elements())
            {
                section.Blocks.Add(ReadBlock(child, imageReader, depth + 1));
            }

            block = section;
        }
        else if (node.Name.LocalName == nameof(List))
        {
            block = ReadList(node, imageReader, depth);
        }
        else if (node.Name.LocalName == nameof(Table))
        {
            block = ReadTable(node, imageReader, depth);
        }
        else if (node.Name.LocalName == nameof(BlockUIContainer))
        {
            block = new BlockUIContainer(ReadImageChild(node, imageReader));
        }
        else
        {
            throw new NotSupportedException($"XAML block '{node.Name.LocalName}' is not supported.");
        }

        ReadFormatting(node, block);
        var alignment = node.Attribute(nameof(TextAlignment));
        if (alignment is null && !IsXmlInsideListItem(node))
        {
            alignment = FindInheritedAttribute(node, nameof(TextAlignment));
        }

        if (alignment is not null)
        {
            block.TextAlignment = Enum.Parse<TextAlignment>(alignment.Value, true);
        }

        return block;
    }

    /// <summary>Reads a list and its recursively nested item blocks.</summary>
    /// <param name="node">The list element.</param>
    /// <param name="imageReader">The optional package image reader.</param>
    /// <param name="depth">The current nesting depth.</param>
    /// <returns>The parsed list.</returns>
    private static List ReadList(XElement node, Func<string, BitmapSource>? imageReader, int depth)
    {
        var list = new List();
        if (node.Attribute(nameof(List.MarkerStyle)) is { } style)
        {
            list.MarkerStyle = Enum.Parse<TextMarkerStyle>(style.Value, true);
        }

        if (node.Attribute(nameof(List.MarkerOffset)) is { } offset)
        {
            list.MarkerOffset = offset.Value.Equals("Auto", StringComparison.OrdinalIgnoreCase)
                ? double.NaN
                : double.Parse(offset.Value, CultureInfo.InvariantCulture);
        }

        if (node.Attribute(nameof(List.StartIndex)) is { } start)
        {
            list.StartIndex = int.Parse(start.Value, CultureInfo.InvariantCulture);
        }

        ReadBoxProperties(node, list, Block.PaddingProperty, Block.MarginProperty);
        var itemDepth = depth + 1;
        foreach (var child in node.Elements())
        {
            CheckElement(child, itemDepth);
            if (child.Name.LocalName != nameof(ListItem))
            {
                throw new NotSupportedException($"XAML list child '{child.Name.LocalName}' is not supported.");
            }

            list.ListItems.Add(ReadListItem(child, imageReader, itemDepth));
        }

        return list;
    }

    /// <summary>Reads a list item and the blocks it holds.</summary>
    /// <param name="node">The list item element.</param>
    /// <param name="imageReader">The optional package image reader.</param>
    /// <param name="itemDepth">The nesting depth of the item.</param>
    /// <returns>The parsed list item.</returns>
    private static ListItem ReadListItem(XElement node, Func<string, BitmapSource>? imageReader, int itemDepth)
    {
        var item = new ListItem();
        ReadFormatting(node, item);
        if (node.Attribute(nameof(TextAlignment)) is { } alignment)
        {
            item.TextAlignment = Enum.Parse<TextAlignment>(alignment.Value, true);
        }

        ReadBoxProperties(node, item, ListItem.PaddingProperty, ListItem.MarginProperty);
        foreach (var block in node.Elements())
        {
            item.Blocks.Add(ReadBlock(block, imageReader, itemDepth + 1));
        }

        return item;
    }

    /// <summary>Reads the padding and the margin that an element sets on itself.</summary>
    /// <param name="node">The XML source.</param>
    /// <param name="element">The element.</param>
    /// <param name="padding">The padding property of the element.</param>
    /// <param name="margin">The margin property of the element.</param>
    private static void ReadBoxProperties(XElement node, DependencyObject element, DependencyProperty padding, DependencyProperty margin)
    {
        if (node.Attribute(nameof(Block.Padding)) is { } paddingValue)
        {
            element.SetValue(padding, (Thickness)new ThicknessConverter().ConvertFromInvariantString(paddingValue.Value)!);
        }

        if (node.Attribute(nameof(Block.Margin)) is { } marginValue)
        {
            element.SetValue(margin, (Thickness)new ThicknessConverter().ConvertFromInvariantString(marginValue.Value)!);
        }
    }

    /// <summary>Checks whether an XML block belongs to a list item.</summary>
    /// <param name="node">The block node.</param>
    /// <returns>Whether a list item occurs among its ancestors.</returns>
    private static bool IsXmlInsideListItem(XElement node)
    {
        for (var parent = node.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent.Name.LocalName == nameof(ListItem))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads supported solid foreground and background colors.</summary>
    /// <param name = "node">The formatting source.</param>
    /// <param name = "element">The destination.</param>
    private static void ReadBrushes(XElement node, TextElement element)
    {
        if (node.Attribute("Foreground")is { } foreground)
        {
            element.Foreground = new SolidColorBrush(Color.Parse(foreground.Value));
        }

        if (node.Attribute("Background") is not { } background)
        {
            return;
        }

        element.Background = new SolidColorBrush(Color.Parse(background.Value));
    }

    /// <summary>Reads comma-separated text decoration locations.</summary>
    /// <param name = "node">The formatting source.</param>
    /// <param name = "element">The destination.</param>
    private static void ReadDecorations(XElement node, TextElement element)
    {
        if (node.Attribute(nameof(TextDecorations))is not { } decorationText)
        {
            return;
        }

        var decorations = new TextDecorationCollection();
        foreach (var location in decorationText.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            decorations.Add(new TextDecoration { Location = Enum.Parse<TextDecorationLocation>(location, true) });
        }

        element.SetValue(TextElement.TextDecorationsProperty, decorations);
    }

    /// <summary>Reads font weight and style independently of other formatting.</summary>
    /// <param name = "node">The formatting source.</param>
    /// <param name = "element">The destination.</param>
    private static void ReadFontFace(XElement node, TextElement element)
    {
        if (node.Attribute(nameof(FontWeight))is { } weight)
        {
            element.FontWeight = (FontWeight)new FontWeightConverter().ConvertFromInvariantString(weight.Value)!;
        }

        if (node.Attribute(nameof(FontStyle)) is not { } style)
        {
            return;
        }

        element.FontStyle = style.Value switch
        {
            "Normal" => FontStyles.Normal,
            nameof(Italic) => FontStyles.Italic,
            "Oblique" => FontStyles.Oblique,
            _ => throw new FormatException("The font style is invalid."),
        };
    }

    /// <summary>Reads supported character formatting attributes.</summary>
    /// <param name = "node">The XML source.</param>
    /// <param name = "element">The destination.</param>
    private static void ReadFormatting(XElement node, TextElement element)
    {
        if (node.Attribute(nameof(FontFamily))is { } family)
        {
            element.FontFamily = new(family.Value);
        }

        if (node.Attribute("FontSize")is { } size)
        {
            element.FontSize = double.Parse(size.Value, CultureInfo.InvariantCulture);
        }

        ReadFontFace(node, element);
        ReadBrushes(node, element);
        ReadDecorations(node, element);
    }

    /// <summary>Reads an embedded package image.</summary>
    /// <param name = "node">The inline container.</param>
    /// <param name = "imageReader">The image reader.</param>
    /// <returns>The image container.</returns>
    private static InlineUIContainer ReadImage(XElement node, Func<string, BitmapSource>? imageReader) => new(ReadImageChild(node, imageReader));

    /// <summary>Reads the packaged image that an inline or block container holds.</summary>
    /// <param name = "node">The container element.</param>
    /// <param name = "imageReader">The image reader.</param>
    /// <returns>The image.</returns>
    private static Image ReadImageChild(XElement node, Func<string, BitmapSource>? imageReader)
    {
        if (!node.HasElements)
        {
            return new();
        }

        var child = SingleChild(node);
        CheckElement(child, 0);
        var source = ReadImageSource(child);
        if (child.Name.LocalName != nameof(Image) || imageReader is null || source is null)
        {
            throw new NotSupportedException("Only packaged bitmap images are supported in containers.");
        }

        Image image = new()
        {
            Source = imageReader(source),
        };
        if (child.Attribute("Width")is { } width)
        {
            image.Width = double.Parse(width.Value, CultureInfo.InvariantCulture);
        }

        if (child.Attribute("Height")is { } height)
        {
            image.Height = double.Parse(height.Value, CultureInfo.InvariantCulture);
        }

        return image;
    }

    /// <summary>Reads a bitmap source URI without creating XAML objects.</summary>
    /// <param name = "image">The image element.</param>
    /// <returns>The source URI, or null when no supported source exists.</returns>
    private static string? ReadImageSource(XElement image)
    {
        if (image.Attribute("Source")is { } source)
        {
            return source.Value;
        }

        if (image.Element(XName.Get("Image.Source", PresentationNamespace))is not { } imageSource)
        {
            return null;
        }

        CheckElement(imageSource, 0);
        var bitmap = SingleChild(imageSource);
        CheckElement(bitmap, 0);
        return bitmap.Name.LocalName == nameof(BitmapImage) ? bitmap.Attribute("UriSource")?.Value : null;
    }

    /// <summary>Reads a whitelisted inline.</summary>
    /// <param name = "node">The XML element.</param>
    /// <param name = "imageReader">The image reader.</param>
    /// <param name = "depth">The nesting depth.</param>
    /// <returns>The inline content.</returns>
    private static Inline ReadInline(XElement node, Func<string, BitmapSource>? imageReader, int depth)
    {
        CheckElement(node, depth);
        Inline inline = node.Name.LocalName switch
        {
            nameof(Run) => new Run(node.Attribute("Text")?.Value ?? node.Value),
            nameof(LineBreak) => new LineBreak(),
            nameof(Span) => new Span(),
            nameof(Bold) => new Bold(),
            nameof(Italic) => new Italic(),
            nameof(Underline) => new Underline(),
            nameof(Hyperlink) => new Hyperlink(),
            nameof(InlineUIContainer) => ReadImage(node, imageReader),
            nameof(Figure) => new Figure(),
            nameof(Floater) => new Floater(),
            _ => throw new NotSupportedException($"XAML inline '{node.Name.LocalName}' is not supported."),
        };

        // As the XAML parser of WPF does, the codec initializes the element, which takes its theme style, before it reads the values the markup sets.
        inline.CompleteInitialization();
        ReadFormatting(node, inline);
        if (node.Attribute(nameof(Inline.BaselineAlignment)) is { } baseline && Enum.TryParse<BaselineAlignment>(baseline.Value, true, out var alignment))
        {
            inline.BaselineAlignment = alignment;
        }

        ReadContent(node, inline, imageReader, depth);

        if (inline is Hyperlink link)
        {
            if (node.Attribute("NavigateUri")is { } uri)
            {
                link.NavigateUri = ReadNavigationUri(uri.Value);
            }

            if (node.Attribute("TargetName") is { } target)
            {
                link.TargetName = target.Value;
            }
        }

        return inline;
    }

    /// <summary>Reads the content of a span, which is inlines, or of a floater or figure, which is blocks.</summary>
    /// <param name = "node">The XML element.</param>
    /// <param name = "inline">The inline that receives the content.</param>
    /// <param name = "imageReader">The image reader.</param>
    /// <param name = "depth">The nesting depth.</param>
    private static void ReadContent(XElement node, Inline inline, Func<string, BitmapSource>? imageReader, int depth)
    {
        if (inline is Span span)
        {
            ReadInlines(node, span.Inlines, imageReader, depth + 1);
        }
        else if (inline is AnchoredBlock anchored)
        {
            foreach (var child in node.Elements())
            {
                anchored.Blocks.Add(ReadBlock(child, imageReader, depth + 1));
            }
        }
    }

    /// <summary>Reads the inline children.</summary>
    /// <param name = "node">The owner element.</param>
    /// <param name = "inlines">The destination collection.</param>
    /// <param name = "imageReader">The image reader.</param>
    /// <param name = "depth">The nesting depth.</param>
    private static void ReadInlines(XElement node, InlineCollection inlines, Func<string, BitmapSource>? imageReader, int depth)
    {
        foreach (var child in node.Nodes())
        {
            if (child is XText text)
            {
                inlines.Add(new Run(text.Value));
            }
            else if (child is XElement element)
            {
                inlines.Add(ReadInline(element, imageReader, depth));
            }
        }
    }

    /// <summary>Reads block content from a flow root or standalone block.</summary>
    /// <param name = "root">The root element.</param>
    /// <param name = "document">The destination document.</param>
    /// <param name = "imageReader">The package image reader.</param>
    private static void ReadRootBlocks(XElement root, FlowDocument document, Func<string, BitmapSource>? imageReader)
    {
        if (root.Name.LocalName is not (nameof(Section) or nameof(FlowDocument)))
        {
            document.Blocks.Add(ReadBlock(root, imageReader, 0));
            return;
        }

        ReadFormatting(root, document);
        foreach (var child in root.Elements())
        {
            document.Blocks.Add(ReadBlock(child, imageReader, 0));
        }
    }

    /// <summary>Reads the single child required by an image property element.</summary>
    /// <param name = "node">The owner element.</param>
    /// <returns>The sole child.</returns>
    private static XElement SingleChild(XElement node)
    {
        XElement? result = null;
        foreach (var child in node.Elements())
        {
            if (result is not null)
            {
                throw new FormatException("The image property must contain exactly one child.");
            }

            result = child;
        }

        return result ?? throw new FormatException("The image property has no child.");
    }

    /// <summary>Rejects typography effects that the document model cannot represent.</summary>
    /// <param name = "attribute">The native formatting attribute.</param>
    private static void ValidateUnsupportedFormatting(XAttribute attribute)
    {
        var name = attribute.Name.LocalName;
        string? defaultValue;
        if (name.StartsWith("Typography.", StringComparison.Ordinal))
        {
            defaultValue = DefaultTypographyValue(name);
        }
        else if (!UnsupportedFormattingDefaults.TryGetValue(name, out defaultValue))
        {
            return;
        }

        if (string.Equals(attribute.Value, defaultValue, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new NotSupportedException($"Nondefault typography '{name}' is not supported.");
    }

    /// <summary>Finds the known native default for a typography attribute.</summary>
    /// <param name="name">The attribute name.</param>
    /// <returns>The native default value.</returns>
    private static string DefaultTypographyValue(string name)
    {
        if (EnabledTypography.Contains(name))
        {
            return "True";
        }

        if (NumericTypography.Contains(name))
        {
            return "0";
        }

        if (NormalTypography.Contains(name))
        {
            return "Normal";
        }

        return IsDisabledTypography(name)
            ? "False"
            : throw new NotSupportedException($"Typography attribute '{name}' is not supported.");
    }

    /// <summary>Identifies native typography attributes whose default flag is disabled.</summary>
    /// <param name="name">The attribute name.</param>
    /// <returns>Whether the attribute has a known false default.</returns>
    private static bool IsDisabledTypography(string name)
    {
        if (DisabledTypography.Contains(name))
        {
            return true;
        }

        return name.StartsWith(StylisticSetPrefix, StringComparison.Ordinal)
            && int.TryParse(name.AsSpan(StylisticSetPrefix.Length), out var index)
            && index is > 0 and <= MaximumStylisticSet;
    }

    /// <summary>Writes child elements and passive hyperlink destinations.</summary>
    /// <param name = "node">The XML destination.</param>
    /// <param name = "element">The content owner.</param>
    /// <param name = "imageWriter">The package image writer.</param>
    /// <param name = "preserveTextElements">Whether custom element types keep their own name.</param>
    private static void WriteChildren(XElement node, TextElement element, Func<BitmapSource, string>? imageWriter, bool preserveTextElements)
    {
        if (element is Hyperlink link)
        {
            if (link.NavigateUri is { } uri)
            {
                node.SetAttributeValue("NavigateUri", ReadNavigationUri(uri.OriginalString).OriginalString);
            }

            if (link.TargetName is { } target && (target.Length != 0 || link.ReadLocalValue(Hyperlink.TargetNameProperty) != DependencyProperty.UnsetValue))
            {
                node.SetAttributeValue("TargetName", link.TargetName);
            }
        }

        foreach (var child in element.Children)
        {
            if (IsWritable(child, imageWriter))
            {
                node.Add(WriteElement(child, imageWriter, preserveTextElements));
            }
        }
    }

    /// <summary>Checks whether an element has a XAML representation: a block container has one only when it holds a bitmap image that the package can store.</summary>
    /// <param name="element">The element.</param>
    /// <param name="imageWriter">The package image writer, or null when images cannot be written.</param>
    /// <returns>Whether the element is written.</returns>
    private static bool IsWritable(TextElement element, Func<BitmapSource, string>? imageWriter) =>
        element is not BlockUIContainer container || (imageWriter is not null && container.Child is Image { Source: BitmapSource });

    /// <summary>Writes the image of a block or inline container, which keeps no content without a child.</summary>
    /// <param name = "node">The XML element of the container.</param>
    /// <param name = "element">The container.</param>
    /// <param name = "imageWriter">The image writer.</param>
    private static void WriteContainerChild(XElement node, TextElement element, Func<BitmapSource, string>? imageWriter)
    {
        var child = element is InlineUIContainer inline ? inline.Child : ((BlockUIContainer)element).Child;
        if (child is not null || element is BlockUIContainer)
        {
            node.Add(WriteImage(child, imageWriter));
        }
    }

    /// <summary>Serializes a typed element.</summary>
    /// <param name = "element">The content element.</param>
    /// <param name = "imageWriter">The image writer.</param>
    /// <param name = "preserveTextElements">Whether custom element types keep their own name.</param>
    /// <returns>The XML element.</returns>
    private static XElement WriteElement(TextElement element, Func<BitmapSource, string>? imageWriter, bool preserveTextElements)
    {
        if (element is InlineUIContainer { Child: not null } && imageWriter is null)
        {
            return WriteElement(new Run(" "), null, false);
        }

        var name = element switch
        {
            Section => nameof(Section),
            Paragraph => nameof(Paragraph),
            BlockUIContainer => nameof(BlockUIContainer),
            List => nameof(List),
            ListItem => nameof(ListItem),
            Table => nameof(Table),
            TableRowGroup => nameof(TableRowGroup),
            TableRow => nameof(TableRow),
            TableCell => nameof(TableCell),
            Run => nameof(Run),
            LineBreak => nameof(LineBreak),
            Hyperlink => nameof(Hyperlink),
            Bold => nameof(Bold),
            Italic => nameof(Italic),
            Underline => nameof(Underline),
            Span => nameof(Span),
            InlineUIContainer => nameof(InlineUIContainer),
            Figure => nameof(Figure),
            Floater => nameof(Floater),
            _ => throw new NotSupportedException("This document element cannot be serialized."),
        };
        var node = CreateNode(element, name, preserveTextElements);
        WriteFormatting(node, element);
        WriteAlignment(node, element);

        if (element is List list)
        {
            WriteListProperties(node, list);
        }
        else if (element is ListItem listItem)
        {
            WriteListItemProperties(node, listItem);
        }

        WriteTableProperties(node, element);

        if (element is Run run)
        {
            node.Add(new XText(run.PhysicalText));
            if (run.EditingSplitChild is { } child)
            {
                node.Add(WriteElement(child, imageWriter, preserveTextElements));
            }
        }
        else if (element is InlineUIContainer or BlockUIContainer)
        {
            WriteContainerChild(node, element, imageWriter);
        }
        else
        {
            WriteChildren(node, element, imageWriter, preserveTextElements);
        }

        return node;
    }

    /// <summary>Creates the XML element of a text element, naming custom subclasses only when they are preserved.</summary>
    /// <param name="element">The text element.</param>
    /// <param name="standardName">The name of the closest standard element type.</param>
    /// <param name="preserveTextElements">Whether custom element types keep their own name.</param>
    /// <returns>The empty XML element.</returns>
    private static XElement CreateNode(TextElement element, string standardName, bool preserveTextElements)
    {
        var type = element.GetType();
        if (!preserveTextElements || type.Assembly == typeof(TextElement).Assembly)
        {
            return new(XName.Get(standardName, PresentationNamespace));
        }

        var space = type.Namespace ?? "local";
        var declaration = $"clr-namespace:{type.Namespace};assembly={type.Assembly.GetName().Name}";
        var node = new XElement(XName.Get(type.Name, declaration));
        node.SetAttributeValue(XNamespace.Xmlns + space, declaration);
        return node;
    }

    /// <summary>Checks whether a text element belongs to a list item.</summary>
    /// <param name="element">The text element.</param>
    /// <returns>Whether a list item occurs among its ancestors.</returns>
    private static bool IsTextInsideListItem(TextElement element)
    {
        for (var parent = element.Parent; parent is TextElement text; parent = text.Parent)
        {
            if (text is ListItem)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes alignment while retaining list-item inheritance.</summary>
    /// <param name="node">The XML destination.</param>
    /// <param name="element">The formatting source.</param>
    private static void WriteAlignment(XElement node, TextElement element)
    {
        if (element is Block block && (block.HasLocalValue(Block.TextAlignmentProperty) || !IsTextInsideListItem(block)))
        {
            node.SetAttributeValue(nameof(TextAlignment), block.TextAlignment);
        }

        if (element is not ListItem item || !item.HasLocalValue(ListItem.TextAlignmentProperty))
        {
            return;
        }

        node.SetAttributeValue(nameof(TextAlignment), item.TextAlignment);
    }

    /// <summary>Writes explicitly set marker properties of a list.</summary>
    /// <param name="node">The XML destination.</param>
    /// <param name="list">The list being written.</param>
    private static void WriteListProperties(XElement node, List list)
    {
        if (list.HasLocalValue(Block.PaddingProperty))
        {
            node.SetAttributeValue(nameof(Block.Padding), list.Padding.ToString());
        }

        if (list.HasLocalValue(Block.MarginProperty))
        {
            node.SetAttributeValue(nameof(Block.Margin), list.Margin.ToString());
        }

        if (list.HasLocalValue(List.MarkerStyleProperty))
        {
            node.SetAttributeValue(nameof(List.MarkerStyle), list.MarkerStyle);
        }

        if (list.HasLocalValue(List.MarkerOffsetProperty))
        {
            node.SetAttributeValue(nameof(List.MarkerOffset), double.IsNaN(list.MarkerOffset) ? "Auto" : list.MarkerOffset.ToString("R", CultureInfo.InvariantCulture));
        }

        if (!list.HasLocalValue(List.StartIndexProperty))
        {
            return;
        }

        node.SetAttributeValue(nameof(List.StartIndex), list.StartIndex.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Writes the explicitly set margin and padding of a list item.</summary>
    /// <param name="node">The XML destination.</param>
    /// <param name="item">The list item being written.</param>
    private static void WriteListItemProperties(XElement node, ListItem item)
    {
        if (item.HasLocalValue(ListItem.PaddingProperty))
        {
            node.SetAttributeValue(nameof(ListItem.Padding), item.Padding.ToString());
        }

        if (item.HasLocalValue(ListItem.MarginProperty))
        {
            node.SetAttributeValue(nameof(ListItem.Margin), item.Margin.ToString());
        }
    }

    /// <summary>Writes effective character formatting.</summary>
    /// <param name = "node">The XML destination.</param>
    /// <param name = "element">The formatting source.</param>
    private static void WriteFormatting(XElement node, TextElement element)
    {
        node.SetAttributeValue(nameof(FontFamily), element.FontFamily.Source);
        node.SetAttributeValue("FontSize", element.FontSize.ToString(CultureInfo.InvariantCulture));
        node.SetAttributeValue(nameof(FontWeight), element.FontWeight.ToString());
        node.SetAttributeValue(nameof(FontStyle), element.FontStyle.ToString());
        if (element.Foreground is SolidColorBrush foreground)
        {
            node.SetAttributeValue("Foreground", ColorText(foreground.Color));
        }

        if (element.Background is SolidColorBrush background)
        {
            node.SetAttributeValue("Background", ColorText(background.Color));
        }

        if (element.TextDecorations is not { Count: > 0 } decorations)
        {
            return;
        }

        var locations = new List<string>(decorations.Count);
        foreach (var decoration in decorations)
        {
            locations.Add(decoration.Location.ToString());
        }

        node.SetAttributeValue(nameof(TextDecorations), string.Join(',', locations));
    }

    /// <summary>Writes an image of an inline or block container into a package-local bitmap element.</summary>
    /// <param name = "child">The element of the container.</param>
    /// <param name = "imageWriter">The package image writer.</param>
    /// <returns>The serialized image element.</returns>
    private static XElement WriteImage(UIElement? child, Func<BitmapSource, string>? imageWriter)
    {
        if (child is not Image { Source: BitmapSource bitmap } image || imageWriter is null)
        {
            throw new NotSupportedException("Only bitmap images can be packaged.");
        }

        var bitmapNode = new XElement(XName.Get(nameof(BitmapImage), PresentationNamespace), new XAttribute("UriSource", imageWriter(bitmap)), new XAttribute("CacheOption", "OnLoad"));
        var imageNode = new XElement(XName.Get(nameof(Image), PresentationNamespace), new XElement(XName.Get("Image.Source", PresentationNamespace), bitmapNode));
        if (double.IsFinite(image.Width))
        {
            imageNode.SetAttributeValue("Width", image.Width.ToString(CultureInfo.InvariantCulture));
        }

        if (double.IsFinite(image.Height))
        {
            imageNode.SetAttributeValue("Height", image.Height.ToString(CultureInfo.InvariantCulture));
        }

        return imageNode;
    }
}
