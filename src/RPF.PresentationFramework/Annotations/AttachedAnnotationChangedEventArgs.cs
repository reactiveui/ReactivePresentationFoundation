// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/AttachedAnnotationChangedEventArgs.cs.
namespace MS.Internal.Annotations;

/// <summary>Describes the change of an attached annotation.</summary>
internal sealed class AttachedAnnotationChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="AttachedAnnotationChangedEventArgs"/> class.</summary>
    /// <param name="action">The change.</param>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <param name="previousAttachedAnchor">The anchor before a modification, or null.</param>
    /// <param name="previousAttachmentLevel">The attachment level before a modification.</param>
    private AttachedAnnotationChangedEventArgs(
        AttachedAnnotationAction action,
        IAttachedAnnotation attachedAnnotation,
        object? previousAttachedAnchor,
        AttachmentLevel previousAttachmentLevel)
    {
        Action = action;
        AttachedAnnotation = attachedAnnotation;
        PreviousAttachedAnchor = previousAttachedAnchor;
        PreviousAttachmentLevel = previousAttachmentLevel;
    }

    /// <summary>Gets the change.</summary>
    internal AttachedAnnotationAction Action { get; }

    /// <summary>Gets the attached annotation.</summary>
    internal IAttachedAnnotation AttachedAnnotation { get; }

    /// <summary>Gets the anchor before a modification, or null.</summary>
    internal object? PreviousAttachedAnchor { get; }

    /// <summary>Gets the attachment level before a modification.</summary>
    internal AttachmentLevel PreviousAttachmentLevel { get; }

    /// <summary>Creates the arguments for an added anchor.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <returns>The arguments.</returns>
    internal static AttachedAnnotationChangedEventArgs Added(IAttachedAnnotation attachedAnnotation) =>
        new(AttachedAnnotationAction.Added, attachedAnnotation, null, AttachmentLevel.Unresolved);

    /// <summary>Creates the arguments for a deleted anchor.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <returns>The arguments.</returns>
    internal static AttachedAnnotationChangedEventArgs Deleted(IAttachedAnnotation attachedAnnotation) =>
        new(AttachedAnnotationAction.Deleted, attachedAnnotation, null, AttachmentLevel.Unresolved);

    /// <summary>Creates the arguments for an anchor that resolved in loaded content.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <returns>The arguments.</returns>
    internal static AttachedAnnotationChangedEventArgs Loaded(IAttachedAnnotation attachedAnnotation) =>
        new(AttachedAnnotationAction.Loaded, attachedAnnotation, null, AttachmentLevel.Unresolved);

    /// <summary>Creates the arguments for an anchor whose content was unloaded.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <returns>The arguments.</returns>
    internal static AttachedAnnotationChangedEventArgs Unloaded(IAttachedAnnotation attachedAnnotation) =>
        new(AttachedAnnotationAction.Unloaded, attachedAnnotation, null, AttachmentLevel.Unresolved);

    /// <summary>Creates the arguments for an anchor that resolved to a different range.</summary>
    /// <param name="attachedAnnotation">The attached annotation, which has the new anchor.</param>
    /// <param name="previousAttachedAnchor">The anchor before the change.</param>
    /// <param name="previousAttachmentLevel">The attachment level before the change.</param>
    /// <returns>The arguments.</returns>
    internal static AttachedAnnotationChangedEventArgs Modified(IAttachedAnnotation attachedAnnotation, object? previousAttachedAnchor, AttachmentLevel previousAttachmentLevel) =>
        new(AttachedAnnotationAction.AnchorModified, attachedAnnotation, previousAttachedAnchor, previousAttachmentLevel);
}
