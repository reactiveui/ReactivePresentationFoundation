// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/SubTreeProcessor.cs.
using System.Windows.Annotations;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Generates and resolves the locator parts that describe the elements of a tree, and finds the annotations of a subtree.</summary>
internal abstract class SubTreeProcessor
{
    /// <summary>Initializes a new instance of the <see cref="SubTreeProcessor"/> class.</summary>
    /// <param name="manager">The locator manager that the processor works for.</param>
    protected SubTreeProcessor(LocatorManager manager)
    {
        ArgumentNullException.ThrowIfNull(manager);
        Manager = manager;
    }

    /// <summary>Gets the locator manager that the processor works for.</summary>
    protected LocatorManager Manager { get; }

    /// <summary>Loads the annotations of a node before its children are visited.</summary>
    /// <param name="node">The node.</param>
    /// <param name="calledProcessAnnotations">Whether the annotations of the node were loaded, which makes the visit skip its children.</param>
    /// <returns>The attached annotations, or null.</returns>
    internal abstract IList<IAttachedAnnotation>? PreProcessNode(DependencyObject node, out bool calledProcessAnnotations);

    /// <summary>Loads the annotations of a node after its children were visited.</summary>
    /// <param name="node">The node.</param>
    /// <param name="childrenCalledProcessAnnotations">Whether a child loaded annotations.</param>
    /// <param name="calledProcessAnnotations">Whether the annotations of the node were loaded.</param>
    /// <returns>The attached annotations, or null.</returns>
    internal virtual IList<IAttachedAnnotation>? PostProcessNode(DependencyObject node, bool childrenCalledProcessAnnotations, out bool calledProcessAnnotations)
    {
        ArgumentNullException.ThrowIfNull(node);
        calledProcessAnnotations = false;
        return null;
    }

    /// <summary>Generates the locator that describes a node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="continueGenerating">Whether the locators of the children are added.</param>
    /// <returns>The locator, or null when the node needs none.</returns>
    internal abstract ContentLocator? GenerateLocator(PathNode node, out bool continueGenerating);

    /// <summary>Finds the node that a locator part describes.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="startNode">The node to test.</param>
    /// <param name="continueResolving">Whether the descendants of the node are searched.</param>
    /// <returns>The node when it matches, or null.</returns>
    internal abstract DependencyObject? ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode, out bool continueResolving);

    /// <summary>Gets the types of the locator parts that the processor resolves.</summary>
    /// <returns>The types.</returns>
    internal abstract XmlQualifiedName[] GetLocatorPartTypes();
}
