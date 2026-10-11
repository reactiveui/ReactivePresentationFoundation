// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>Names the shapes of the cursor-shape-v1 protocol that the presentation framework uses.</summary>
internal static class CursorShapes
{
    /// <summary>Hides the cursor. It is not a protocol shape: the pointer is given no cursor surface.</summary>
    internal const uint Hidden = 0;

    /// <summary>The default arrow.</summary>
    internal const uint Default = 1;

    /// <summary>The help cursor.</summary>
    internal const uint Help = 3;

    /// <summary>The pointing hand.</summary>
    internal const uint Pointer = 4;

    /// <summary>The cursor for work in the background.</summary>
    internal const uint Progress = 5;

    /// <summary>The busy cursor.</summary>
    internal const uint Wait = 6;

    /// <summary>The crosshair.</summary>
    internal const uint Crosshair = 8;

    /// <summary>The text insertion cursor.</summary>
    internal const uint Text = 9;

    /// <summary>The cursor for an action that is not allowed.</summary>
    internal const uint NotAllowed = 15;

    /// <summary>The cursor for moving an object.</summary>
    internal const uint Move = 13;

    /// <summary>The north resize cursor.</summary>
    internal const uint NorthResize = 19;

    /// <summary>The north-east resize cursor.</summary>
    internal const uint NorthEastResize = 20;

    /// <summary>The north-west resize cursor.</summary>
    internal const uint NorthWestResize = 21;

    /// <summary>The south resize cursor.</summary>
    internal const uint SouthResize = 22;

    /// <summary>The south-east resize cursor.</summary>
    internal const uint SouthEastResize = 23;

    /// <summary>The south-west resize cursor.</summary>
    internal const uint SouthWestResize = 24;

    /// <summary>The west resize cursor.</summary>
    internal const uint WestResize = 25;

    /// <summary>The east resize cursor.</summary>
    internal const uint EastResize = 18;

    /// <summary>The cursor that resizes both east and west.</summary>
    internal const uint EastWestResize = 26;

    /// <summary>The cursor that resizes both north and south.</summary>
    internal const uint NorthSouthResize = 27;

    /// <summary>The cursor that resizes north-east and south-west.</summary>
    internal const uint NorthEastSouthWestResize = 28;

    /// <summary>The cursor that resizes north-west and south-east.</summary>
    internal const uint NorthWestSouthEastResize = 29;

    /// <summary>The cursor for scrolling in all directions.</summary>
    internal const uint AllScroll = 32;
}
