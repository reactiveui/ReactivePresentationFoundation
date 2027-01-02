// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using AppKit;
using CoreGraphics;
using ObjCRuntime;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Creates the events a pen tablet sends.</summary>
internal static partial class TabletEvents
{
    /// <summary>The mouse event field that names the kind of tablet data.</summary>
    private const int MouseSubtypeField = 7;

    /// <summary>The field with the number of the window that gets the event.</summary>
    private const int WindowNumberField = 51;

    /// <summary>The mouse event field with the pressure.</summary>
    private const int MousePressureField = 2;

    /// <summary>The tablet field with the pressure.</summary>
    private const int PressureField = 19;

    /// <summary>The tablet field with the horizontal tilt.</summary>
    private const int TiltXField = 20;

    /// <summary>The tablet field with the vertical tilt.</summary>
    private const int TiltYField = 21;

    /// <summary>The subtype of a mouse event with tablet data.</summary>
    private const long TabletPoint = 1;

    /// <summary>Creates a mouse event that carries the data of a pen.</summary>
    /// <param name="window">The window.</param>
    /// <param name="type">The event type.</param>
    /// <param name="left">The distance from the left edge of the client area.</param>
    /// <param name="top">The distance from the top edge of the client area.</param>
    /// <param name="pressure">The pressure from 0 to 1.</param>
    /// <param name="tilt">The tilt from -1 to 1.</param>
    /// <returns>The event.</returns>
    internal static NSEvent Point(NSWindow window, CGEventType type, double left, double top, double pressure, CGPoint tilt)
    {
        var content = window.ConvertRectToScreen(window.ContentView!.Frame);
        var screen = new CGPoint(content.X + left, MacWindow.PrimaryScreenHeight() - (content.Y + content.Height) + top);
        using var native = new CGEvent(null, type, screen, CGMouseButton.Left);
        NativeMethods.SetInteger(native.Handle, MouseSubtypeField, TabletPoint);
        NativeMethods.SetInteger(native.Handle, WindowNumberField, window.WindowNumber);
        NativeMethods.SetDouble(native.Handle, MousePressureField, pressure);
        NativeMethods.SetDouble(native.Handle, PressureField, pressure);
        NativeMethods.SetDouble(native.Handle, TiltXField, tilt.X);
        NativeMethods.SetDouble(native.Handle, TiltYField, tilt.Y);
        NativeMethods.SetWindowLocation(native.Handle, left, window.Frame.Height - content.Height + top);
        return NSEvent.Create(native)!;
    }

    /// <summary>Declares the Core Graphics functions that set event fields.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sets an integer field of an event.</summary>
        /// <param name="nativeEvent">The event.</param>
        /// <param name="field">The field.</param>
        /// <param name="value">The value.</param>
        [LibraryImport(Constants.CoreGraphicsLibrary, EntryPoint = "CGEventSetIntegerValueField")]
        internal static partial void SetInteger(nint nativeEvent, int field, long value);

        /// <summary>Sets a floating point field of an event.</summary>
        /// <param name="nativeEvent">The event.</param>
        /// <param name="field">The field.</param>
        /// <param name="value">The value.</param>
        [LibraryImport(Constants.CoreGraphicsLibrary, EntryPoint = "CGEventSetDoubleValueField")]
        internal static partial void SetDouble(nint nativeEvent, int field, double value);

        /// <summary>Sets the place of an event in its window, which the window server does for the events of a device.</summary>
        /// <param name="nativeEvent">The event.</param>
        /// <param name="left">The distance from the left edge of the window, the first of the two registers that pass the point.</param>
        /// <param name="top">The distance from the top edge of the window.</param>
        [LibraryImport(Constants.CoreGraphicsLibrary, EntryPoint = "CGEventSetWindowLocation")]
        internal static partial void SetWindowLocation(nint nativeEvent, double left, double top);
    }
}
