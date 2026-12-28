// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using Microsoft.Win32;

namespace RPF.GtkSidebar.Benchmarks;

/// <summary>Measures complete GTK 3 asynchronous population on an isolated Linux display.</summary>
public class SidebarBenchmarks
{
    /// <summary>Shortcut count of the mixed sidebar fixture.</summary>
    private const int Count = 4;

    /// <summary>Native directory descriptors reused across iterations.</summary>
    private readonly nint[] _files = new nint[Count];

    /// <summary>The isolated local directory.</summary>
    private DirectoryInfo _root = null!;

    /// <summary>Gets or sets whether to install RPF's shortcut order handler.</summary>
    [Params(false, true)]
    public bool Ordered { get; set; }

    /// <summary>Initializes the GTK owner and shortcut directories.</summary>
    [GlobalSetup]
    public void Setup()
    {
        if (!OperatingSystem.IsLinux() || NativeMethods.Initialize(0, 0) == 0)
        {
            throw new InvalidOperationException("Run on Linux with a GTK 3 display.");
        }

        _root = Directory.CreateTempSubdirectory("rpf-sidebar-");
        for (var i = 0; i < Count; i++)
        {
            _files[i] = NativeMethods.CreateFolderFile(_root.CreateSubdirectory($"place-{i}").FullName);
        }
    }

    /// <summary>Registers shortcuts and waits until all their rows are present.</summary>
    [Benchmark]
    public void Populate()
    {
        var sidebar = NativeMethods.SinkSidebar(NativeMethods.CreateSidebar());
        try
        {
            var list = GtkShortcutOrder.Find(sidebar, NativeMethods.SidebarListType());
            if (Ordered)
            {
                GtkShortcutOrder.Attach(sidebar);
            }

            for (var i = 0; i < Count; i++)
            {
                NativeMethods.RegisterPlace(sidebar, _files[i]);
            }

            const int TimeoutMilliseconds = 5000;
            var end = Environment.TickCount64 + TimeoutMilliseconds;
            do
            {
                while (NativeMethods.EventsPending() != 0)
                {
                    _ = NativeMethods.Iterate(0);
                }

                if (Complete(list))
                {
                    return;
                }
            }
            while (Environment.TickCount64 < end);
            throw new TimeoutException("GTK did not populate the sidebar.");
        }
        finally
        {
            NativeMethods.Destroy(sidebar);
            NativeMethods.UnrefParent(sidebar);
        }
    }

    /// <summary>Releases fixture files.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var file in _files)
        {
            NativeMethods.UnrefParent(file);
        }

        _root.Delete(recursive: true);
    }

    /// <summary>Checks the newly created directory rows in list order.</summary>
    /// <param name="list">The sidebar list.</param>
    /// <returns>Whether all shortcut queries completed.</returns>
    private bool Complete(nint list)
    {
        var count = 0;
        var ordered = true;
        for (var i = 0;; i++)
        {
            var row = NativeMethods.SidebarRowAt(list, i);
            if (row == 0)
            {
                if (count == Count && Ordered && !ordered)
                {
                    throw new InvalidOperationException("GTK displayed an unexpected shortcut order.");
                }

                return count == Count;
            }

            NativeMethods.ReadUri(row, "uri", out var uri, 0);
            try
            {
                var path = Marshal.PtrToStringUTF8(uri);
                if (path?.Contains(_root.FullName, StringComparison.Ordinal) == true)
                {
                    ordered &= path[^1] - '0' == count;
                    count++;
                }
            }
            finally
            {
                NativeMethods.Free(uri);
            }
        }
    }
}
