// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Describes the outcome of attaching a native child window to the native window of a presentation host. This type is an RPF addition to WPF.</summary>
public enum NativeChildAttachResult
{
    /// <summary>The child window is attached and its messages reach the hook.</summary>
    Attached,

    /// <summary>The handle does not identify a live native window.</summary>
    NotAWindow,

    /// <summary>The native window is not a child window.</summary>
    NotAChildWindow,

    /// <summary>The native window is a child of a window other than the parent it was built for.</summary>
    WrongParent,
}
