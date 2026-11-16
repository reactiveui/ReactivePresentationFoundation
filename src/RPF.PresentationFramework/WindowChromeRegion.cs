// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Names the part of a window with custom chrome that a point belongs to. This enumeration is an RPF addition to WPF.</summary>
public enum WindowChromeRegion
{
    /// <summary>The point belongs to the content of the window.</summary>
    Client = 0,

    /// <summary>The point belongs to the caption, which the user drags to move the window.</summary>
    Caption = 1,

    /// <summary>The point belongs to a resize border or to an element that starts a resize.</summary>
    ResizeBorder = 2,
}
