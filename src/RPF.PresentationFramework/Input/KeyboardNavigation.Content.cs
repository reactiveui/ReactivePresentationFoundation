// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
using System.Windows.Controls;
using System.Windows.Media;

namespace System.Windows.Input;

/// <summary>Takes the content elements that a content host shows, such as hyperlinks in text, as stops of the navigation.</summary>
public sealed partial class KeyboardNavigation
{
    /// <summary>Finds the content host that shows a content element.</summary>
    /// <param name="element">The content element.</param>
    /// <returns>The host, or null when the element is not shown by a host.</returns>
    internal static IContentHost? FindContentHost(ContentElement element) => GetHostVisual(element) switch
    {
        RichTextBox box => box.ContentHostView,
        IContentHost host => host,
        { } owner => FindHostBelow(owner, element),
        _ => null,
    };

    /// <summary>Finds the visual that shows an input element: the element itself, or for a content element the first element above it on the route of its input events.</summary>
    /// <param name="element">The input element.</param>
    /// <returns>The visual, or null when the element is not shown.</returns>
    internal static Visual? GetHostVisual(IInputElement? element)
    {
        if (element is not ContentElement content)
        {
            return Keyboard.GetContainingVisual(element);
        }

        DependencyObject? current = content;
        while (current is ContentElement parent)
        {
            current = parent.InputParent;
        }

        // The columns of the pages of a flow document share one layout, whose owner is not shown: the host is the column that shows the element.
        return current is RichTextBox box && content is Documents.TextElement text ? box.FindColumnShowing(text) : current as Visual;
    }

    /// <summary>Gets the elements that a content host shows, in document order: content elements and the elements embedded in the content.</summary>
    /// <param name="host">The content host.</param>
    /// <returns>The hosted elements.</returns>
    internal static List<IInputElement> GetHostedElements(IContentHost host)
    {
        List<IInputElement> result = [];
        using var enumerator = host.HostedElements;
        while (enumerator.MoveNext())
        {
            result.Add(enumerator.Current);
        }

        return result;
    }

    /// <summary>Tells whether a content element is a stop of the tab order: focusable, enabled and a tab stop.</summary>
    /// <param name="element">The content element.</param>
    /// <returns>Whether the element is a stop.</returns>
    internal static bool IsContentStop(ContentElement element) => element is FrameworkContentElement { Focusable: true, IsEnabled: true } && GetIsTabStop(element);

    /// <summary>Tells whether a content element can take focus.</summary>
    /// <param name="element">The content element.</param>
    /// <returns>Whether the element is focusable and enabled.</returns>
    internal static bool IsContentFocusable(ContentElement element) => element is FrameworkContentElement { Focusable: true, IsEnabled: true };

    /// <summary>Gets the first bounds of a content element in the coordinates of the root of the visual tree of its host.</summary>
    /// <param name="element">The content element.</param>
    /// <returns>The bounds, or the empty rectangle when the host shows no rectangle of the element.</returns>
    internal static Rect GetContentRectangle(ContentElement element)
    {
        if (FindContentHost(element) is not { } host || host is not Visual hostVisual)
        {
            return Rect.Empty;
        }

        if (host is UIElement { IsArrangeValid: false } owner)
        {
            owner.UpdateLayout();
        }

        var rectangles = host.GetRectangles(element);
        return rectangles.Count == 0 ? Rect.Empty : hostVisual.TransformToAncestor(Root(hostVisual)).TransformBounds(rectangles[0]);
    }

    /// <summary>Gets the rectangles of a content element in the coordinates of its host.</summary>
    /// <param name="element">The content element.</param>
    /// <param name="host">Receives the host, or null when the element has none.</param>
    /// <returns>The rectangles, which are empty when the host shows none of the element.</returns>
    internal static IReadOnlyList<Rect> GetContentRectangles(ContentElement element, out IContentHost? host)
    {
        host = FindContentHost(element);
        if (host is null)
        {
            return [];
        }

        if (host is UIElement { IsArrangeValid: false } owner)
        {
            owner.UpdateLayout();
        }

        return host.GetRectangles(element);
    }

    /// <summary>Finds the content host below a viewer that shows a content element, such as the page of a flow document viewer.</summary>
    /// <param name="owner">The visual that shows the document of the element.</param>
    /// <param name="element">The content element.</param>
    /// <returns>The host that gives the element rectangles, or null.</returns>
    private static IContentHost? FindHostBelow(Visual owner, ContentElement element)
    {
        var host = owner as IContentHost;
        if (host is not null && host.GetRectangles(element).Count > 0)
        {
            return host;
        }

        foreach (var child in owner.VisualChildren)
        {
            if (FindHostBelow(child, element) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Adds the content elements of a visual that is a content host, which can take focus, to a list.</summary>
    /// <param name="parent">The visual.</param>
    /// <param name="result">The list the focusable content elements are added to.</param>
    private static void CollectContentElements(Visual parent, List<DependencyObject> result)
    {
        if (parent is not IContentHost host)
        {
            return;
        }

        foreach (var hosted in GetHostedElements(host))
        {
            if (hosted is ContentElement content && IsContentFocusable(content))
            {
                result.Add(content);
            }
        }
    }

    /// <summary>Brings a content element into view before focus moves to it, so a link scrolled out of a viewer is shown.</summary>
    /// <param name="target">The element focus moves to.</param>
    private static void BringContentIntoView(IInputElement target)
    {
        if (target is FrameworkContentElement content)
        {
            content.BringIntoView();
        }
    }
}
