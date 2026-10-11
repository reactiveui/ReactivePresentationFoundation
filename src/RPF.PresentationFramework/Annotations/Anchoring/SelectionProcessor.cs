// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/SelectionProcessor.cs.
using System.Windows.Annotations;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Generates and resolves the locator parts of one kind of selection, such as a range of text.</summary>
internal abstract class SelectionProcessor
{
    /// <summary>Merges two selections of the kind.</summary>
    /// <param name="selection1">The first selection.</param>
    /// <param name="selection2">The second selection.</param>
    /// <param name="newSelection">The merged selection.</param>
    /// <returns>True when the selections could be merged.</returns>
    internal abstract bool MergeSelections(object? selection1, object? selection2, out object? newSelection);

    /// <summary>Gets the elements that a selection covers.</summary>
    /// <param name="selection">The selection.</param>
    /// <returns>The elements.</returns>
    internal abstract IList<DependencyObject> GetSelectedNodes(object selection);

    /// <summary>Gets the element that annotations of a selection are attached to.</summary>
    /// <param name="selection">The selection.</param>
    /// <returns>The element, or null.</returns>
    internal abstract UIElement? GetParent(object selection);

    /// <summary>Gets the point that the components of an annotation of a selection are placed at.</summary>
    /// <param name="selection">The selection.</param>
    /// <returns>The point.</returns>
    internal abstract Point GetAnchorPoint(object selection);

    /// <summary>Generates the locator parts that describe a selection below a node.</summary>
    /// <param name="selection">The selection.</param>
    /// <param name="startNode">The node the parts are relative to.</param>
    /// <returns>The parts, or null.</returns>
    internal abstract IList<ContentLocatorPart>? GenerateLocatorParts(object selection, DependencyObject startNode);

    /// <summary>Resolves a locator part to a selection below a node.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="startNode">The node the part is relative to.</param>
    /// <param name="attachmentLevel">How much of the selection resolved.</param>
    /// <returns>The selection, or null.</returns>
    internal abstract object? ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode, out AttachmentLevel attachmentLevel);

    /// <summary>Gets the types of the locator parts that the processor resolves.</summary>
    /// <returns>The types.</returns>
    internal abstract XmlQualifiedName[] GetLocatorPartTypes();
}
