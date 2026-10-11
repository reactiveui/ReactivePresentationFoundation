// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Component/IAnnotationComponent.cs.
namespace MS.Internal.Annotations.Component;

/// <summary>What the annotation framework needs of the components that it creates: they show attached annotations and are hosted in a presentation context.</summary>
internal interface IAnnotationComponent
{
    /// <summary>Gets a copy of the list of attached annotations that the component holds.</summary>
    IList<IAttachedAnnotation> AttachedAnnotations { get; }

    /// <summary>Gets or sets the context the component is hosted in.</summary>
    IPresentationContext? PresentationContext { get; set; }

    /// <summary>Gets or sets the z-order of the component among the components of the same z-level.</summary>
    int ZOrder { get; set; }

    /// <summary>Gets or sets a value indicating whether the content of the annotated element changed and the component has to update how it looks.</summary>
    bool IsDirty { get; set; }

    /// <summary>Gets the element that the component is attached to.</summary>
    UIElement? AnnotatedElement { get; }

    /// <summary>Gives the component a chance to place itself differently from the annotated element, which is called whenever the layout changes.</summary>
    /// <param name="transform">The transform to the annotated element.</param>
    /// <returns>The transform to the component, or null to use the transform to the annotated element.</returns>
    GeneralTransform? GetDesiredTransform(GeneralTransform transform);

    /// <summary>Adds an attached annotation to the component.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    void AddAttachedAnnotation(IAttachedAnnotation attachedAnnotation);

    /// <summary>Removes an attached annotation from the component.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    void RemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation);

    /// <summary>Tells the component that the anchor of an attached annotation that it holds changed.</summary>
    /// <param name="attachedAnnotation">The attached annotation after the change.</param>
    /// <param name="previousAttachedAnchor">The anchor before the change.</param>
    /// <param name="previousAttachmentLevel">The attachment level before the change.</param>
    void ModifyAttachedAnnotation(IAttachedAnnotation attachedAnnotation, object? previousAttachedAnchor, AttachmentLevel previousAttachmentLevel);
}
