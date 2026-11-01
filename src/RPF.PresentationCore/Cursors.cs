// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides the predefined system cursors.</summary>
public static class Cursors
{
    /// <summary>Gets the application-starting cursor.</summary>
    public static Cursor AppStarting { get; } = Cursor.CreateSystem(nameof(AppStarting));

    /// <summary>Gets the standard arrow cursor.</summary>
    public static Cursor Arrow { get; } = Cursor.CreateSystem(nameof(Arrow));

    /// <summary>Gets the arrow cursor with a small crosshair.</summary>
    public static Cursor ArrowCD { get; } = Cursor.CreateSystem(nameof(ArrowCD));

    /// <summary>Gets the crosshair cursor.</summary>
    public static Cursor Cross { get; } = Cursor.CreateSystem(nameof(Cross));

    /// <summary>Gets the hand cursor.</summary>
    public static Cursor Hand { get; } = Cursor.CreateSystem(nameof(Hand));

    /// <summary>Gets the help cursor.</summary>
    public static Cursor Help { get; } = Cursor.CreateSystem(nameof(Help));

    /// <summary>Gets the text insertion cursor.</summary>
    public static Cursor IBeam { get; } = Cursor.CreateSystem(nameof(IBeam));

    /// <summary>Gets the not-allowed cursor.</summary>
    public static Cursor No { get; } = Cursor.CreateSystem(nameof(No));

    /// <summary>Gets the cursor that hides the pointer.</summary>
    public static Cursor None { get; } = Cursor.CreateSystem(nameof(None));

    /// <summary>Gets the pen cursor.</summary>
    public static Cursor Pen { get; } = Cursor.CreateSystem(nameof(Pen));

    /// <summary>Gets the cursor for scrolling in all directions.</summary>
    public static Cursor ScrollAll { get; } = Cursor.CreateSystem(nameof(ScrollAll));

    /// <summary>Gets the cursor for scrolling east.</summary>
    public static Cursor ScrollE { get; } = Cursor.CreateSystem(nameof(ScrollE));

    /// <summary>Gets the cursor for scrolling north.</summary>
    public static Cursor ScrollN { get; } = Cursor.CreateSystem(nameof(ScrollN));

    /// <summary>Gets the cursor for scrolling north-east.</summary>
    public static Cursor ScrollNE { get; } = Cursor.CreateSystem(nameof(ScrollNE));

    /// <summary>Gets the cursor for scrolling north and south.</summary>
    public static Cursor ScrollNS { get; } = Cursor.CreateSystem(nameof(ScrollNS));

    /// <summary>Gets the cursor for scrolling north-west.</summary>
    public static Cursor ScrollNW { get; } = Cursor.CreateSystem(nameof(ScrollNW));

    /// <summary>Gets the cursor for scrolling south.</summary>
    public static Cursor ScrollS { get; } = Cursor.CreateSystem(nameof(ScrollS));

    /// <summary>Gets the cursor for scrolling south-east.</summary>
    public static Cursor ScrollSE { get; } = Cursor.CreateSystem(nameof(ScrollSE));

    /// <summary>Gets the cursor for scrolling south-west.</summary>
    public static Cursor ScrollSW { get; } = Cursor.CreateSystem(nameof(ScrollSW));

    /// <summary>Gets the cursor for scrolling west.</summary>
    public static Cursor ScrollW { get; } = Cursor.CreateSystem(nameof(ScrollW));

    /// <summary>Gets the cursor for scrolling west and east.</summary>
    public static Cursor ScrollWE { get; } = Cursor.CreateSystem(nameof(ScrollWE));

    /// <summary>Gets the cursor for resizing in all directions.</summary>
    public static Cursor SizeAll { get; } = Cursor.CreateSystem(nameof(SizeAll));

    /// <summary>Gets the cursor for resizing north-east and south-west.</summary>
    public static Cursor SizeNESW { get; } = Cursor.CreateSystem(nameof(SizeNESW));

    /// <summary>Gets the cursor for resizing north and south.</summary>
    public static Cursor SizeNS { get; } = Cursor.CreateSystem(nameof(SizeNS));

    /// <summary>Gets the cursor for resizing north-west and south-east.</summary>
    public static Cursor SizeNWSE { get; } = Cursor.CreateSystem(nameof(SizeNWSE));

    /// <summary>Gets the cursor for resizing west and east.</summary>
    public static Cursor SizeWE { get; } = Cursor.CreateSystem(nameof(SizeWE));

    /// <summary>Gets the up-arrow cursor.</summary>
    public static Cursor UpArrow { get; } = Cursor.CreateSystem(nameof(UpArrow));

    /// <summary>Gets the busy cursor.</summary>
    public static Cursor Wait { get; } = Cursor.CreateSystem(nameof(Wait));
}
