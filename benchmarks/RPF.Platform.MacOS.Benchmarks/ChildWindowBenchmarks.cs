// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using BenchmarkDotNet.Attributes;

namespace RPF.Platform.MacOS.Benchmarks;

/// <summary>Measures hidden source creation, attachment and disposal on the AppKit thread.</summary>
[InProcess]
public class ChildWindowBenchmarks
{
    /// <summary>Gets or sets whether to use default child coordinates.</summary>
    [Params(false, true)]
    public bool DefaultPosition { get; set; }

    /// <summary>Creates a hidden parent and child using the native source path.</summary>
    [Benchmark]
    public void CreateChild() => NSApplication.SharedApplication.InvokeOnMainThread(CreatePair);

    /// <summary>Runs the complete native lifecycle on the owner thread.</summary>
    private void CreatePair()
    {
        const int Width = 320;
        const int Height = 160;
        const int Offset = 12;
        using var parent = MacWindow.Create("Owner", Width, Height, show: false);
        var position = DefaultPosition ? NativeHwndSourceCreation.UseDefault : Offset;
        using var child = MacWindow.CreateSource(new(0, NativeHwndSourceCreation.ChildStyle, 0, position, position, Width, Height, "Child", parent.NativeHandle.ToInt64(), false, false));
    }
}
