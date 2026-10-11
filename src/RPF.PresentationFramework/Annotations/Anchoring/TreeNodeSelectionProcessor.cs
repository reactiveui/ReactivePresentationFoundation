// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/TreeNodeSelectionProcessor.cs.
using System.Windows.Annotations;
using System.Windows.Media;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Treats an element of the tree as a selection that needs no locator part of its own.</summary>
internal sealed class TreeNodeSelectionProcessor : SelectionProcessor
{
    /// <summary>The types of the locator parts, none.</summary>
    private static readonly XmlQualifiedName[] LocatorPartTypeNames = [];

    /// <summary>Elements cannot be merged.</summary>
    /// <param name="selection1">The first selection.</param>
    /// <param name="selection2">The second selection.</param>
    /// <param name="newSelection">Null.</param>
    /// <returns>False.</returns>
    internal override bool MergeSelections(object? selection1, object? selection2, out object? newSelection)
    {
        newSelection = null;
        return false;
    }

    /// <summary>Gets the elements of an element selection, which is the element.</summary>
    /// <param name="selection">The element.</param>
    /// <returns>A list with the element.</returns>
    internal override IList<DependencyObject> GetSelectedNodes(object selection) => [GetParent(selection)];

    /// <summary>Gets the element of a selection.</summary>
    /// <param name="selection">The selection, which must be an element.</param>
    /// <returns>The element.</returns>
    internal override UIElement GetParent(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        return selection as UIElement ?? throw new ArgumentException("The selection is not of the type that the processor handles.", nameof(selection));
    }

    /// <summary>Gets the top left corner of the content of an element.</summary>
    /// <param name="selection">The element.</param>
    /// <returns>The point.</returns>
    internal override Point GetAnchorPoint(object selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (selection is not Visual element)
        {
            throw new ArgumentException("The selection is not of the type that the processor handles.", nameof(selection));
        }

        var rect = VisualTreeHelper.GetContentBounds(element);
        return new(rect.Left, rect.Top);
    }

    /// <summary>Generates no parts, because an element is described by the path to it.</summary>
    /// <param name="selection">The element.</param>
    /// <param name="startNode">The node the parts are relative to.</param>
    /// <returns>An empty list.</returns>
    internal override IList<ContentLocatorPart> GenerateLocatorParts(object selection, DependencyObject startNode)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(selection);
        return [];
    }

    /// <summary>Resolves a part to the node it is relative to, because the part of an element needs no content.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="startNode">The node.</param>
    /// <param name="attachmentLevel">Full.</param>
    /// <returns>The start node.</returns>
    internal override object ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode, out AttachmentLevel attachmentLevel)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(locatorPart);
        attachmentLevel = AttachmentLevel.Full;
        return startNode;
    }

    /// <summary>Gets the types of the locator parts, which are none.</summary>
    /// <returns>A copy of the empty list.</returns>
    internal override XmlQualifiedName[] GetLocatorPartTypes() => (XmlQualifiedName[])LocatorPartTypeNames.Clone();
}
