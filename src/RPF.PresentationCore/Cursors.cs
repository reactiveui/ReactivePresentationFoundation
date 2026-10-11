// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides the predefined system cursors.</summary>
public static class Cursors
{
    /// <summary>Gets the application-starting cursor.</summary>
    public static Cursor AppStarting { get; } = Cursor.CreateSystem(CursorType.AppStarting);

    /// <summary>Gets the standard arrow cursor.</summary>
    public static Cursor Arrow { get; } = Cursor.CreateSystem(CursorType.Arrow);

    /// <summary>Gets the arrow cursor with a small crosshair.</summary>
    public static Cursor ArrowCD { get; } = Cursor.CreateSystem(CursorType.ArrowCD);

    /// <summary>Gets the crosshair cursor.</summary>
    public static Cursor Cross { get; } = Cursor.CreateSystem(CursorType.Cross);

    /// <summary>Gets the hand cursor.</summary>
    public static Cursor Hand { get; } = Cursor.CreateSystem(CursorType.Hand);

    /// <summary>Gets the help cursor.</summary>
    public static Cursor Help { get; } = Cursor.CreateSystem(CursorType.Help);

    /// <summary>Gets the text insertion cursor.</summary>
    public static Cursor IBeam { get; } = Cursor.CreateSystem(CursorType.IBeam);

    /// <summary>Gets the not-allowed cursor.</summary>
    public static Cursor No { get; } = Cursor.CreateSystem(CursorType.No);

    /// <summary>Gets the cursor that hides the pointer.</summary>
    public static Cursor None { get; } = Cursor.CreateSystem(CursorType.None);

    /// <summary>Gets the pen cursor.</summary>
    public static Cursor Pen { get; } = Cursor.CreateSystem(CursorType.Pen);

    /// <summary>Gets the cursor for scrolling in all directions.</summary>
    public static Cursor ScrollAll { get; } = Cursor.CreateSystem(CursorType.ScrollAll);

    /// <summary>Gets the cursor for scrolling east.</summary>
    public static Cursor ScrollE { get; } = Cursor.CreateSystem(CursorType.ScrollE);

    /// <summary>Gets the cursor for scrolling north.</summary>
    public static Cursor ScrollN { get; } = Cursor.CreateSystem(CursorType.ScrollN);

    /// <summary>Gets the cursor for scrolling north-east.</summary>
    public static Cursor ScrollNE { get; } = Cursor.CreateSystem(CursorType.ScrollNE);

    /// <summary>Gets the cursor for scrolling north and south.</summary>
    public static Cursor ScrollNS { get; } = Cursor.CreateSystem(CursorType.ScrollNS);

    /// <summary>Gets the cursor for scrolling north-west.</summary>
    public static Cursor ScrollNW { get; } = Cursor.CreateSystem(CursorType.ScrollNW);

    /// <summary>Gets the cursor for scrolling south.</summary>
    public static Cursor ScrollS { get; } = Cursor.CreateSystem(CursorType.ScrollS);

    /// <summary>Gets the cursor for scrolling south-east.</summary>
    public static Cursor ScrollSE { get; } = Cursor.CreateSystem(CursorType.ScrollSE);

    /// <summary>Gets the cursor for scrolling south-west.</summary>
    public static Cursor ScrollSW { get; } = Cursor.CreateSystem(CursorType.ScrollSW);

    /// <summary>Gets the cursor for scrolling west.</summary>
    public static Cursor ScrollW { get; } = Cursor.CreateSystem(CursorType.ScrollW);

    /// <summary>Gets the cursor for scrolling west and east.</summary>
    public static Cursor ScrollWE { get; } = Cursor.CreateSystem(CursorType.ScrollWE);

    /// <summary>Gets the cursor for resizing in all directions.</summary>
    public static Cursor SizeAll { get; } = Cursor.CreateSystem(CursorType.SizeAll);

    /// <summary>Gets the cursor for resizing north-east and south-west.</summary>
    public static Cursor SizeNESW { get; } = Cursor.CreateSystem(CursorType.SizeNESW);

    /// <summary>Gets the cursor for resizing north and south.</summary>
    public static Cursor SizeNS { get; } = Cursor.CreateSystem(CursorType.SizeNS);

    /// <summary>Gets the cursor for resizing north-west and south-east.</summary>
    public static Cursor SizeNWSE { get; } = Cursor.CreateSystem(CursorType.SizeNWSE);

    /// <summary>Gets the cursor for resizing west and east.</summary>
    public static Cursor SizeWE { get; } = Cursor.CreateSystem(CursorType.SizeWE);

    /// <summary>Gets the up-arrow cursor.</summary>
    public static Cursor UpArrow { get; } = Cursor.CreateSystem(CursorType.UpArrow);

    /// <summary>Gets the busy cursor.</summary>
    public static Cursor Wait { get; } = Cursor.CreateSystem(CursorType.Wait);
}
