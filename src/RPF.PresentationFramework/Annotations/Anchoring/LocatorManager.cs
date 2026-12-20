// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/LocatorManager.cs.
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Documents;
using System.Windows.Threading;
using System.Xml;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Generates the locators of a selection and resolves locators back to anchors, with the processors that know the kinds of content.</summary>
internal sealed partial class LocatorManager : DispatcherObject
{
    /// <summary>Identifies the id of the processor that describes the elements below an element.</summary>
    internal static readonly DependencyProperty SubTreeProcessorIdProperty = DependencyProperty.RegisterAttached(
        "SubTreeProcessorId",
        typeof(string),
        typeof(LocatorManager),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior));

    /// <summary>The processors that handle each locator part type.</summary>
    private readonly Dictionary<XmlQualifiedName, object> _locatorPartHandlers = [];

    /// <summary>The processors of subtrees by id.</summary>
    private readonly Dictionary<string, SubTreeProcessor> _subtreeProcessors = [];

    /// <summary>The processors of selections by the type of the selection.</summary>
    private readonly Dictionary<Type, SelectionProcessor> _selectionProcessors = [];

    /// <summary>The store to use when there is no service, or null to use the store of the service.</summary>
    private readonly AnnotationStore? _internalStore;

    /// <summary>The processor of text selections, which clamps anchors to the shown text.</summary>
    private TextSelectionProcessor? _textProcessor;

    /// <summary>The processor of fixed page locator parts.</summary>
    private FixedPageProcessor? _fixedPageProcessor;

    /// <summary>The prefixes that the members of the group that is being resolved start with, or null.</summary>
    private ContentLocator[]? _groupPrefixes;

    /// <summary>Initializes a new instance of the <see cref="LocatorManager"/> class.</summary>
    /// <param name="store">The store to read annotations from, or null to use the store of the service of each node.</param>
    private LocatorManager(AnnotationStore? store) => _internalStore = store;

    /// <summary>Creates a manager with the processors of text selections and data ids.</summary>
    /// <param name="store">The store to read annotations from, or null to use the store of the service of each node.</param>
    /// <returns>The manager.</returns>
    internal static LocatorManager Create(AnnotationStore? store = null)
    {
        LocatorManager manager = new(store);
        manager.RegisterDefaultProcessors();
        return manager;
    }

    /// <summary>Sets the processor of the elements below an element.</summary>
    /// <param name="d">The element.</param>
    /// <param name="id">The id of the processor.</param>
    internal static void SetSubTreeProcessorId(DependencyObject d, string id)
    {
        ArgumentNullException.ThrowIfNull(d);
        d.SetValue(SubTreeProcessorIdProperty, id);
    }

    /// <summary>Gets the processor of the elements below an element.</summary>
    /// <param name="d">The element.</param>
    /// <returns>The id of the processor.</returns>
    internal static string? GetSubTreeProcessorId(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);
        return d.GetValue(SubTreeProcessorIdProperty) as string;
    }

    /// <summary>Registers a processor of subtrees and the locator part types it resolves.</summary>
    /// <param name="processor">The processor.</param>
    /// <param name="processorId">The id that elements name the processor by.</param>
    internal void RegisterSubTreeProcessor(SubTreeProcessor processor, string processorId)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(processorId);
        _subtreeProcessors[processorId] = processor;
        foreach (var typeName in processor.GetLocatorPartTypes())
        {
            _locatorPartHandlers[typeName] = processor;
        }
    }

    /// <summary>Gets the processor of the subtree that an element starts.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The processor that the element or an ancestor names, or the data id processor.</returns>
    internal SubTreeProcessor GetSubTreeProcessor(DependencyObject node)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(node);
        var processorString = node.GetValue(SubTreeProcessorIdProperty) as string;
        var id = string.IsNullOrEmpty(processorString) ? DataIdProcessor.Id : processorString;
        return _subtreeProcessors.TryGetValue(id, out var processor) ? processor : throw new ArgumentException($"There is no subtree processor with the id '{id}'.");
    }

    /// <summary>Gets the processor that resolves a locator part.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <returns>The processor, or null when none handles the type of the part.</returns>
    internal SubTreeProcessor? GetSubTreeProcessorForLocatorPart(ContentLocatorPart locatorPart)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(locatorPart);
        return _locatorPartHandlers.GetValueOrDefault(locatorPart.PartType) as SubTreeProcessor;
    }

    /// <summary>Registers a processor of selections and the locator part types it resolves.</summary>
    /// <param name="processor">The processor.</param>
    /// <param name="selectionType">The type of the selections that it handles.</param>
    internal void RegisterSelectionProcessor(SelectionProcessor processor, Type selectionType)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(selectionType);
        _selectionProcessors[selectionType] = processor;
        foreach (var type in processor.GetLocatorPartTypes())
        {
            _locatorPartHandlers[type] = processor;
        }
    }

    /// <summary>Sets whether anchors of text are clamped to the text that the viewer shows, which is on by default and off to resolve the whole anchor.</summary>
    /// <param name="clamping">True to clamp.</param>
    internal void SetClamping(bool clamping) => _textProcessor?.Clamping = clamping;

    /// <summary>Sets whether fixed pages are resolved from their document instead of from the page views that show them, as WPF's FixedPageProcessor.UseLogicalTree.</summary>
    /// <param name="useLogicalTree">True to resolve pages that are not shown.</param>
    internal void SetUseLogicalTree(bool useLogicalTree) => _fixedPageProcessor?.UseLogicalTree = useLogicalTree;

    /// <summary>Clamps anchors of text to a range of document offsets, as a printed page shows, instead of to the pages of the viewer.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    internal void SetFlowTargetRange(int start, int end) => _textProcessor?.SetTargetRange(start, end);

    /// <summary>Clamps anchors of text to the pages of the viewer again.</summary>
    internal void ClearFlowTargetRange() => _textProcessor?.ClearTargetRange();

    /// <summary>Gets the processor of a type of selection, looking at the base types too.</summary>
    /// <param name="selectionType">The type of the selection.</param>
    /// <returns>The processor, or null.</returns>
    internal SelectionProcessor? GetSelectionProcessor(Type selectionType)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(selectionType);
        for (var type = selectionType; type is not null; type = type.BaseType)
        {
            if (_selectionProcessors.TryGetValue(type, out var processor))
            {
                return processor;
            }
        }

        return null;
    }

    /// <summary>Gets the processor that resolves a locator part to a selection.</summary>
    /// <param name="locatorPart">The part.</param>
    /// <returns>The processor, or null.</returns>
    internal SelectionProcessor? GetSelectionProcessorForLocatorPart(ContentLocatorPart locatorPart)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(locatorPart);
        return _locatorPartHandlers.GetValueOrDefault(locatorPart.PartType) as SelectionProcessor;
    }

    /// <summary>Generates the locators that describe a selection.</summary>
    /// <param name="selection">The selection: a text range, a text anchor or an element.</param>
    /// <returns>The locators, none when the selection has no path from the service root.</returns>
    internal IList<ContentLocatorBase> GenerateLocators(object selection)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(selection);
        var selProcessor = GetSelectionProcessor(selection.GetType()) ?? throw new ArgumentException("Unsupported Selection", nameof(selection));
        var pathRoot = PathNode.BuildPathForElements(selProcessor.GetSelectedNodes(selection));
        return pathRoot is not null ? GenerateLocators(GetSubTreeProcessor(pathRoot.Node), pathRoot, selection) : [];
    }

    /// <summary>Finds the annotations of a node in the store and resolves their anchors below the node.</summary>
    /// <param name="node">The node: the root of the service, or an element with a data id.</param>
    /// <returns>The attached annotations.</returns>
    internal IList<IAttachedAnnotation> ProcessAnnotations(DependencyObject node)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(node);
        List<IAttachedAnnotation> attachedAnnotations = [];
        var locators = GenerateLocators(node);
        if (locators.Count == 0)
        {
            return attachedAnnotations;
        }

        var store = _internalStore ?? GetStore(node);
        var lists = new ContentLocator[locators.Count];
        for (var i = 0; i < lists.Length; i++)
        {
            lists[i] = (ContentLocator)locators[i];
        }

        var annotations = store.GetAnnotations(lists[0]);
        foreach (var locator in lists)
        {
            if (locator.Parts[^1].NameValuePairs.ContainsKey(TextSelectionProcessor.IncludeOverlaps))
            {
                locator.Parts.RemoveAt(locator.Parts.Count - 1);
            }
        }

        foreach (var annotation in annotations)
        {
            AttachAnchors(node, lists, annotation, attachedAnnotations);
        }

        return attachedAnnotations;
    }

    /// <summary>Walks the tree below a node and collects the attached annotations of its processors.</summary>
    /// <param name="subTree">The root of the walk.</param>
    /// <returns>The attached annotations.</returns>
    internal List<IAttachedAnnotation> ProcessSubTree(DependencyObject subTree)
    {
        ArgumentNullException.ThrowIfNull(subTree);
        ProcessingTreeState data = new();
        AnnotationTreeWalker.Walk(subTree, false, PreVisit, PostVisit, data);
        return data.AttachedAnnotations;
    }

    /// <summary>Gets the store of the service of a node.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The store.</returns>
    private static AnnotationStore GetStore(DependencyObject node)
    {
        var service = AnnotationService.GetServiceCore(node);
        return service?.IsEnabled == true ? service.Store! : throw new InvalidOperationException("The annotation service is not enabled.");
    }

    /// <summary>Registers the processors of data ids, elements and text selections.</summary>
    private void RegisterDefaultProcessors()
    {
        RegisterSubTreeProcessor(new DataIdProcessor(this), DataIdProcessor.Id);
        TreeNodeSelectionProcessor nodeProcessor = new();
        RegisterSelectionProcessor(nodeProcessor, typeof(FrameworkElement));
        RegisterSelectionProcessor(nodeProcessor, typeof(FrameworkContentElement));
        TextSelectionProcessor textProcessor = new();
        _textProcessor = textProcessor;
        RegisterSelectionProcessor(textProcessor, typeof(TextRange));
        RegisterSelectionProcessor(textProcessor, typeof(TextAnchor));
        FixedPageProcessor fixedPageProcessor = new(this);
        _fixedPageProcessor = fixedPageProcessor;
        RegisterSubTreeProcessor(fixedPageProcessor, FixedPageProcessor.Id);
        RegisterSelectionProcessor(new FixedTextSelectionProcessor(), typeof(FixedTextAnchor));
    }

    /// <summary>Resolves the anchors of an annotation below a node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="lists">The locators that describe the node.</param>
    /// <param name="annotation">The annotation.</param>
    /// <param name="attachedAnnotations">The list that receives the resolved anchors.</param>
    private void AttachAnchors(DependencyObject node, ContentLocator[] lists, Annotation annotation, List<IAttachedAnnotation> attachedAnnotations)
    {
        foreach (var anchor in annotation.Anchors)
        {
            foreach (var locator in anchor.ContentLocators)
            {
                var attachedAnchor = FindAttachedAnchor(node, lists, locator, out var attachmentLevel);
                if (attachmentLevel != AttachmentLevel.Unresolved)
                {
                    attachedAnnotations.Add(new AttachedAnnotation(this, annotation, anchor, attachedAnchor!, attachmentLevel));
                    break;
                }
            }
        }
    }

    /// <summary>The data of a walk that collects attached annotations.</summary>
    private sealed class ProcessingTreeState
    {
        /// <summary>For each open node, whether it or a descendant loaded annotations.</summary>
        private readonly Stack<bool> _calledProcessAnnotations = new([false]);

        /// <summary>Gets the attached annotations that were collected.</summary>
        internal List<IAttachedAnnotation> AttachedAnnotations { get; } = [];

        /// <summary>Gets or sets whether the current node or a descendant loaded annotations.</summary>
        internal bool CalledProcessAnnotations
        {
            get => _calledProcessAnnotations.Peek();
            set
            {
                if (_calledProcessAnnotations.Peek() == value)
                {
                    return;
                }

                _ = _calledProcessAnnotations.Pop();
                _calledProcessAnnotations.Push(value);
            }
        }

        /// <summary>Opens a node.</summary>
        internal void Push() => _calledProcessAnnotations.Push(false);

        /// <summary>Closes a node.</summary>
        /// <returns>Whether a descendant of the node loaded annotations.</returns>
        internal bool Pop() => _calledProcessAnnotations.Pop();
    }
}
