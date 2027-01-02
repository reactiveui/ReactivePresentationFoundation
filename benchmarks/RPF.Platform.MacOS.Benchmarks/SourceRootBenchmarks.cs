// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Interop;
using AppKit;
using BenchmarkDotNet.Attributes;

namespace RPF.Platform.MacOS.Benchmarks;

/// <summary>Measures the connection of a visual tree to an HwndSource.</summary>
[InProcess]
public class SourceRootBenchmarks
{
    /// <summary>The source that shows the trees.</summary>
    private HwndSource? _source;

    /// <summary>The trees that replace each other.</summary>
    private StackPanel[] _roots = [];

    /// <summary>The index of the tree to show next.</summary>
    private int _next;

    /// <summary>Gets or sets the number of elements in a tree.</summary>
    [Params(1, 1000)]
    public int Elements { get; set; }

    /// <summary>Creates the source and the trees on the application thread.</summary>
    [GlobalSetup]
    public void Setup() => NSApplication.SharedApplication.InvokeOnMainThread(Create);

    /// <summary>Closes the source on the application thread.</summary>
    [GlobalCleanup]
    public void Cleanup() => NSApplication.SharedApplication.InvokeOnMainThread(Release);

    /// <summary>Replaces the root of the source.</summary>
    [Benchmark]
    public void ConnectRoot() => NSApplication.SharedApplication.InvokeOnMainThread(Connect);

    /// <summary>Creates a hidden source.</summary>
    /// <returns>The source.</returns>
    private static HwndSource CreateSource()
    {
        const int Size = 200;
        return new(new HwndSourceParameters("Root", Size, Size) { WindowStyle = 0 });
    }

    /// <summary>Creates a hidden source and two trees.</summary>
    private void Create()
    {
        MacWpfBootstrap.Initialize();
        _source = CreateSource();
        _roots = [CreateTree(), CreateTree()];
    }

    /// <summary>Creates one tree.</summary>
    /// <returns>The root.</returns>
    private StackPanel CreateTree()
    {
        var root = new StackPanel();
        for (var index = 0; index < Elements; index++)
        {
            _ = root.Children.Add(new Border());
        }

        return root;
    }

    /// <summary>Shows the other tree.</summary>
    private void Connect()
    {
        _source!.RootVisual = _roots[_next];
        _next = 1 - _next;
    }

    /// <summary>Closes the source.</summary>
    private void Release() => _source?.Dispose();
}
