// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using RPF.Presentation;

namespace System.Windows.Controls;

/// <content>Draws the boxes of the block tree: backgrounds, borders, list markers and the user interface elements of block containers.</content>
public partial class RichTextBox
{
    /// <summary>The thickness of the stroke of a hollow marker symbol.</summary>
    private const double MarkerStroke = 1;

    /// <summary>Gets the background of an inline: its own or that of the inline elements it is in, but not that of a block, which is drawn with the box of the block.</summary>
    /// <param name="element">The element of a glyph.</param>
    /// <returns>The brush, or null.</returns>
    private static Brush? GetInlineBackground(TextElement element)
    {
        for (var current = element; current is Inline; current = current.DecorationParent)
        {
            if (current.Background is { } background)
            {
                return background;
            }
        }

        return null;
    }

    /// <summary>Collects the boxes of a kind in a tree.</summary>
    /// <param name="box">The root of the tree.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="result">Receives the boxes of the kind.</param>
    private static void CollectBoxes(FlowBlockBox box, FlowBlockKind kind, List<FlowBlockBox> result)
    {
        if (box.Kind == kind)
        {
            result.Add(box);
        }

        foreach (var child in box.Children)
        {
            CollectBoxes(child, kind, result);
        }
    }

    /// <summary>Draws the border of a box.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="box">The box.</param>
    /// <param name="bounds">The border box in view coordinates.</param>
    private static void DrawBlockBorder(DrawingContext drawingContext, FlowBlockBox box, Rect bounds)
    {
        if (box.BorderBrush is not { } brush)
        {
            return;
        }

        var border = box.Border;
        var inner = Math.Max(0, bounds.Height - border.Top - border.Bottom);
        DrawBlockEdge(drawingContext, brush, new(bounds.X, bounds.Y, bounds.Width, border.Top));
        DrawBlockEdge(drawingContext, brush, new(bounds.X, bounds.Bottom - border.Bottom, bounds.Width, border.Bottom));
        DrawBlockEdge(drawingContext, brush, new(bounds.X, bounds.Y + border.Top, border.Left, inner));
        DrawBlockEdge(drawingContext, brush, new(bounds.Right - border.Right, bounds.Y + border.Top, border.Right, inner));
    }

    /// <summary>Draws one edge of a border.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="brush">The brush of the border.</param>
    /// <param name="edge">The area of the edge.</param>
    private static void DrawBlockEdge(DrawingContext drawingContext, Brush brush, Rect edge)
    {
        if (edge.Width <= 0 || edge.Height <= 0)
        {
            return;
        }

        drawingContext.DrawRectangle(brush, null, edge);
    }

    /// <summary>Attaches the user interface elements of the block containers of a block collection to the view.</summary>
    /// <param name="blocks">The blocks.</param>
    /// <param name="current">Receives the elements that the document holds.</param>
    private void AttachBlockContainers(IEnumerable<Block> blocks, List<UIElement> current)
    {
        foreach (var block in blocks)
        {
            AttachBlockContainer(block, current);
        }
    }

    /// <summary>Attaches the user interface elements of a block and of the blocks in it to the view.</summary>
    /// <param name="block">The block.</param>
    /// <param name="current">Receives the elements that the document holds.</param>
    private void AttachBlockContainer(Block block, List<UIElement> current)
    {
        if (block is BlockUIContainer { Child: { } child })
        {
            if (_isPageColumn)
            {
                // A page column holds stand-ins; it takes the elements of the containers in its band when it is measured.
                return;
            }

            current.Add(child);
            if (!_inlineChildren.Contains(child))
            {
                AttachInlineVisual(child);
                _inlineChildren.Add(child);
            }

            return;
        }

        if (block is Section section)
        {
            AttachBlockContainers(section.Blocks, current);
        }
        else if (block is List list)
        {
            foreach (var item in list.ListItems)
            {
                AttachBlockContainers(item.Blocks, current);
            }
        }
        else if (block is Table table)
        {
            AttachTableContainers(table, current);
        }
    }

    /// <summary>Attaches the user interface elements of the block containers in the cells of a table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="current">Receives the elements that the document holds.</param>
    private void AttachTableContainers(Table table, List<UIElement> current)
    {
        foreach (var group in table.RowGroups)
        {
            foreach (var row in group.Rows)
            {
                foreach (var cell in row.Cells)
                {
                    AttachBlockContainers(cell.Blocks, current);
                }
            }
        }
    }

    /// <summary>Draws the backgrounds, borders and symbol markers of the boxes of the document.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="root">The box of the document.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private bool DrawBlockBoxes(DrawingContext drawingContext, FlowBlockBox? root, Func<bool> isCurrent)
    {
        if (root is null)
        {
            return isCurrent();
        }

        foreach (var child in root.Children)
        {
            DrawBlockBox(drawingContext, child);
            if (!isCurrent())
            {
                return false;
            }
        }

        return isCurrent();
    }

    /// <summary>Draws one box and the boxes in it.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="box">The box.</param>
    private void DrawBlockBox(DrawingContext drawingContext, FlowBlockBox box)
    {
        if (IsInRenderBand(box.Bounds.Y, box.Bounds.Height))
        {
            DrawBlockBoxOnly(drawingContext, box);
        }

        foreach (var child in box.Children)
        {
            DrawBlockBox(drawingContext, child);
        }
    }

    /// <summary>Draws the background, the border and the symbol marker of one box, without the boxes in it.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="box">The box.</param>
    private void DrawBlockBoxOnly(DrawingContext drawingContext, FlowBlockBox box)
    {
        var bounds = new Rect(box.Bounds.X - _horizontalOffset, box.Bounds.Y - _verticalOffset, box.Bounds.Width, box.Bounds.Height);
        if (box.Background is { } background && bounds.Width > 0 && bounds.Height > 0)
        {
            drawingContext.DrawRectangle(background, null, bounds);
        }

        if (box.Kind == FlowBlockKind.Cell && IsSelectionVisible && IsCellSelected(box.Source))
        {
            drawingContext.DrawRectangle(SelectionDrawBrush, null, bounds);
        }

        DrawBlockBorder(drawingContext, box, bounds);
        DrawSymbolMarker(drawingContext, box);
    }

    /// <summary>Draws the symbol of the marker of a list item: a disc, a circle, a square or a box.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="box">The box of the list item.</param>
    private void DrawSymbolMarker(DrawingContext drawingContext, FlowBlockBox box)
    {
        if (box.Marker is not { Text.Length: 0 } marker || box.Source is not ListItem { List: { } list })
        {
            return;
        }

        var size = list.FontSize * FlowListMarkers.SymbolSizeShare;
        var centreX = marker.Bounds.X + (marker.Bounds.Width * HalfLine) - _horizontalOffset;
        var centreY = marker.Bounds.Y + (marker.Bounds.Height * HalfLine) - _verticalOffset;
        var filled = marker.Style is TextMarkerStyle.Disc or TextMarkerStyle.Square;
        var pen = filled ? null : new Pen(list.Foreground, MarkerStroke);
        var fill = filled ? list.Foreground : null;
        if (marker.Style is TextMarkerStyle.Disc or TextMarkerStyle.Circle)
        {
            drawingContext.DrawEllipse(fill, pen, new(centreX, centreY), size * HalfLine, size * HalfLine);
            return;
        }

        drawingContext.DrawRectangle(fill, pen, new(centreX - (size * HalfLine), centreY - (size * HalfLine), size, size));
    }

    /// <summary>Draws the user interface elements of block containers.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="root">The box of the document.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private bool DrawBlockContainers(DrawingContext drawingContext, FlowBlockBox? root, Func<bool> isCurrent)
    {
        if (root is null)
        {
            return isCurrent();
        }

        List<FlowBlockBox> containers = [];
        CollectBoxes(root, FlowBlockKind.UIContainer, containers);
        foreach (var container in containers)
        {
            if (container.Child is not { } child)
            {
                continue;
            }

            child.Arrange(GetContainerRect(container, child));
            drawingContext.DrawVisual(child);
            if (!isCurrent())
            {
                return false;
            }
        }

        return isCurrent();
    }

    /// <summary>Arranges the user interface elements of block containers.</summary>
    /// <param name="root">The box of the document.</param>
    private void ArrangeBlockContainers(FlowBlockBox? root)
    {
        if (root is null)
        {
            return;
        }

        List<FlowBlockBox> containers = [];
        CollectBoxes(root, FlowBlockKind.UIContainer, containers);
        foreach (var container in containers)
        {
            if (container.Child is { } child)
            {
                child.Arrange(GetContainerRect(container, child));
            }
        }
    }

    /// <summary>Gets the rectangle of the user interface element of a block container in view coordinates.</summary>
    /// <param name="container">The box of the block container.</param>
    /// <param name="child">The element.</param>
    /// <returns>The rectangle.</returns>
    private Rect GetContainerRect(FlowBlockBox container, UIElement child)
    {
        var content = container.ContentBounds;
        return new(content.X - _horizontalOffset, content.Y - _verticalOffset, child.DesiredSize.Width, child.DesiredSize.Height);
    }
}
