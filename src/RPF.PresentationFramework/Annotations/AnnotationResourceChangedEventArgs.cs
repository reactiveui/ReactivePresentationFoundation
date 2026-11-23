// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Annotations;

/// <summary>Holds the details of a change to the anchors or cargo of an annotation.</summary>
public sealed class AnnotationResourceChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="AnnotationResourceChangedEventArgs"/> class.</summary>
    /// <param name="annotation">The annotation whose resources changed.</param>
    /// <param name="action">The change that was made.</param>
    /// <param name="resource">The resource that was changed.</param>
    public AnnotationResourceChangedEventArgs(Annotation annotation, AnnotationAction action, AnnotationResource resource)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        if (action is < AnnotationAction.Added or > AnnotationAction.Modified)
        {
            throw new InvalidEnumArgumentException(nameof(action), (int)action, typeof(AnnotationAction));
        }

        Annotation = annotation;
        Action = action;
        Resource = resource;
    }

    /// <summary>Gets the change that was made.</summary>
    public AnnotationAction Action { get; }

    /// <summary>Gets the annotation whose resources changed.</summary>
    public Annotation Annotation { get; }

    /// <summary>Gets the resource that was changed.</summary>
    public AnnotationResource Resource { get; }
}
