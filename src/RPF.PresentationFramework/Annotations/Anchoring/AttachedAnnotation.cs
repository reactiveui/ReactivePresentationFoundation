// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/AttachedAnnotation.cs.
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>An anchor of an annotation that was resolved in the content of a viewer.</summary>
internal sealed class AttachedAnnotation : IAttachedAnnotation
{
    /// <summary>The manager that resolved the anchor.</summary>
    private readonly LocatorManager _locatorManager;

    /// <summary>The resolved anchor.</summary>
    private object? _attachedAnchor;

    /// <summary>The whole anchor, when the resolved anchor is only a part of it.</summary>
    private object? _fullyAttachedAnchor;

    /// <summary>Gets how much of the anchor resolved.</summary>
    private AttachmentLevel _attachmentLevel;

    /// <summary>The public object last given for the whole resolved anchor, reused while it shows the same anchor.</summary>
    private object? _resolvedAnchor;

    /// <summary>The element the annotation is attached to.</summary>
    private DependencyObject? _parent;

    /// <summary>The processor of the kind of anchor.</summary>
    private SelectionProcessor? _selectionProcessor;

    /// <summary>The last point that was not infinite.</summary>
    private Point _cachedPoint;

    /// <summary>Initializes a new instance of the <see cref="AttachedAnnotation"/> class.</summary>
    /// <param name="manager">The manager that resolved the anchor.</param>
    /// <param name="annotation">The annotation.</param>
    /// <param name="anchor">The anchor resource.</param>
    /// <param name="attachedAnchor">The resolved anchor.</param>
    /// <param name="attachmentLevel">How much of the anchor resolved.</param>
    internal AttachedAnnotation(LocatorManager manager, Annotation annotation, AnnotationResource anchor, object attachedAnchor, AttachmentLevel attachmentLevel)
        : this(manager, annotation, anchor, attachedAnchor, attachmentLevel, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AttachedAnnotation"/> class with the element it is attached to.</summary>
    /// <param name="manager">The manager that resolved the anchor.</param>
    /// <param name="annotation">The annotation.</param>
    /// <param name="anchor">The anchor resource.</param>
    /// <param name="attachedAnchor">The resolved anchor.</param>
    /// <param name="attachmentLevel">How much of the anchor resolved.</param>
    /// <param name="parent">The element, or null to ask the processor of the anchor.</param>
    internal AttachedAnnotation(
        LocatorManager manager,
        Annotation annotation,
        AnnotationResource anchor,
        object attachedAnchor,
        AttachmentLevel attachmentLevel,
        DependencyObject? parent)
    {
        ArgumentNullException.ThrowIfNull(manager);
        _locatorManager = manager;
        Annotation = annotation;
        Anchor = anchor;
        Update(attachedAnchor, attachmentLevel, parent);
    }

    /// <summary>Gets the annotation.</summary>
    public Annotation Annotation { get; }

    /// <summary>Gets the anchor resource.</summary>
    public AnnotationResource Anchor { get; }

    /// <summary>Gets the resolved anchor.</summary>
    public object? AttachedAnchor => _attachedAnchor;

    /// <summary>Gets the whole resolved anchor as WPF gives it: an anchor in the text of a fixed document is a <see cref="TextAnchor"/> too.</summary>
    public object? ResolvedAnchor => _resolvedAnchor = TextAnchor.ToPublic(FullyAttachedAnchor, _resolvedAnchor);

    /// <summary>Gets the whole resolved anchor.</summary>
    public object? FullyAttachedAnchor => _attachmentLevel == AttachmentLevel.Full ? _attachedAnchor : _fullyAttachedAnchor;

    /// <summary>Gets how much of the anchor resolved.</summary>
    public AttachmentLevel AttachmentLevel => _attachmentLevel;

    /// <summary>Gets the element that the annotation is attached to.</summary>
    public DependencyObject? Parent => _parent;

    /// <summary>Gets the point that components of the annotation are placed at.</summary>
    public Point AnchorPoint
    {
        get
        {
            var pt = _selectionProcessor!.GetAnchorPoint(_attachedAnchor!);
            if (!double.IsInfinity(pt.X) && !double.IsInfinity(pt.Y))
            {
                _cachedPoint = pt;
            }

            return _cachedPoint;
        }
    }

    /// <summary>Gets the store that holds the annotation.</summary>
    public AnnotationStore? Store => _parent is not null ? AnnotationService.GetServiceCore(_parent)?.Store : null;

    /// <summary>Determines whether another object is the same anchor, which is never the case.</summary>
    /// <param name="o">The object.</param>
    /// <returns>False.</returns>
    public bool IsAnchorEqual(object o) => false;

    /// <summary>Replaces the resolved anchor.</summary>
    /// <param name="attachedAnchor">The resolved anchor.</param>
    /// <param name="attachmentLevel">How much of the anchor resolved.</param>
    /// <param name="parent">The element, or null to ask the processor of the anchor.</param>
    internal void Update(object attachedAnchor, AttachmentLevel attachmentLevel, DependencyObject? parent)
    {
        ArgumentNullException.ThrowIfNull(attachedAnchor);
        _attachedAnchor = attachedAnchor;
        _attachmentLevel = attachmentLevel;
        _selectionProcessor = _locatorManager.GetSelectionProcessor(attachedAnchor.GetType());
        _parent = parent ?? _selectionProcessor?.GetParent(attachedAnchor);
    }

    /// <summary>Sets the whole anchor, for a resolved anchor that is only a part of it.</summary>
    /// <param name="fullyAttachedAnchor">The whole anchor.</param>
    internal void SetFullyAttachedAnchor(object? fullyAttachedAnchor) => _fullyAttachedAnchor = fullyAttachedAnchor;
}
