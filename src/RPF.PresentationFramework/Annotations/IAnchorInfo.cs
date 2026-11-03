// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Annotations;

/// <summary>Describes the anchor of an annotation and the object that the anchor resolves to.</summary>
public interface IAnchorInfo
{
    /// <summary>Gets the anchor resource.</summary>
    AnnotationResource Anchor { get; }

    /// <summary>Gets the annotation that the anchor belongs to.</summary>
    Annotation Annotation { get; }

    /// <summary>Gets the object that the anchor resolves to, or null when it is not resolved.</summary>
    object? ResolvedAnchor { get; }
}
