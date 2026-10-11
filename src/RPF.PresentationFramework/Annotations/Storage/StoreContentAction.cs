// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Annotations.Storage;

/// <summary> Specifies the actions performed on an <c>System.Windows.Annotations.Annotation</c> in an <c>System.Windows.Annotations.Storage.AnnotationStore</c> . </summary>
public enum StoreContentAction
{
    /// <summary> The <c>System.Windows.Annotations.Annotation</c> was added to the store. </summary>
    Added = 0,

    /// <summary> The <c>System.Windows.Annotations.Annotation</c> was deleted from the store. </summary>
    Deleted = 1,
}
