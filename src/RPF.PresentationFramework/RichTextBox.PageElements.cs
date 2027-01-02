// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/UIElementParagraph.cs.
using System.Windows.Diagnostics;
using System.Windows.Documents;
using RPF.Presentation;

namespace System.Windows.Controls;

/// <content>Shows the user interface elements of the block containers on the pages of a paginated document.</content>
public partial class RichTextBox
{
    /// <summary>The elements of the block containers in the band of a column view of a page.</summary>
    private List<PageElement>? _pageElements;

    /// <summary>Gives up every element of the page that the view shows, so that the page that is shown next, or the owner of the element, can take it.</summary>
    internal void ReleasePageElements()
    {
        if (!ShowsPageElements)
        {
            return;
        }

        ReleaseInlineChildren();
        _pageElements = null;
    }

    /// <summary>Checks whether a list holds an element.</summary>
    /// <param name="elements">The elements.</param>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element is in the list.</returns>
    private static bool ContainsPageElement(List<PageElement> elements, UIElement element)
    {
        for (var index = 0; index < elements.Count; index++)
        {
            if (ReferenceEquals(elements[index].Element, element))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the stand-in elements of a column view of a paginated page: the elements of the block containers in its band.</summary>
    /// <param name="layout">The layout the column shows.</param>
    /// <returns>The elements and their places in the layout.</returns>
    private List<PageElement> CollectPageElements(RichLayout layout)
    {
        var result = new List<PageElement>();
        if (layout.Root is not { } root)
        {
            return result;
        }

        var boxes = new List<FlowBlockBox>();
        CollectBoxes(root, FlowBlockKind.UIContainer, boxes);
        for (var index = 0; index < boxes.Count; index++)
        {
            var content = boxes[index].ContentBounds;
            if (boxes[index].Child is FlowMeasureProxy { Target: { } target } && ShowsLine(content.Y, content.Height))
            {
                result.Add(new(target, new(content.X, content.Y, target.DesiredSize.Width, target.DesiredSize.Height)));
            }
        }

        // The elements in the text take the place of the glyphs of their stand-ins, in the line that holds them.
        if (layout.StandIns is { } standIns)
        {
            for (var index = 0; index < standIns.Count; index++)
            {
                var glyph = layout.Glyphs[standIns[index]];
                if (glyph.Element is InlineUIContainer { Child: FlowMeasureProxy { Target: { } target } } && ShowsLine(glyph.Y, glyph.Height))
                {
                    result.Add(new(target, new(glyph.X, glyph.Y, target.DesiredSize.Width, target.DesiredSize.Height)));
                }
            }
        }

        return result;
    }

    /// <summary>Takes the elements of the block containers in the band of a column view of a page, and gives up the ones that left the band.</summary>
    /// <param name="layout">The layout the column shows.</param>
    private void SynchronizePageElements(RichLayout layout)
    {
        var before = _pageElements;
        var current = CollectPageElements(layout);
        _pageElements = current;
        for (var index = 0; index < current.Count; index++)
        {
            var element = current[index].Element;
            if (_inlineChildren.Contains(element))
            {
                continue;
            }

            if (VisualTreeHelper.GetParent(element) is RichTextBoxView previous)
            {
                previous.Owner.ReleasePageElement(element);
            }

            AttachInlineVisual(element);
            _inlineChildren.Add(element);
        }

        if (before is null)
        {
            return;
        }

        for (var index = 0; index < before.Count; index++)
        {
            var element = before[index].Element;
            if (!ContainsPageElement(current, element) && _inlineChildren.Remove(element))
            {
                DetachInlineVisual(element);
            }
        }
    }

    /// <summary>Lets go of an element that another view takes, so that it has one visual parent.</summary>
    /// <param name="element">The element.</param>
    private void ReleasePageElement(UIElement element)
    {
        var childIndex = _inlineChildren.IndexOf(element);
        if (childIndex < 0)
        {
            return;
        }

        // Check the detach preconditions before changing either list. Detach notifications can render the old view or throw.
        _view?.VerifyAccess();
        VisualDiagnostics.VerifyVisualTreeChange();
        _inlineChildren.RemoveAt(childIndex);
        if (_pageElements is { } elements)
        {
            for (var index = elements.Count - 1; index >= 0; index--)
            {
                if (ReferenceEquals(elements[index].Element, element))
                {
                    elements.RemoveAt(index);
                }
            }
        }

        _view?.ReleaseInline(element);
    }

    /// <summary>Arranges the elements of the block containers at the places the layout gave them.</summary>
    private void ArrangePageElements()
    {
        if (_pageElements is not { } elements)
        {
            return;
        }

        for (var index = 0; index < elements.Count; index++)
        {
            elements[index].Element.Arrange(elements[index].Bounds);
        }
    }

    /// <summary>Draws the elements of the block containers of a column view of a page.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="isCurrent">The source authority check.</param>
    /// <returns>Whether the captured source remains current.</returns>
    private bool DrawPageElements(DrawingContext drawingContext, Func<bool> isCurrent)
    {
        if (_pageElements is not { } elements)
        {
            return isCurrent();
        }

        for (var index = 0; index < elements.Count; index++)
        {
            elements[index].Element.Arrange(elements[index].Bounds);
            drawingContext.DrawVisual(elements[index].Element);
            if (!isCurrent())
            {
                return false;
            }
        }

        return isCurrent();
    }

    /// <summary>A user interface element of a block container and the place of its box in the layout.</summary>
    /// <param name="Element">The element.</param>
    /// <param name="Bounds">The rectangle of the element in layout coordinates.</param>
    private readonly record struct PageElement(UIElement Element, Rect Bounds);
}
