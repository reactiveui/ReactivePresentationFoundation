// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/AttachedAnnotationChangedEventArgs.cs.
namespace MS.Internal.Annotations;

/// <summary>The change of the set of anchors that are attached to content.</summary>
internal enum AttachedAnnotationAction
{
    /// <summary>An anchor was added to an annotation that is loaded.</summary>
    Added,

    /// <summary>An annotation or an anchor was deleted.</summary>
    Deleted,

    /// <summary>The anchor of an annotation resolved in content that was loaded.</summary>
    Loaded,

    /// <summary>The content of an anchor was unloaded.</summary>
    Unloaded,

    /// <summary>The anchor of an attached annotation was resolved again to a different range.</summary>
    AnchorModified,
}
