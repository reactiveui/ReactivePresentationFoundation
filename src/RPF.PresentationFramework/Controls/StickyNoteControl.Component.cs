// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/StickyNote/StickyNoteAnnotations.cs.
using System.Windows.Annotations;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Component;
using MS.Internal.Controls.StickyNote;

namespace System.Windows.Controls;

/// <content>The annotation component interface of the sticky note: it holds one attached annotation, shows its anchor and is placed next to it.</content>
public sealed partial class StickyNoteControl
{
    /// <summary>The anchor of the note, the highlight of the anchored text with a bracket at each end, while the note is attached.</summary>
    private MarkedHighlightComponent? _anchor;

    /// <summary>The context the note is hosted in.</summary>
    private IPresentationContext? _presentationContext;

    /// <summary>The attached annotation of the note.</summary>
    private IAttachedAnnotation? _attachedAnnotation;

    /// <summary>The stacking order of the note among the notes.</summary>
    private int _stackOrder;

    /// <summary>Gets the attached annotation of the note, or null when the note is not attached to an annotation.</summary>
    internal IAttachedAnnotation? AttachedAnnotation => _attachedAnnotation;

    /// <summary>Gets or sets the offset of the note from its anchor point, which the adorner layer uses to place the note.</summary>
    internal TranslateTransform PositionTransform
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
            InvalidateTransform();
        }
    } = new(0, 0);

    /// <inheritdoc/>
    IList<IAttachedAnnotation> IAnnotationComponent.AttachedAnnotations => _attachedAnnotation is null ? [] : [_attachedAnnotation];

    /// <inheritdoc/>
    UIElement? IAnnotationComponent.AnnotatedElement => _attachedAnnotation?.Parent as UIElement;

    /// <inheritdoc/>
    IPresentationContext? IAnnotationComponent.PresentationContext { get => _presentationContext; set => _presentationContext = value; }

    /// <inheritdoc/>
    int IAnnotationComponent.ZOrder { get => _stackOrder; set => StackOrder = value; }

    /// <inheritdoc/>
    bool IAnnotationComponent.IsDirty
    {
        get => _anchor?.IsDirty ?? false;
        set
        {
            _anchor?.IsDirty = value;
            if (!value)
            {
                return;
            }

            InvalidateVisual();
        }
    }

    /// <inheritdoc/>
    void IAnnotationComponent.AddAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);
        if (_attachedAnnotation is not null)
        {
            throw new InvalidOperationException("A sticky note holds one attached annotation.");
        }

        SetAnnotation(attachedAnnotation);
    }

    /// <inheritdoc/>
    void IAnnotationComponent.RemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);
        if (!ReferenceEquals(attachedAnnotation, _attachedAnnotation))
        {
            throw new ArgumentException("The attached annotation is not the one of the note.", nameof(attachedAnnotation));
        }

        ClearAnnotation();
    }

    /// <inheritdoc/>
    void IAnnotationComponent.ModifyAttachedAnnotation(IAttachedAnnotation attachedAnnotation, object? previousAttachedAnchor, AttachmentLevel previousAttachmentLevel) =>
        throw new NotSupportedException("A sticky note does not modify an attached annotation.");

    /// <inheritdoc/>
    GeneralTransform? IAnnotationComponent.GetDesiredTransform(GeneralTransform transform)
    {
        if (_attachedAnnotation is null)
        {
            return null;
        }

        var anchor = _attachedAnnotation.AnchorPoint;
        if (double.IsInfinity(anchor.X) || double.IsInfinity(anchor.Y))
        {
            throw new InvalidOperationException("The anchor of the note has no position.");
        }

        if (double.IsNaN(anchor.X) || double.IsNaN(anchor.Y))
        {
            return null;
        }

        GeneralTransformGroup transformations = new();
        transformations.Children.Add(new TranslateTransform(anchor.X, anchor.Y));
        transformations.Children.Add(IsExpanded ? GetExpandedOffset() : new TranslateTransform(0, 0));
        transformations.Children.Add(transform);
        return transformations;
    }

    /// <summary>Sets the property that tells whether the mouse is over the anchor of the note.</summary>
    /// <param name="over">True when it is.</param>
    internal void SetMouseOverAnchor(bool over)
    {
        if (over == IsMouseOverAnchor)
        {
            return;
        }

        SetValue(IsMouseOverAnchorPropertyKey, over);
    }

    /// <summary>Takes over an attached annotation: its author, its anchor and the changes of its authors.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    private void SetAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        var noteAnnotation = new StickyNoteAnnotation(attachedAnnotation.Annotation);
        if (noteAnnotation.HasInkData && noteAnnotation.HasTextData)
        {
            throw new ArgumentException("StickyNoteControl cannot accept an Annotation that contains both ink strokes and text.", nameof(attachedAnnotation));
        }

        if (noteAnnotation.IsNewAnnotation)
        {
            // A note that has its resource of meta data is not new when its annotation is attached again.
            attachedAnnotation.Annotation.Cargos.Add(new(StickyNoteAnnotation.MetaResourceName));
        }

        _attachedAnnotation = attachedAnnotation;
        _noteAnnotation = noteAnnotation;
        attachedAnnotation.Annotation.CargoChanged += OnAnnotationUpdated;
        attachedAnnotation.Annotation.AuthorChanged += OnAuthorUpdated;
        _anchor = new(StickyNoteType == StickyNoteType.Ink ? InkSchemaName : TextSchemaName, this);
        _anchor.AddAttachedAnnotation(attachedAnnotation);
        UpdateNoteWithAnnotation(StickyNoteAnnotation.AllValues);

        // A note whose anchor does not start in the visible text is not shown.
        if ((attachedAnnotation.AttachmentLevel & AttachmentLevel.StartPortion) == 0)
        {
            SetValue(VisibilityProperty, Visibility.Collapsed);
            return;
        }

        SetValue(VisibilityProperty, Visibility.Visible);
        RequestBringIntoView += OnRequestBringIntoView;
    }

    /// <summary>Lets go of the attached annotation.</summary>
    private void ClearAnnotation()
    {
        _attachedAnnotation!.Annotation.CargoChanged -= OnAnnotationUpdated;
        _attachedAnnotation.Annotation.AuthorChanged -= OnAuthorUpdated;
        RequestBringIntoView -= OnRequestBringIntoView;
        GiveUpFocus();
        _anchor!.RemoveAttachedAnnotation(_attachedAnnotation);
        _anchor = null;
        _noteAnnotation = null;
        _attachedAnnotation = null;
    }

    /// <summary>Shows the authors again after they changed.</summary>
    /// <param name="sender">The annotation.</param>
    /// <param name="args">The change.</param>
    private void OnAuthorUpdated(object? sender, AnnotationAuthorChangedEventArgs args)
    {
        if (_attachedAnnotation is null || _isUpdatingAnnotation)
        {
            return;
        }

        UpdateAuthor();
    }

    /// <summary>Asks the host to place the note again.</summary>
    private void InvalidateTransform()
    {
        if (_presentationContext is null || _attachedAnnotation is null)
        {
            return;
        }

        _presentationContext.InvalidateTransform(this);
    }
}
