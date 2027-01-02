// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using BenchmarkDotNet.Attributes;
using CoreGraphics;
using ObjCRuntime;

namespace RPF.Platform.MacOS.Benchmarks;

/// <summary>Measures pointer events that AppKit delivers to a window, with and without a hosted view.</summary>
[InProcess]
public class PointerEventBenchmarks
{
    /// <summary>The pointer moves in one operation.</summary>
    private const int Moves = 64;

    /// <summary>The window that receives the events.</summary>
    private MacWindow? _window;

    /// <summary>The view that stands for the child of an HwndHost.</summary>
    private NSView? _hosted;

    /// <summary>The event that is posted again for every move.</summary>
    private NSEvent? _move;

    /// <summary>Gets or sets whether the window hosts a view.</summary>
    [Params(false, true)]
    public bool HostsView { get; set; }

    /// <summary>Creates the window on the application thread.</summary>
    [GlobalSetup]
    public void Setup() => NSApplication.SharedApplication.InvokeOnMainThread(Create);

    /// <summary>Closes the window on the application thread.</summary>
    [GlobalCleanup]
    public void Cleanup() => NSApplication.SharedApplication.InvokeOnMainThread(Release);

    /// <summary>Posts the moves and lets the window read them.</summary>
    [Benchmark(OperationsPerInvoke = Moves)]
    public void MovePointer() => NSApplication.SharedApplication.InvokeOnMainThread(PostMoves);

    /// <summary>Creates the view that stands for the child of an HwndHost.</summary>
    /// <returns>The view.</returns>
    private static NSView CreateHostedView()
    {
        const int HostedSize = 100;
        return new(new CGRect(0, 0, HostedSize, HostedSize)) { WantsLayer = true };
    }

    /// <summary>Creates the window, the hosted view and the event.</summary>
    private void Create()
    {
        const int Width = 400;
        const int Height = 300;
        const int PointerX = 250;
        const int PointerY = 50;
        _window = MacWindow.Create("Events", Width, Height);
        var native = Runtime.GetNSObject<NSWindow>(_window.NativeHandle)!;
        if (HostsView)
        {
            _hosted = CreateHostedView();
            native.ContentView!.AddSubview(_hosted);
        }

        _move = NSEvent.MouseEvent(NSEventType.MouseMoved, new(PointerX, PointerY), 0, 0, native.WindowNumber, null, 0, 0, 0);
    }

    /// <summary>Queues the events and drains them as the dispatcher does.</summary>
    private void PostMoves()
    {
        var application = NSApplication.SharedApplication;
        for (var index = 0; index < Moves; index++)
        {
            application.PostEvent(_move!, false);
        }

        MacWindow.PumpEvents();
    }

    /// <summary>Releases the event, the hosted view and the window.</summary>
    private void Release()
    {
        _move?.Dispose();
        _hosted?.RemoveFromSuperview();
        _hosted?.Dispose();
        _window?.Dispose();
    }
}
