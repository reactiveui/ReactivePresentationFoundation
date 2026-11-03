// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Annotations.Storage;

/// <summary>Holds the details of a change to the content of an annotation store.</summary>
public class StoreContentChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="StoreContentChangedEventArgs"/> class.</summary>
    /// <param name="action">The change that was made to the store.</param>
    /// <param name="annotation">The annotation whose content changed.</param>
    public StoreContentChangedEventArgs(StoreContentAction action, Annotation annotation)
    {
        Action = action;
        Annotation = annotation;
    }

    /// <summary>Gets the change that was made to the store.</summary>
    public StoreContentAction Action { get; }

    /// <summary>Gets the annotation whose content changed.</summary>
    public Annotation Annotation { get; }
}
