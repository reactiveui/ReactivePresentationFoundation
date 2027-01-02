// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using BenchmarkDotNet.Attributes;
using WindowState = System.Windows.WindowState;

namespace RPF.Platform.MacOS.Benchmarks;

/// <summary>Measures size and state changes of a window, with and without a child source inside it.</summary>
[InProcess]
public class WindowGeometryBenchmarks
{
    /// <summary>The normal window width.</summary>
    private const int Width = 400;

    /// <summary>The normal window height.</summary>
    private const int Height = 300;

    /// <summary>The window that changes.</summary>
    private MacWindow? _window;

    /// <summary>The child source inside the window.</summary>
    private MacWindow? _child;

    /// <summary>Whether the next change makes the window larger.</summary>
    private bool _larger;

    /// <summary>Gets or sets whether the window has a child source.</summary>
    [Params(false, true)]
    public bool HasChild { get; set; }

    /// <summary>Creates the hidden window on the application thread.</summary>
    [GlobalSetup]
    public void Setup() => NSApplication.SharedApplication.InvokeOnMainThread(Create);

    /// <summary>Closes the windows on the application thread.</summary>
    [GlobalCleanup]
    public void Cleanup() => NSApplication.SharedApplication.InvokeOnMainThread(Release);

    /// <summary>Changes the outer size, which also places the child.</summary>
    [Benchmark]
    public void Resize() => NSApplication.SharedApplication.InvokeOnMainThread(ChangeSize);

    /// <summary>Reads the state, as the window does after every native event.</summary>
    /// <returns>The state.</returns>
    [Benchmark]
    public WindowState ReadState()
    {
        var state = WindowState.Normal;
        NSApplication.SharedApplication.InvokeOnMainThread(() => state = _window!.State());
        return state;
    }

    /// <summary>Creates the window and its child.</summary>
    private void Create()
    {
        const int ChildSize = 80;
        const int Offset = 12;
        _window = MacWindow.Create("Geometry", Width, Height, show: false);
        if (HasChild)
        {
            _child = MacWindow.CreateSource(new(0, NativeHwndSourceCreation.ChildStyle, 0, Offset, Offset, ChildSize, ChildSize, "Child", _window.NativeHandle.ToInt64(), false, false));
        }
    }

    /// <summary>Closes the child before its parent.</summary>
    private void Release()
    {
        _child?.Dispose();
        _window?.Dispose();
    }

    /// <summary>Alternates between two sizes.</summary>
    private void ChangeSize()
    {
        const int Growth = 50;
        _larger = !_larger;
        var growth = _larger ? Growth : 0;
        _window!.SetRequestedSize(Width + growth, Height + growth);
    }
}
