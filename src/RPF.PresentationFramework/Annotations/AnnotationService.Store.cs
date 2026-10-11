// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Annotations/AnnotationService.cs.
using System.Windows.Annotations.Storage;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Anchoring;

namespace System.Windows.Annotations;

/// <content>Follows the changes of the store.</content>
public sealed partial class AnnotationService
{
    /// <summary>Attaches the anchors of an annotation that was added to the store, or removes those of one that was deleted.</summary>
    /// <param name="node">The store.</param>
    /// <param name="args">The change.</param>
    private void OnStoreContentChanged(object node, StoreContentChangedEventArgs args)
    {
        VerifyAccess();
        if (args.Action == StoreContentAction.Added)
        {
            AnnotationAdded(args.Annotation);
        }
        else if (args.Action == StoreContentAction.Deleted)
        {
            AnnotationDeleted(args.Annotation.Id);
        }
    }

    /// <summary>Follows the change of an anchor of an annotation.</summary>
    /// <param name="sender">The store.</param>
    /// <param name="args">The change.</param>
    private void OnAnchorChanged(object sender, AnnotationResourceChangedEventArgs args)
    {
        VerifyAccess();
        var newArgs = args.Action switch
        {
            AnnotationAction.Added => AnchorAdded(args.Annotation, args.Resource),
            AnnotationAction.Removed => AnchorRemoved(args.Annotation, args.Resource),
            AnnotationAction.Modified => AnchorModified(args.Annotation, args.Resource),
            _ => null,
        };
        if (newArgs is null)
        {
            return;
        }

        AttachedAnnotationChanged?.Invoke(this, newArgs);
    }

    /// <summary>Attaches the anchors of an annotation.</summary>
    /// <param name="annotation">The annotation.</param>
    private void AnnotationAdded(Annotation annotation)
    {
        if (_annotationMap.GetAttachedAnnotations(annotation.Id).Count > 0)
        {
            throw new InvalidOperationException("The annotation is already attached in the service.");
        }

        List<AttachedAnnotationChangedEventArgs> eventsToFire = [with(annotation.Anchors.Count)];
        foreach (var anchor in annotation.Anchors)
        {
            if (anchor.ContentLocators.Count == 0)
            {
                continue;
            }

            var args = AnchorAdded(annotation, anchor);
            if (args is not null)
            {
                eventsToFire.Add(args);
            }
        }

        FireEvents(eventsToFire);
    }

    /// <summary>Detaches the anchors of an annotation that was deleted.</summary>
    /// <param name="annotationId">The identifier of the annotation.</param>
    private void AnnotationDeleted(Guid annotationId)
    {
        var annotations = _annotationMap.GetAttachedAnnotations(annotationId);
        if (annotations.Count == 0)
        {
            return;
        }

        var list = annotations.ToArray();
        List<AttachedAnnotationChangedEventArgs> eventsToFire = [with(list.Length)];
        foreach (var attachedAnnotation in list)
        {
            DoRemoveAttachedAnnotation(attachedAnnotation);
            eventsToFire.Add(AttachedAnnotationChangedEventArgs.Deleted(attachedAnnotation));
        }

        FireEvents(eventsToFire);
    }

    /// <summary>Attaches an anchor that was added to an annotation.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="anchor">The anchor.</param>
    /// <returns>The change, or null when the anchor does not resolve.</returns>
    private AttachedAnnotationChangedEventArgs? AnchorAdded(Annotation annotation, AnnotationResource anchor)
    {
        var attachedAnchor = FindAttachedAnchor(anchor, out var attachmentLevel);
        if (attachmentLevel is AttachmentLevel.Unresolved or AttachmentLevel.Incomplete)
        {
            return null;
        }

        AttachedAnnotation attachedAnnotation = new(LocatorManager, annotation, anchor, attachedAnchor!, attachmentLevel);
        DoAddAttachedAnnotation(attachedAnnotation);
        return AttachedAnnotationChangedEventArgs.Added(attachedAnnotation);
    }

    /// <summary>Detaches an anchor that was removed from an annotation.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="anchor">The anchor.</param>
    /// <returns>The change, or null when the anchor was not attached.</returns>
    private AttachedAnnotationChangedEventArgs? AnchorRemoved(Annotation annotation, AnnotationResource anchor)
    {
        foreach (var attachedAnnotation in _annotationMap.GetAttachedAnnotations(annotation.Id).ToArray())
        {
            if (attachedAnnotation.Anchor == anchor)
            {
                DoRemoveAttachedAnnotation(attachedAnnotation);
                return AttachedAnnotationChangedEventArgs.Deleted(attachedAnnotation);
            }
        }

        return null;
    }

    /// <summary>Resolves an anchor that was modified again.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="anchor">The anchor.</param>
    /// <returns>The change, or null when nothing changed.</returns>
    private AttachedAnnotationChangedEventArgs? AnchorModified(Annotation annotation, AnnotationResource anchor)
    {
        var newAttachedAnchor = FindAttachedAnchor(anchor, out var newAttachmentLevel);
        foreach (var attachedAnnotation in _annotationMap.GetAttachedAnnotations(annotation.Id).ToArray())
        {
            if (attachedAnnotation.Anchor != anchor)
            {
                continue;
            }

            if (newAttachmentLevel == AttachmentLevel.Unresolved)
            {
                DoRemoveAttachedAnnotation(attachedAnnotation);
                return AttachedAnnotationChangedEventArgs.Deleted(attachedAnnotation);
            }

            return ModifyAnchor(attachedAnnotation, newAttachedAnchor, newAttachmentLevel);
        }

        return AnchorAdded(annotation, anchor);
    }

    /// <summary>Records an attached annotation and stores it on its parent element.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    private void DoAddAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        var element = attachedAnnotation.Parent!;
        if (element.GetValue(AttachedAnnotationsProperty) is not List<IAttachedAnnotation> list)
        {
            list = [with(1)];
            element.SetValue(AttachedAnnotationsProperty, list);
        }

        list.Add(attachedAnnotation);
        _annotationMap.AddAttachedAnnotation(attachedAnnotation);
        FullyResolveAnchor(attachedAnnotation);
    }

    /// <summary>Forgets an attached annotation and removes it from its parent element.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    private void DoRemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        _annotationMap.RemoveAttachedAnnotation(attachedAnnotation);
        var element = attachedAnnotation.Parent;
        if (element?.GetValue(AttachedAnnotationsProperty) is not List<IAttachedAnnotation> list)
        {
            return;
        }

        _ = list.Remove(attachedAnnotation);
        if (list.Count > 0)
        {
            return;
        }

        element.ClearValue(AttachedAnnotationsProperty);
    }

    /// <summary>Sets the whole anchor of an attached annotation that resolved only in part.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    private void FullyResolveAnchor(IAttachedAnnotation attachedAnnotation)
    {
        if (attachedAnnotation.AttachmentLevel == AttachmentLevel.Full)
        {
            return;
        }

        // The whole anchor is wanted, also where it is beyond the text that the viewer shows.
        LocatorManager.SetClamping(false);
        object? fullAnchor;
        AttachmentLevel attachmentLevel;
        try
        {
            fullAnchor = FindAttachedAnchor(attachedAnnotation.Anchor, out attachmentLevel);
        }
        finally
        {
            LocatorManager.SetClamping(true);
        }

        if (attachmentLevel != AttachmentLevel.Full)
        {
            return;
        }

        ((AttachedAnnotation)attachedAnnotation).SetFullyAttachedAnchor(fullAnchor);
    }

    /// <summary>Resolves the first locator of an anchor that resolves.</summary>
    /// <param name="anchor">The anchor.</param>
    /// <param name="attachmentLevel">How much of the anchor resolved.</param>
    /// <returns>The resolved anchor, or null.</returns>
    private object? FindAttachedAnchor(AnnotationResource anchor, out AttachmentLevel attachmentLevel)
    {
        attachmentLevel = AttachmentLevel.Unresolved;
        foreach (var locator in anchor.ContentLocators)
        {
            var attachedAnchor = LocatorManager.FindAttachedAnchor(_root, null, locator, out attachmentLevel);
            if (attachedAnchor is not null)
            {
                return attachedAnchor;
            }
        }

        return null;
    }
}
