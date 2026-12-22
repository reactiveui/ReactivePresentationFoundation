// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Shell;
using AppKit;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Foundation;
using RPF.Platform.MacOS;

namespace RPF.Platform.MacOS.Benchmarks;

/// <summary>Measures an AppKit progress session including dispatch, view creation and cleanup.</summary>
[InProcess]
public class DockTileBenchmarks
{
    /// <summary>Gets or sets the number of progress updates before clearing the tile.</summary>
    [Params(1, 16)]
    public int Updates { get; set; }

    /// <summary>Runs the benchmark worker while the main thread serves AppKit.</summary>
    /// <param name="args">The BenchmarkDotNet arguments.</param>
    public static void Main(string[] args)
    {
        NSApplication.Init();
        var app = NSApplication.SharedApplication;
        app.ActivationPolicy = NSApplicationActivationPolicy.Regular;
        app.FinishLaunching();
        var run = Task.Run(() => BenchmarkSwitcher.FromAssembly(typeof(DockTileBenchmarks).Assembly).Run(args));
        const double Interval = 0.01;
        while (!run.IsCompleted)
        {
            using var pool = new NSAutoreleasePool();
            NSRunLoop.Main.RunUntil(NSDate.FromTimeIntervalSinceNow(Interval));
        }

        if (run.IsFaulted)
        {
            throw run.Exception;
        }
    }

    /// <summary>Creates and clears the real tile on the application thread.</summary>
    [Benchmark]
    public void ProgressSession() => NSApplication.SharedApplication.InvokeOnMainThread(ApplyProgress);

    /// <summary>Applies progress and releases the session before the controller.</summary>
    private void ApplyProgress()
    {
        using var controller = new MacDockTileController();
        using var session = new MacTaskbarSession(controller);
        for (var i = 1; i <= Updates; i++)
        {
            session.SetProgress(TaskbarItemProgressState.Normal, (double)i / Updates);
        }
    }
}
