// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/AttachedAnnotation.cs.
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;

namespace MS.Internal.Annotations;

/// <summary>An anchor of an annotation that was resolved in the content of a viewer.</summary>
internal interface IAttachedAnnotation : IAnchorInfo
{
    /// <summary>Gets the resolved anchor, which may cover only a part of the anchor of the annotation.</summary>
    object? AttachedAnchor { get; }

    /// <summary>Gets the whole resolved anchor.</summary>
    object? FullyAttachedAnchor { get; }

    /// <summary>Gets how much of the anchor resolved.</summary>
    AttachmentLevel AttachmentLevel { get; }

    /// <summary>Gets the element that the annotation is attached to.</summary>
    DependencyObject? Parent { get; }

    /// <summary>Gets the point that components of the annotation are placed at.</summary>
    Point AnchorPoint { get; }

    /// <summary>Gets the store that holds the annotation.</summary>
    AnnotationStore? Store { get; }

    /// <summary>Determines whether another object is the same anchor, which is never the case.</summary>
    /// <param name="o">The object.</param>
    /// <returns>False.</returns>
    bool IsAnchorEqual(object o);
}
