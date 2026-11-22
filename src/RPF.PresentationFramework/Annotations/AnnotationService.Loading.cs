// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Annotations/AnnotationService.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Threading;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Anchoring;

namespace System.Windows.Annotations;

/// <content>Loads the annotations of the content that the viewer shows.</content>
public sealed partial class AnnotationService
{
    /// <summary>The number of annotations that one background step loads.</summary>
    private const int MaxAnnotationsBatch = 10;

    /// <summary>The page views of the viewer that the service listens to.</summary>
    private readonly List<DocumentPageView> _views = [];

    /// <summary>The background operation that loads the annotations after the service was enabled.</summary>
    private DispatcherOperation? _asyncLoadOperation;

    /// <summary>The background operation that loads the rest of a long list of annotations.</summary>
    private DispatcherOperation? _asyncLoadFromListOperation;

    /// <summary>The text container whose annotations are loaded, to notice when the viewer shows another document.</summary>
    private object? _trackedContent;

    /// <summary>Loads the annotations of an element and its descendants.</summary>
    /// <param name="element">The element.</param>
    internal void LoadAnnotations(DependencyObject element)
    {
        if (_asyncLoadOperation is not null)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(element);
        VerifyLogicalNode(element);
        VerifyAccess();
        VerifyEnabled();
        LoadAnnotationsFromList(ProcessShown(element));
    }

    /// <summary>Unloads the attached annotations of an element and its descendants.</summary>
    /// <param name="element">The element.</param>
    internal void UnloadAnnotations(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        VerifyLogicalNode(element);
        VerifyAccess();
        VerifyEnabled();
        if (_annotationMap.IsEmpty)
        {
            return;
        }

        List<IAttachedAnnotation> result = [];
        AnnotationTreeWalker.Walk(element, false, GetAttachedAnnotationsFor, null, result);
        UnloadAnnotationsFromList(result);
    }

    /// <summary>Checks that an element is a framework element or a framework content element.</summary>
    /// <param name="element">The element.</param>
    private static void VerifyLogicalNode(DependencyObject element)
    {
        if (element is FrameworkElement or FrameworkContentElement)
        {
            return;
        }

        throw new ArgumentException("The parameter must be a logical node.", nameof(element));
    }

    /// <summary>Collects the attached annotations that are stored on an element.</summary>
    /// <param name="node">The element.</param>
    /// <param name="result">The list that receives the annotations.</param>
    /// <param name="visitedViaVisualTree">Not used.</param>
    /// <returns>True.</returns>
    private static bool GetAttachedAnnotationsFor(DependencyObject node, List<IAttachedAnnotation> result, bool visitedViaVisualTree)
    {
        result.AddRange(node.GetValue(AttachedAnnotationsProperty) as List<IAttachedAnnotation> ?? []);
        return true;
    }

    /// <summary>Tests whether two resolved anchors of the same annotation are the same text.</summary>
    /// <param name="first">The first attached annotation.</param>
    /// <param name="second">The second attached annotation.</param>
    /// <returns>True when both have the same level and anchor.</returns>
    private static bool AttachedAnchorsEqual(IAttachedAnnotation first, IAttachedAnnotation second) =>
        first.AttachmentLevel == second.AttachmentLevel && second.AttachedAnchor is IAnchorRange newAnchor && newAnchor.Equals(first.AttachedAnchor);

    /// <summary>Finds the attached annotation of the same annotation, anchor and parent in a list.</summary>
    /// <param name="attachedAnnotation">The attached annotation to look for.</param>
    /// <param name="list">The list.</param>
    /// <returns>The match, or null.</returns>
    private static IAttachedAnnotation? FindAnnotationInList(IAttachedAnnotation attachedAnnotation, IList<IAttachedAnnotation> list)
    {
        foreach (var aa in list)
        {
            if (ReferenceEquals(aa.Annotation, attachedAnnotation.Annotation) && ReferenceEquals(aa.Anchor, attachedAnnotation.Anchor) && ReferenceEquals(aa.Parent, attachedAnnotation.Parent))
            {
                return aa;
            }
        }

        return null;
    }

    /// <summary>Finds the annotations below an element, and for a viewer of a flow document only those of the pages that it shows.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The attached annotations.</returns>
    private List<IAttachedAnnotation> ProcessShown(DependencyObject element)
    {
        var attachedAnnotations = LocatorManager.ProcessSubTree(element);
        if (_root is not DocumentViewerBase { Document: FlowDocument } viewer)
        {
            return attachedAnnotations;
        }

        for (var i = attachedAnnotations.Count - 1; i >= 0; i--)
        {
            if (!FlowPageFilter.IsShown(viewer, attachedAnnotations[i]))
            {
                attachedAnnotations.RemoveAt(i);
            }
        }

        return attachedAnnotations;
    }

    /// <summary>Starts to load the annotations in the background and listens to the content of the viewer.</summary>
    private void BeginAsyncLoad() =>
        _asyncLoadOperation = _root.Dispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(LoadAnnotationsInBackground), this);

    /// <summary>Cancels the loading that is pending.</summary>
    private void CancelAsyncLoad()
    {
        _asyncLoadOperation?.Abort();
        _asyncLoadOperation = null;
        _asyncLoadFromListOperation?.Abort();
        _asyncLoadFromListOperation = null;
    }

    /// <summary>Loads the annotations of the whole viewer.</summary>
    /// <param name="obj">Not used.</param>
    /// <returns>Null.</returns>
    private object? LoadAnnotationsInBackground(object? obj)
    {
        _asyncLoadOperation = null;
        StartTrackingContent();
        _ = LoadAnnotationsFromListInBatches(ProcessShown(_root));
        return null;
    }

    /// <summary>Loads a long list of attached annotations in steps.</summary>
    /// <param name="obj">The list.</param>
    /// <returns>Null.</returns>
    private object? LoadAnnotationsFromListInBatches(object? obj)
    {
        _asyncLoadFromListOperation = null;
        if (obj is not List<IAttachedAnnotation> annotations)
        {
            return null;
        }

        if (annotations.Count > MaxAnnotationsBatch)
        {
            var leftover = annotations.GetRange(MaxAnnotationsBatch, annotations.Count - MaxAnnotationsBatch);
            _asyncLoadFromListOperation = _root.Dispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(LoadAnnotationsFromListInBatches), leftover);
            annotations.RemoveRange(MaxAnnotationsBatch, annotations.Count - MaxAnnotationsBatch);
        }

        LoadAnnotationsFromList(annotations);
        return null;
    }

    /// <summary>Loads the attached annotations of a list, and reports what changed.</summary>
    /// <param name="attachedAnnotations">The attached annotations.</param>
    private void LoadAnnotationsFromList(List<IAttachedAnnotation> attachedAnnotations)
    {
        List<AttachedAnnotationChangedEventArgs> eventsToFire = [with(attachedAnnotations.Count)];
        foreach (var attachedAnnotation in attachedAnnotations)
        {
            var matching = FindAnnotationInList(attachedAnnotation, _annotationMap.GetAttachedAnnotations(attachedAnnotation.Annotation.Id));
            var resolved = attachedAnnotation.AttachmentLevel is not (AttachmentLevel.Unresolved or AttachmentLevel.Incomplete);
            if (matching is null)
            {
                if (resolved)
                {
                    DoAddAttachedAnnotation(attachedAnnotation);
                    eventsToFire.Add(AttachedAnnotationChangedEventArgs.Loaded(attachedAnnotation));
                }

                continue;
            }

            if (!resolved)
            {
                DoRemoveAttachedAnnotation(attachedAnnotation);
                eventsToFire.Add(AttachedAnnotationChangedEventArgs.Unloaded(attachedAnnotation));
            }
            else if (!AttachedAnchorsEqual(matching, attachedAnnotation))
            {
                eventsToFire.Add(ModifyAnchor(matching, attachedAnnotation.AttachedAnchor, attachedAnnotation.AttachmentLevel));
            }
        }

        FireEvents(eventsToFire);
    }

    /// <summary>Gives an attached annotation a new anchor.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <param name="newAnchor">The new anchor.</param>
    /// <param name="newLevel">The new attachment level.</param>
    /// <returns>The change to report.</returns>
    private AttachedAnnotationChangedEventArgs ModifyAnchor(IAttachedAnnotation attachedAnnotation, object? newAnchor, AttachmentLevel newLevel)
    {
        var oldAttachedAnchor = attachedAnnotation.AttachedAnchor;
        var oldAttachmentLevel = attachedAnnotation.AttachmentLevel;
        ((AttachedAnnotation)attachedAnnotation).Update(newAnchor!, newLevel, null);
        FullyResolveAnchor(attachedAnnotation);
        return AttachedAnnotationChangedEventArgs.Modified(attachedAnnotation, oldAttachedAnchor, oldAttachmentLevel);
    }

    /// <summary>Unloads attached annotations and reports it.</summary>
    /// <param name="attachedAnnotations">The attached annotations.</param>
    private void UnloadAnnotationsFromList(List<IAttachedAnnotation> attachedAnnotations)
    {
        List<AttachedAnnotationChangedEventArgs> eventsToFire = [with(attachedAnnotations.Count)];
        foreach (var attachedAnnotation in attachedAnnotations)
        {
            DoRemoveAttachedAnnotation(attachedAnnotation);
            eventsToFire.Add(AttachedAnnotationChangedEventArgs.Unloaded(attachedAnnotation));
        }

        FireEvents(eventsToFire);
    }

    /// <summary>Unloads all attached annotations.</summary>
    private void UnloadAnnotations() => UnloadAnnotationsFromList(_annotationMap.GetAllAttachedAnnotations());

    /// <summary>Resolves the anchors of the viewer again after its content changed: unloads what no longer resolves and loads the new anchors.</summary>
    private void UpdateAnnotations()
    {
        if (_asyncLoadOperation is not null || !_isEnabled)
        {
            return;
        }

        var attachedAnnotations = ProcessShown(_root);
        var existingAnnotations = _annotationMap.GetAllAttachedAnnotations();
        for (var i = existingAnnotations.Count - 1; i >= 0; i--)
        {
            var match = FindAnnotationInList(existingAnnotations[i], attachedAnnotations);
            if (match is not null && AttachedAnchorsEqual(match, existingAnnotations[i]))
            {
                _ = attachedAnnotations.Remove(match);
                existingAnnotations.RemoveAt(i);
            }
        }

        if (existingAnnotations.Count > 0)
        {
            UnloadAnnotationsFromList(existingAnnotations);
        }

        _asyncLoadFromListOperation?.Abort();
        _asyncLoadFromListOperation = null;
        _ = LoadAnnotationsFromListInBatches(attachedAnnotations);
    }

    /// <summary>Starts to listen to the content of the viewer, so that the annotations follow a new document or page.</summary>
    private void StartTrackingContent()
    {
        _trackedContent = GetContentIdentity();
        if (_root is DocumentViewerBase viewer)
        {
            RegisterOnDocumentViewer(viewer);
        }

        if (_root is not UIElement element)
        {
            return;
        }

        element.LayoutUpdated += OnLayoutUpdated;
    }

    /// <summary>Stops listening to the content of the viewer.</summary>
    private void StopTrackingContent()
    {
        if (_root is DocumentViewerBase viewer)
        {
            UnregisterOnDocumentViewer(viewer);
        }

        if (_root is UIElement element)
        {
            element.LayoutUpdated -= OnLayoutUpdated;
        }

        _trackedContent = null;
    }

    /// <summary>Gets an object that changes when the viewer shows another document.</summary>
    /// <returns>The identity of the displayed text container, or null.</returns>
    private object? GetContentIdentity() => (object?)TextSelectionHelper.GetContainerStart(_root)?.Container ?? FixedAnnotationSupport.GetContainer(_root);

    /// <summary>Resolves the anchors again when the viewer shows another document.</summary>
    /// <param name="sender">The root.</param>
    /// <param name="args">Not used.</param>
    private void OnLayoutUpdated(object? sender, EventArgs args)
    {
        var identity = GetContentIdentity();
        if (ReferenceEquals(identity, _trackedContent))
        {
            return;
        }

        _trackedContent = identity;
        UpdateAnnotations();
    }

    /// <summary>Listens to the page views of a document viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    private void RegisterOnDocumentViewer(DocumentViewerBase viewer)
    {
        foreach (var view in viewer.PageViews)
        {
            view.PageConnected += OnContentChanged;
            _views.Add(view);
        }

        viewer.PageViewsChanged += OnPageViewsChanged;
    }

    /// <summary>Stops listening to the page views of a document viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    private void UnregisterOnDocumentViewer(DocumentViewerBase viewer)
    {
        foreach (var view in _views)
        {
            view.PageConnected -= OnContentChanged;
        }

        _views.Clear();
        viewer.PageViewsChanged -= OnPageViewsChanged;
    }

    /// <summary>Resolves the anchors again when the page views of the viewer change.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="e">Not used.</param>
    private void OnPageViewsChanged(object? sender, EventArgs e)
    {
        var viewer = (DocumentViewerBase)sender!;
        UnregisterOnDocumentViewer(viewer);
        try
        {
            UpdateAnnotations();
        }
        finally
        {
            RegisterOnDocumentViewer(viewer);
        }
    }

    /// <summary>Resolves the anchors again after the next layout, when a page was connected.</summary>
    /// <param name="sender">The page view.</param>
    /// <param name="e">Not used.</param>
    private void OnContentChanged(object? sender, EventArgs e)
    {
        if (_root is not UIElement element)
        {
            return;
        }

        element.LayoutUpdated -= OnPageLayoutUpdated;
        element.LayoutUpdated += OnPageLayoutUpdated;
    }

    /// <summary>Resolves the anchors again once after a page was connected.</summary>
    /// <param name="sender">The root.</param>
    /// <param name="args">Not used.</param>
    private void OnPageLayoutUpdated(object? sender, EventArgs args)
    {
        (_root as UIElement)?.LayoutUpdated -= OnPageLayoutUpdated;
        UpdateAnnotations();
    }

    /// <summary>Reports changes of the attached annotations.</summary>
    /// <param name="eventsToFire">The changes.</param>
    private void FireEvents(List<AttachedAnnotationChangedEventArgs> eventsToFire)
    {
        if (AttachedAnnotationChanged is null)
        {
            return;
        }

        foreach (var args in eventsToFire)
        {
            AttachedAnnotationChanged(this, args);
        }
    }
}
