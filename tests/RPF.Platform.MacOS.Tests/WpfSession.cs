// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Interop;
using System.Windows.Threading;
using AppKit;
using CoreGraphics;
using Foundation;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Runs WPF windows over the AppKit backend on the main thread of the test host.</summary>
internal static class WpfSession
{
    /// <summary>How long a native change may take.</summary>
    private const int TimeoutMilliseconds = 5000;

    /// <summary>The pause between two turns of the event loop.</summary>
    private const double TurnSeconds = 0.005;

    /// <summary>The application that owns the windows of every test.</summary>
    private static Application? _application;

    /// <summary>Gets the application after installing the AppKit services, which happens once.</summary>
    internal static Application Application
    {
        get
        {
            if (_application is not null)
            {
                return _application;
            }

            MacWpfBootstrap.Initialize();
            _application = new() { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            PresentationRuntime.ActivateApplication(_application);
            return _application;
        }
    }

    /// <summary>Shows a window and runs the event loop until its first layout is complete.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The Cocoa window.</returns>
    internal static NSWindow Show(Window window)
    {
        _ = Application;
        window.Show();
        Pump();
        return Native(window);
    }

    /// <summary>Gets the Cocoa window of a shown window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The Cocoa window.</returns>
    internal static NSWindow Native(Window window) => MacWindow.FromNativeHandle(new WindowInteropHelper(window).Handle)!.CocoaWindow;

    /// <summary>Runs a few turns of the event loop.</summary>
    internal static void Pump()
    {
        const int Turns = 10;
        for (var turn = 0; turn < Turns; turn++)
        {
            Turn();
        }
    }

    /// <summary>Runs the event loop until a condition holds or the time is over.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>Whether the condition holds.</returns>
    internal static bool PumpUntil(Func<bool> condition)
    {
        var start = Stopwatch.GetTimestamp();
        while (!condition())
        {
            if (Stopwatch.GetElapsedTime(start).TotalMilliseconds > TimeoutMilliseconds)
            {
                return false;
            }

            Turn();
        }

        return true;
    }

    /// <summary>Queues a mouse event for a window without moving the pointer of the user.</summary>
    /// <param name="window">The window.</param>
    /// <param name="type">The event type.</param>
    /// <param name="left">The distance from the left edge of the client area.</param>
    /// <param name="top">The distance from the top edge of the client area.</param>
    internal static void PostMouse(NSWindow window, NSEventType type, double left, double top)
    {
        var location = new CGPoint(left, window.ContentView!.Frame.Height - top);
        var mouse = NSEvent.MouseEvent(type, location, 0, NSProcessInfo.ProcessInfo.SystemUptime, window.WindowNumber, null, 0, 1, 1);
        NSApplication.SharedApplication.PostEvent(mouse, atStart: false);
    }

    /// <summary>Queues the press and the release of a key that types one character.</summary>
    /// <param name="window">The window.</param>
    /// <param name="text">The character.</param>
    /// <param name="code">The key code.</param>
    internal static void PostKey(NSWindow window, string text, ushort code)
    {
        foreach (var type in (ReadOnlySpan<NSEventType>)[NSEventType.KeyDown, NSEventType.KeyUp])
        {
            var key = NSEvent.KeyEvent(type, default, 0, NSProcessInfo.ProcessInfo.SystemUptime, window.WindowNumber, null!, text, text, false, code);
            NSApplication.SharedApplication.PostEvent(key, atStart: false);
        }
    }

    /// <summary>Handles waiting native events, dispatcher work and window updates once.</summary>
    private static void Turn()
    {
        using var pool = new NSAutoreleasePool();
        _ = NSRunLoop.Main.RunUntil(NSRunLoopMode.Default, NSDate.FromTimeIntervalSinceNow(TurnSeconds));
        PresentationRuntime.PumpApplicationWindows();
        Dispatcher.CurrentDispatcher.Pump();
    }
}
