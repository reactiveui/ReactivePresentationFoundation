// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;
using RPF.Platform.Windows.Interop;
using RPF.Presentation;

namespace RPF.UiaInterop.Benchmarks;

/// <summary>Moves one hidden layered child between two native parent windows.</summary>
[SupportedOSPlatform("windows")]
public class ChildWindowBenchmarks
{
    /// <summary>The edge of the native test surfaces.</summary>
    private const int Side = 64;

    /// <summary>The width retained by the source clip.</summary>
    private const int VisibleWidth = 32;

    /// <summary>The top-level popup style.</summary>
    private const uint Popup = 0x80000000;

    /// <summary>The child window style.</summary>
    private const uint Child = 0x40000000;

    /// <summary>The extended layered style.</summary>
    private const uint Layered = 0x80000;

    /// <summary>The production child manager.</summary>
    private readonly WindowsChildWindows _manager = new(new Win32ChildApi());

    /// <summary>The original parent.</summary>
    private nint _first;

    /// <summary>The destination parent.</summary>
    private nint _second;

    /// <summary>The child moved between parents.</summary>
    private nint _child;

    /// <summary>Gets or sets whether the source host clips the child.</summary>
    [Params(false, true)]
    public bool Clipped { get; set; }

    /// <summary>Creates native windows on the benchmark thread.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _first = Create(Popup, 0, 0);
        _second = Create(Popup, 0, 0);
        _child = Create(Child, Layered, _first);
        if (_first == 0 || _second == 0 || _child == 0 ||
            _manager.Attach(_first, _child, null) != NativeChildAttachResult.Attached)
        {
            Cleanup();
            throw new InvalidOperationException("Unable to attach native benchmark child.");
        }
    }

    /// <summary>Applies the source clip and moves the child to the other parent.</summary>
    [Benchmark]
    public void Reparent()
    {
        if (Clipped)
        {
            _manager.SetClip(_child, 0, 0, VisibleWidth, Side);
        }

        _manager.Detach(_child);
        if (_manager.Attach(_second, _child, null) != NativeChildAttachResult.Attached)
        {
            throw new InvalidOperationException("Unable to reattach native child.");
        }

        (_first, _second) = (_second, _first);
    }

    /// <summary>Releases the three native windows.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _manager.Detach(_child);
        _ = UnsafeNativeMethods.DestroyWindow(_child);
        _ = UnsafeNativeMethods.DestroyWindow(_first);
        _ = UnsafeNativeMethods.DestroyWindow(_second);
    }

    /// <summary>Creates a hidden window.</summary>
    /// <param name="style">The base style.</param>
    /// <param name="extended">The extended style.</param>
    /// <param name="parent">The parent handle.</param>
    /// <returns>The new handle.</returns>
    private static nint Create(uint style, uint extended, nint parent) =>
        UnsafeNativeMethods.CreateWindowEx(extended, "STATIC", string.Empty, style, 0, 0, Side, Side, parent, 0, 0, 0);
}
