// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Automation;

/// <summary>How a value that a provider returns is turned into the value the client API returns.</summary>
internal enum PropertyKind
{
    /// <summary>The value is returned as it is.</summary>
    None,

    /// <summary>Four numbers become a rectangle.</summary>
    Rect,

    /// <summary>Two numbers become a point.</summary>
    Point,

    /// <summary>A number becomes a control type.</summary>
    ControlType,

    /// <summary>A locale identifier becomes a culture.</summary>
    Culture,

    /// <summary>A provider becomes an element.</summary>
    Element,

    /// <summary>An array of providers becomes an array of elements.</summary>
    ElementArray,

    /// <summary>A number becomes an orientation.</summary>
    Orientation,

    /// <summary>A number becomes a row or column major order.</summary>
    RowOrColumnMajor,

    /// <summary>A number becomes a toggle state.</summary>
    ToggleState,

    /// <summary>A number becomes a window interaction state.</summary>
    WindowInteractionState,

    /// <summary>A number becomes a window visual state.</summary>
    WindowVisualState,

    /// <summary>A number becomes an expand collapse state.</summary>
    ExpandCollapseState,

    /// <summary>A number becomes a dock position.</summary>
    DockPosition,
}
