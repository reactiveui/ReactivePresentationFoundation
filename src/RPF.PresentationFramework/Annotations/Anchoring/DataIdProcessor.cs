// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/DataIdProcessor.cs.
using System.Windows.Annotations;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Describes elements by the data id that an application gave them.</summary>
internal sealed class DataIdProcessor : SubTreeProcessor
{
    /// <summary>The id of the processor.</summary>
    internal const string Id = "Id";

    /// <summary>Identifies the data id of an element.</summary>
    internal static readonly DependencyProperty DataIdProperty = DependencyProperty.RegisterAttached(
        "DataId",
        typeof(string),
        typeof(DataIdProcessor),
        new(null, OnDataIdPropertyChanged, CoerceDataId));

    /// <summary>Identifies whether the annotations below an element are fetched in one query.</summary>
    internal static readonly DependencyProperty FetchAnnotationsAsBatchProperty = DependencyProperty.RegisterAttached(
        "FetchAnnotationsAsBatch",
        typeof(bool),
        typeof(DataIdProcessor),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>The name of the item that holds the data id in a locator part.</summary>
    private const string ValueAttributeName = "Value";

    /// <summary>The type of the locator parts of the processor.</summary>
    private static readonly XmlQualifiedName DataIdElementName = new("DataId", AnnotationXml.BaseNamespace);

    /// <summary>The types of the locator parts that the processor resolves.</summary>
    private static readonly XmlQualifiedName[] LocatorPartTypeNames = [DataIdElementName];

    /// <summary>Initializes a new instance of the <see cref="DataIdProcessor"/> class.</summary>
    /// <param name="manager">The locator manager.</param>
    internal DataIdProcessor(LocatorManager manager)
        : base(manager)
    {
    }

    /// <summary>Sets the data id of an element.</summary>
    /// <param name="d">The element.</param>
    /// <param name="id">The id.</param>
    internal static void SetDataId(DependencyObject d, string? id)
    {
        ArgumentNullException.ThrowIfNull(d);
        d.SetValue(DataIdProperty, id);
    }

    /// <summary>Gets the data id of an element.</summary>
    /// <param name="d">The element.</param>
    /// <returns>The id, or null.</returns>
    internal static string? GetDataId(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);
        return d.GetValue(DataIdProperty) as string;
    }

    /// <summary>Sets whether the annotations below an element are fetched in one query.</summary>
    /// <param name="d">The element.</param>
    /// <param name="id">True to fetch them in one query.</param>
    internal static void SetFetchAnnotationsAsBatch(DependencyObject d, bool id)
    {
        ArgumentNullException.ThrowIfNull(d);
        d.SetValue(FetchAnnotationsAsBatchProperty, id);
    }

    /// <summary>Gets whether the annotations below an element are fetched in one query.</summary>
    /// <param name="d">The element.</param>
    /// <returns>True when they are.</returns>
    internal static bool GetFetchAnnotationsAsBatch(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);
        return (bool)d.GetValue(FetchAnnotationsAsBatchProperty);
    }

    /// <summary>Gets the data id of an element, null when it is empty.</summary>
    /// <param name="d">The element.</param>
    /// <returns>The id.</returns>
    internal static string? GetNodeId(DependencyObject d)
    {
        var id = d.GetValue(DataIdProperty) as string;
        return string.IsNullOrEmpty(id) ? null : id;
    }

    /// <summary>Loads the annotations of an element that fetches its annotations as a batch.</summary>
    /// <param name="node">The element.</param>
    /// <param name="calledProcessAnnotations">Whether the annotations were loaded.</param>
    /// <returns>The attached annotations, or null.</returns>
    internal override IList<IAttachedAnnotation>? PreProcessNode(DependencyObject node, out bool calledProcessAnnotations)
    {
        ArgumentNullException.ThrowIfNull(node);
        var dataId = node.ReadLocalValue(DataIdProperty);
        var fetchAsBatch = (bool)node.GetValue(FetchAnnotationsAsBatchProperty);
        if (fetchAsBatch && dataId != DependencyProperty.UnsetValue)
        {
            calledProcessAnnotations = true;
            return Manager.ProcessAnnotations(node);
        }

        calledProcessAnnotations = false;
        return null;
    }

    /// <summary>Loads the annotations of the root of the service, or of a node that no child loaded for.</summary>
    /// <param name="node">The element.</param>
    /// <param name="childrenCalledProcessAnnotations">Whether a child loaded annotations.</param>
    /// <param name="calledProcessAnnotations">Whether the annotations were loaded.</param>
    /// <returns>The attached annotations, or null.</returns>
    internal override IList<IAttachedAnnotation>? PostProcessNode(DependencyObject node, bool childrenCalledProcessAnnotations, out bool calledProcessAnnotations)
    {
        ArgumentNullException.ThrowIfNull(node);
        var dataId = node.ReadLocalValue(DataIdProperty);
        var fetchAsBatch = (bool)node.GetValue(FetchAnnotationsAsBatchProperty);
        calledProcessAnnotations = false;
        if (fetchAsBatch || childrenCalledProcessAnnotations || dataId == DependencyProperty.UnsetValue)
        {
            return null;
        }

        var nodeParent = (node as FrameworkElement)?.Parent as FrameworkElement;
        var service = AnnotationService.GetServiceCore(node);
        if (service is null || (!ReferenceEquals(service.Root, node) && (nodeParent is null || !ReferenceEquals(service.Root, nodeParent.TemplatedParent))))
        {
            return null;
        }

        calledProcessAnnotations = true;
        return Manager.ProcessAnnotations(node);
    }

    /// <summary>Generates the locator that holds the data id of a node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="continueGenerating">True.</param>
    /// <returns>The locator, or null when the node has no data id.</returns>
    internal override ContentLocator? GenerateLocator(PathNode node, out bool continueGenerating)
    {
        ArgumentNullException.ThrowIfNull(node);
        continueGenerating = true;
        var nodeId = GetNodeId(node.Node);
        if (nodeId is null)
        {
            return null;
        }

        ContentLocatorPart part = new(DataIdElementName);
        part.NameValuePairs.Add(ValueAttributeName, nodeId);
        ContentLocator locator = new();
        locator.Parts.Add(part);
        return locator;
    }

    /// <summary>Tests whether a node has the data id of a part.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <param name="startNode">The node.</param>
    /// <param name="continueResolving">False when the node has a different data id, which ends the search below it.</param>
    /// <returns>The node when its data id matches, or null.</returns>
    internal override DependencyObject? ResolveLocatorPart(ContentLocatorPart locatorPart, DependencyObject startNode, out bool continueResolving)
    {
        ArgumentNullException.ThrowIfNull(locatorPart);
        ArgumentNullException.ThrowIfNull(startNode);
        if (DataIdElementName != locatorPart.PartType)
        {
            throw new ArgumentException($"The locator part type '{locatorPart.PartType.Namespace}:{locatorPart.PartType.Name}' is not the one that the processor handles.", nameof(locatorPart));
        }

        continueResolving = true;
        var id = locatorPart.NameValuePairs[ValueAttributeName]
            ?? throw new ArgumentException($"The locator part '{locatorPart.PartType.Name}' has no '{ValueAttributeName}' item.", nameof(locatorPart));
        var nodeId = GetNodeId(startNode);
        if (nodeId is null)
        {
            return null;
        }

        if (nodeId.Equals(id, StringComparison.Ordinal))
        {
            return startNode;
        }

        continueResolving = false;
        return null;
    }

    /// <summary>Gets the types of the locator parts of the processor.</summary>
    /// <returns>A copy of the types.</returns>
    internal override XmlQualifiedName[] GetLocatorPartTypes() => (XmlQualifiedName[])LocatorPartTypeNames.Clone();

    /// <summary>Reloads the annotations of an element when its data id changes.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change.</param>
    private static void OnDataIdPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (string.Equals((string?)e.OldValue, (string?)e.NewValue, StringComparison.Ordinal))
        {
            return;
        }

        var service = AnnotationService.GetServiceCore(d);
        if (service?.IsEnabled != true)
        {
            return;
        }

        service.UnloadAnnotations(d);
        service.LoadAnnotations(d);
    }

    /// <summary>Turns an empty data id into none.</summary>
    /// <param name="d">The element.</param>
    /// <param name="value">The id.</param>
    /// <returns>Null for an empty id, else the id.</returns>
    private static object? CoerceDataId(DependencyObject d, object? value) => value is string { Length: 0 } ? null : value;
}
