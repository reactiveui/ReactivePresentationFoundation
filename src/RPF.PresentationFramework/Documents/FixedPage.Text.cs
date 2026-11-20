// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedPage.cs.
namespace System.Windows.Documents;

/// <content>The node paths that identify elements of the page, and the highlight adorner that shows selected text.</content>
public sealed partial class FixedPage
{
    /// <summary>Creates the node that identifies an element of this page.</summary>
    /// <param name="pageIndex">The index of the page in its document.</param>
    /// <param name="element">The element, which must be a logical descendant of the page.</param>
    /// <returns>The node.</returns>
    internal FixedNode CreateFixedNode(int pageIndex, UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return FixedNode.Create(pageIndex, CreateChildIndex(element));
    }

    /// <summary>Gets the glyphs that a node identifies.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The glyphs, or null when the node identifies another kind of element.</returns>
    internal Glyphs? GetGlyphsElement(FixedNode node) => GetElement(node) as Glyphs;

    /// <summary>Gets the element that a node identifies.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The element, or null when the node does not lead to an element of this page.</returns>
    internal DependencyObject? GetElement(FixedNode node)
    {
        var index = node[1];
        if (index < 0 || index >= Children.Count)
        {
            return null;
        }

        DependencyObject? element = Children[index];
        for (var level = 2; level <= node.ChildLevels && element is not null; level++)
        {
            element = element is Canvas canvas ? GetCanvasChild(canvas, node[level]) : GetLogicalChild(element, node[level]);
        }

        return element;
    }

    /// <summary>Adds the highlight adorner when the page is first placed in a visual tree under a fixed document.</summary>
    /// <param name="oldParent">The previous visual parent.</param>
    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        if (oldParent is not null || HighlightVisual.GetHighlightVisual(this) is not null)
        {
            return;
        }

        var layer = AdornerLayer.GetAdornerLayer(this);
        if (layer is null || LogicalTreeHelper.GetParent(this) is not PageContent content || LogicalTreeHelper.GetParent(content) is not FixedDocument document)
        {
            return;
        }

        layer.Add(new HighlightVisual(document, this));
    }

    /// <summary>Gets a child of a canvas by index.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="index">The index.</param>
    /// <returns>The child, or null when the index is out of range.</returns>
    private static UIElement? GetCanvasChild(Canvas canvas, int index) => index >= 0 && index < canvas.Children.Count ? canvas.Children[index] : null;

    /// <summary>Gets a logical child of an element by index.</summary>
    /// <param name="element">The element.</param>
    /// <param name="index">The index in the logical children.</param>
    /// <returns>The child, or null when the element has no such child.</returns>
    private static DependencyObject? GetLogicalChild(DependencyObject element, int index)
    {
        var childIndex = -1;
        foreach (var child in LogicalTreeHelper.GetChildren(element))
        {
            childIndex++;
            if (childIndex == index)
            {
                return child as DependencyObject;
            }
        }

        return null;
    }

    /// <summary>Gets the index of an element among the children of its logical parent.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="element">The element.</param>
    /// <returns>The index, or minus one when the parent does not have the element.</returns>
    private static int GetChildIndex(DependencyObject parent, DependencyObject element)
    {
        if (parent is FixedPage page)
        {
            return element is UIElement pageChild ? page.Children.IndexOf(pageChild) : -1;
        }

        if (parent is Canvas canvas)
        {
            return element is UIElement canvasChild ? canvas.Children.IndexOf(canvasChild) : -1;
        }

        var index = -1;
        foreach (var child in LogicalTreeHelper.GetChildren(parent))
        {
            index++;
            if (ReferenceEquals(child, element))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Creates the index path from this page to an element.</summary>
    /// <param name="element">The element, which must be a logical descendant of the page.</param>
    /// <returns>The index of each level below the page.</returns>
    private int[] CreateChildIndex(DependencyObject element)
    {
        List<int> path = [];
        var current = element;
        while (!ReferenceEquals(current, this))
        {
            var parent = LogicalTreeHelper.GetParent(current) ?? throw new ArgumentException("The element is not a descendant of the page.", nameof(element));
            path.Insert(0, GetChildIndex(parent, current));
            current = parent;
        }

        return [.. path];
    }
}
