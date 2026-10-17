// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Annotations;

/// <summary> Specifies the actions that occur with <c>System.Windows.Annotations.Annotation</c> author, anchor, and cargo resources. </summary>
public enum AnnotationAction
{
    /// <summary> The component was added to the annotation. </summary>
    Added = 0,

    /// <summary> The component was removed from the annotation. </summary>
    Removed = 1,

    /// <summary> The component was modified within the annotation. </summary>
    Modified = 2,
}
