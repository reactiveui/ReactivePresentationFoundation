// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Annotations;

/// <summary>Holds the details of a change to the authors of an annotation.</summary>
public sealed class AnnotationAuthorChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="AnnotationAuthorChangedEventArgs"/> class.</summary>
    /// <param name="annotation">The annotation whose authors changed.</param>
    /// <param name="action">The change that was made.</param>
    /// <param name="author">The author that was changed.</param>
    public AnnotationAuthorChangedEventArgs(Annotation annotation, AnnotationAction action, object author)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        if (action is < AnnotationAction.Added or > AnnotationAction.Modified)
        {
            throw new InvalidEnumArgumentException(nameof(action), (int)action, typeof(AnnotationAction));
        }

        Annotation = annotation;
        Action = action;
        Author = author;
    }

    /// <summary>Gets the change that was made.</summary>
    public AnnotationAction Action { get; }

    /// <summary>Gets the annotation whose authors changed.</summary>
    public Annotation Annotation { get; }

    /// <summary>Gets the author that was changed.</summary>
    public object Author { get; }
}
