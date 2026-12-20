// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/FixedPageProcessor.cs.
using System.Globalization;
using System.Windows.Annotations;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Describes the page of a fixed document that annotated content is on, with a locator part that holds the page number.</summary>
internal sealed class FixedPageProcessor : SubTreeProcessor
{
    /// <summary>The identifier of the processor, which is the value of the sub tree processor property of the viewers of fixed documents.</summary>
    internal const string Id = "FixedPage";

    /// <summary>The name of the item of the locator part that holds the page number.</summary>
    private const string ValueAttributeName = "Value";

    /// <summary>The type of the locator part that holds the page number.</summary>
    private static readonly XmlQualifiedName PageNumberElementName = new("PageNumber", AnnotationXml.BaseNamespace);

    /// <summary>The types of the locator parts that the processor handles.</summary>
    private static readonly XmlQualifiedName[] LocatorPartTypeNames = [PageNumberElementName];

    /// <summary>Initializes a new instance of the <see cref="FixedPageProcessor"/> class.</summary>
    /// <param name="manager">The locator manager.</param>
    internal FixedPageProcessor(LocatorManager manager)
        : base(manager)
    {
    }

    /// <summary>Gets or sets a value indicating whether pages are resolved from the document instead of from the page views that show them.</summary>
    internal bool UseLogicalTree { get; set; }

    /// <summary>Creates the locator part of a page.</summary>
    /// <param name="page">The page index.</param>
    /// <returns>The part.</returns>
    internal static ContentLocatorPart CreateLocatorPart(int page)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(page);
        ContentLocatorPart part = new(PageNumberElementName);
        part.NameValuePairs.Add(ValueAttributeName, page.ToString(NumberFormatInfo.InvariantInfo));
        return part;
    }

    /// <summary>Loads the annotations of a page view that shows a fixed page.</summary>
    /// <param name="node">The node.</param>
    /// <param name="calledProcessAnnotations">True when the node is a page view of a fixed document.</param>
    /// <returns>The attached annotations of the page, or null.</returns>
    internal override IList<IAttachedAnnotation>? PreProcessNode(DependencyObject node, out bool calledProcessAnnotations)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node is DocumentPageView view && FixedAnnotationSupport.GetFixedPage(view) is not null)
        {
            calledProcessAnnotations = true;
            return Manager.ProcessAnnotations(view);
        }

        calledProcessAnnotations = false;
        return null;
    }

    /// <summary>Generates the locator of a page view or of the proxy of a page.</summary>
    /// <param name="node">The node.</param>
    /// <param name="continueGenerating">True.</param>
    /// <returns>The locator with the page number, or null when the node is not a page.</returns>
    internal override ContentLocator? GenerateLocator(PathNode node, out bool continueGenerating)
    {
        ArgumentNullException.ThrowIfNull(node);
        continueGenerating = true;
        var pageNumber = node.Node switch
        {
            DocumentPageView view when FixedAnnotationSupport.GetFixedPage(view) is not null => view.PageNumber,
            FixedTextSelectionProcessor.FixedPageProxy proxy => proxy.Page,
            _ => -1,
        };
        if (pageNumber < 0)
        {
            return null;
        }

        ContentLocator locator = new();
        locator.Parts.Add(CreateLocatorPart(pageNumber));
        return locator;
    }

    /// <summary>Finds the page that a locator part describes.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="startNode">The page view.</param>
    /// <param name="continueResolving">False when the node is a page view of another page.</param>
    /// <returns>The page, or null when the node does not show it.</returns>
    internal override DependencyObject? ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode, out bool continueResolving)
    {
        ArgumentNullException.ThrowIfNull(locatorPart);
        ArgumentNullException.ThrowIfNull(startNode);
        if (PageNumberElementName != locatorPart.PartType)
        {
            throw new ArgumentException($"The locator part type '{locatorPart.PartType.Namespace}:{locatorPart.PartType.Name}' is not the one that the processor handles.", nameof(locatorPart));
        }

        continueResolving = true;
        var pageNumberString = locatorPart.NameValuePairs[ValueAttributeName]
            ?? throw new ArgumentException($"The locator part '{locatorPart.PartType.Name}' has no '{ValueAttributeName}' item.", nameof(locatorPart));
        var pageNumber = int.Parse(pageNumberString, NumberFormatInfo.InvariantInfo);
        if (UseLogicalTree)
        {
            // As WPF does for AnnotationHelper.GetAnchorInfo, the page is taken from the document, whether or not a page view shows it.
            return startNode is FixedDocument or FixedDocumentSequence && FixedAnnotationSupport.GetContainer(startNode) is { } container
                ? container.GetPage(pageNumber)
                : null;
        }

        if (startNode is not DocumentPageView view)
        {
            return null;
        }

        if (view.PageNumber != pageNumber)
        {
            continueResolving = false;
            return null;
        }

        return FixedAnnotationSupport.GetFixedPage(view);
    }

    /// <summary>Gets the types of the locator parts that the processor handles.</summary>
    /// <returns>A copy of the list of types.</returns>
    internal override XmlQualifiedName[] GetLocatorPartTypes() => (XmlQualifiedName[])LocatorPartTypeNames.Clone();
}
