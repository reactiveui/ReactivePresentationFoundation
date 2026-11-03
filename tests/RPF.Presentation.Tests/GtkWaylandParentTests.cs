// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Tests validation and backend selection for GTK foreign parent imports.</summary>
[NotInParallel]
public sealed partial class GtkWaylandParentTests
{
    /// <summary>The internal import operation.</summary>
    private static readonly MethodInfo TrySetParent = typeof(FileDialog).Assembly
        .GetType("Microsoft.Win32.GtkWaylandParent", throwOnError: true)!
        .GetMethod(nameof(TrySetParent), BindingFlags.Static | BindingFlags.NonPublic)!;

    /// <summary>Invalid arguments are rejected before any native pointer is used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidArgumentsAreRejected()
    {
        await Assert.That(Invoke(nint.Zero, "handle")).IsFalse();
        await Assert.That(Invoke((nint)1, string.Empty)).IsFalse();
        await Assert.That(Invoke((nint)1, "handle\0suffix")).IsFalse();
        await Assert.That(Invoke((nint)1, null)).IsFalse();
    }

    /// <summary>An X11 GDK window is rejected before invoking the Wayland-only API.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task X11WindowIsNotImported()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1" || Environment.GetEnvironmentVariable("GDK_BACKEND") != "x11")
        {
            Skip.Test("Run on an isolated Linux X11 display with GDK_BACKEND=x11 and RPF_FILE_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        await Assert.That(NativeMethods.Initialize(nint.Zero, nint.Zero)).IsNotEqualTo(0);
        var widget = NativeMethods.CreateWindow(0);
        await Assert.That(widget).IsNotEqualTo(nint.Zero);
        try
        {
            await Assert.That(Invoke(widget, "foreign-handle")).IsFalse();
        }
        finally
        {
            NativeMethods.Destroy(widget);
        }
    }

    /// <summary>Invokes the internal importer.</summary>
    /// <param name="widget">The widget pointer.</param>
    /// <param name="handle">The exported handle.</param>
    /// <returns>Whether the import succeeded.</returns>
    private static bool Invoke(nint widget, string? handle) => (bool)TrySetParent.Invoke(null, [widget, handle])!;

    /// <summary>Contains the GTK test interop.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Initializes GTK when a display is available.</summary>
        /// <param name="argc">The optional argument count.</param>
        /// <param name="argv">The optional arguments.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_init_check")]
        internal static partial int Initialize(nint argc, nint argv);

        /// <summary>Creates a GTK window.</summary>
        /// <param name="type">The window type.</param>
        /// <returns>The GTK widget.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_new")]
        internal static partial nint CreateWindow(int type);

        /// <summary>Destroys the GTK widget.</summary>
        /// <param name="widget">The GTK widget.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_destroy")]
        internal static partial void Destroy(nint widget);
    }
}
