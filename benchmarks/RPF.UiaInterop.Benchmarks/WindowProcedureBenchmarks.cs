// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;
using RPF.Platform.Windows.Interop;

namespace RPF.UiaInterop.Benchmarks;

/// <summary>Measures how the shared window procedure finds the managed window of a native handle.</summary>
[SupportedOSPlatform("windows")]
public class WindowProcedureBenchmarks
{
    /// <summary>The edge of the hidden windows.</summary>
    private const int Side = 64;

    /// <summary>A private message (WM_APP + 1) that the window passes to the default handling.</summary>
    private const uint PrivateMessage = 0x8001;

    /// <summary>The title of the hidden windows.</summary>
    private const string Title = "RPF window procedure";

    /// <summary>The window that receives the messages.</summary>
    private WindowsWindow _window = null!;

    /// <summary>Creates the receiving window on the benchmark thread.</summary>
    [GlobalSetup]
    public void Setup() => _window = WindowsWindow.Create(Title, Side, Side, show: false);

    /// <summary>Sends one private message through the window procedure.</summary>
    /// <returns>The message result.</returns>
    [Benchmark]
    public nint SendPrivateMessage() => UnsafeNativeMethods.SendMessage(_window.Handle, PrivateMessage, 0, 0);

    /// <summary>Creates one hidden window and destroys it.</summary>
    [Benchmark]
    public void CreateAndDestroy()
    {
        using var window = WindowsWindow.Create(Title, Side, Side, show: false);
    }

    /// <summary>Destroys the receiving window.</summary>
    [GlobalCleanup]
    public void Cleanup() => _window.Dispose();
}
