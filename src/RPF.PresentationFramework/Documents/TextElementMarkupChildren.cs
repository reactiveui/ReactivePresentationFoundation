// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Places markup children into the content collection that a text element's schema allows.</summary>
internal static class TextElementMarkupChildren
{
    /// <summary>Adds a child element, wrapping a user-interface element in the container the parent accepts.</summary>
    /// <param name="parent">The element receiving the child.</param>
    /// <param name="value">The child supplied by markup.</param>
    internal static void AddChild(TextElement parent, object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is string text)
        {
            AddText(parent, text);
            return;
        }

        if (TryAddInline(parent, value) || TryAddBlock(parent, value) || TryAddStructure(parent, value))
        {
            return;
        }

        throw new ArgumentException($"'{value.GetType().Name}' is not a valid child of '{parent.GetType().Name}'.", nameof(value));
    }

    /// <summary>Adds text, creating the run or paragraph the parent's schema requires.</summary>
    /// <param name="parent">The element receiving the text.</param>
    /// <param name="text">The text supplied by markup.</param>
    internal static void AddText(TextElement parent, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (parent is Run run)
        {
            run.Text += text;
            return;
        }

        if (InlinesOf(parent) is { } inlines)
        {
            inlines.Add(new Run(text));
            return;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (BlocksOf(parent) is not { } blocks)
        {
            throw new InvalidOperationException($"Text content is not allowed on '{parent.GetType().Name}'.");
        }

        blocks.Add(new Paragraph(new Run(text)));
    }

    /// <summary>Gets the inline collection of an element that holds inline content.</summary>
    /// <param name="parent">The element to inspect.</param>
    /// <returns>The inline collection, or <see langword="null"/> when the element holds none.</returns>
    private static InlineCollection? InlinesOf(TextElement parent) => parent switch
    {
        Span span => span.Inlines,
        Paragraph paragraph => paragraph.Inlines,
        _ => null,
    };

    /// <summary>Gets the block collection of an element that holds block content.</summary>
    /// <param name="parent">The element to inspect.</param>
    /// <returns>The block collection, or <see langword="null"/> when the element holds none.</returns>
    private static BlockCollection? BlocksOf(TextElement parent) => parent switch
    {
        Section section => section.Blocks,
        ListItem item => item.Blocks,
        AnchoredBlock anchored => anchored.Blocks,
        TableCell cell => cell.Blocks,
        _ => null,
    };

    /// <summary>Adds inline content to a parent that holds inlines.</summary>
    /// <param name="parent">The element receiving the child.</param>
    /// <param name="value">The child supplied by markup.</param>
    /// <returns><see langword="true"/> when the child was added.</returns>
    private static bool TryAddInline(TextElement parent, object value)
    {
        if (parent is InlineUIContainer container && value is UIElement child)
        {
            container.Child = child;
            return true;
        }

        var inline = value as Inline ?? (value is UIElement element ? new InlineUIContainer(element) : null);
        if (inline is null || InlinesOf(parent) is not { } inlines)
        {
            return false;
        }

        inlines.Add(inline);
        return true;
    }

    /// <summary>Adds block content to a parent that holds blocks.</summary>
    /// <param name="parent">The element receiving the child.</param>
    /// <param name="value">The child supplied by markup.</param>
    /// <returns><see langword="true"/> when the child was added.</returns>
    private static bool TryAddBlock(TextElement parent, object value)
    {
        if (parent is BlockUIContainer container && value is UIElement child)
        {
            container.Child = child;
            return true;
        }

        var block = value as Block ?? (value is UIElement element ? new BlockUIContainer(element) : null);
        if (block is null || BlocksOf(parent) is not { } blocks)
        {
            return false;
        }

        blocks.Add(block);
        return true;
    }

    /// <summary>Adds list and table structure to the parent that owns it.</summary>
    /// <param name="parent">The element receiving the child.</param>
    /// <param name="value">The child supplied by markup.</param>
    /// <returns><see langword="true"/> when the child was added.</returns>
    private static bool TryAddStructure(TextElement parent, object value)
    {
        if (parent is List list && value is ListItem item)
        {
            list.ListItems.Add(item);
            return true;
        }

        if (parent is Table table && value is TableRowGroup tableGroup)
        {
            table.RowGroups.Add(tableGroup);
            return true;
        }

        if (parent is TableRowGroup rowGroup && value is TableRow groupRow)
        {
            rowGroup.Rows.Add(groupRow);
            return true;
        }

        if (parent is not TableRow row || value is not TableCell cell)
        {
            return false;
        }

        row.Cells.Add(cell);
        return true;
    }
}
