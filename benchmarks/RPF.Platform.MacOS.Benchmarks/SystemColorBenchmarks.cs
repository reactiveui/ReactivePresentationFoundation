// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using BenchmarkDotNet.Attributes;
using Foundation;

namespace RPF.Platform.MacOS.Benchmarks;

/// <summary>Measures how an application follows a change of the system colors.</summary>
[InProcess]
public class SystemColorBenchmarks
{
    /// <summary>The notification that AppKit sends for a new accent or highlight color.</summary>
    private static readonly NSString ColorsChanged = new("NSSystemColorsDidChangeNotification");

    /// <summary>Installs the macOS services on the application thread.</summary>
    [GlobalSetup]
    public void Setup() => NSApplication.SharedApplication.InvokeOnMainThread(MacWpfBootstrap.Initialize);

    /// <summary>Sends the notification of the system and handles it.</summary>
    [Benchmark]
    public void ColorsChange() => NSApplication.SharedApplication.InvokeOnMainThread(
        static () => NSNotificationCenter.DefaultCenter.PostNotificationName(ColorsChanged, null));
}
