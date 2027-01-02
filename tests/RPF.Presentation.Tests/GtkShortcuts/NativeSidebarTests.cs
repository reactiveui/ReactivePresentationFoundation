// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace GtkSidebarOrdering;

/// <summary>Exercises the production callbacks against a GTK 3 chooser on an isolated display.</summary>
[NotInParallel]
public sealed class NativeSidebarTests
{
    /// <summary>The GTK folder selection action.</summary>
    private const int SelectFolder = 2;

    /// <summary>Maximum time for asynchronous GTK metadata and navigation.</summary>
    private const int TimeoutMilliseconds = 10_000;

    /// <summary>Registers real shortcuts, rebuilds the native list and activates the second row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RebuiltSidebarPreservesRegistrationAndNavigation()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_GTK_SIDEBAR_TESTS") != "1")
        {
            Skip.Test("Requires an isolated GTK 3 display and private XDG directories.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-sidebar-live-");
        try
        {
            string[] paths = ["z-first", "a-second %", "m-third-λ", "b-fourth"];
            for (var i = 0; i < paths.Length; i++)
            {
                paths[i] = root.CreateSubdirectory(paths[i]).FullName;
            }

            var (before, after, current) = Observe(paths);
            for (var i = 0; i < paths.Length; i++)
            {
                await Assert.That(before[i]).IsEqualTo(paths[i]);
                await Assert.That(after[i]).IsEqualTo(paths[i]);
            }

            await Assert.That(current).IsEqualTo(paths[1]);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Keeps every GTK interaction on the initiating thread.</summary>
    /// <param name="paths">The application shortcuts.</param>
    /// <returns>Displayed rows and the actual navigation result.</returns>
    private static (string[] Before, string[] After, string? Current) Observe(string[] paths)
    {
        if (NativeMethods.Initialize(0, 0) == 0)
        {
            throw new InvalidOperationException("GTK could not initialize the isolated display.");
        }

        var dialog = NativeMethods.CreateFileDialog("Sidebar navigation", 0, SelectFolder, 0);
        try
        {
            GtkShortcutOrder.Attach(dialog);
            foreach (var path in paths)
            {
                GtkShortcutInstaller.Install(dialog, path, NativeMethods.AddShortcut, NativeMethods.FreeError);
            }

            NativeMethods.ShowAll(dialog);
            var sidebar = GtkShortcutOrder.Find(dialog, NativeMethods.SidebarType());
            var list = GtkShortcutOrder.Find(sidebar, NativeMethods.SidebarListType());
            if (sidebar == 0 || list == 0)
            {
                throw new InvalidOperationException("No GTK sidebar list.");
            }

            var before = ReadRows(list, paths, out _);
            NativeMethods.ShowDesktop(sidebar, NativeMethods.ShowDesktop(sidebar) == 0 ? 1 : 0);
            var after = ReadRows(list, paths, out var target);
            NativeMethods.SelectSidebarRow(list, target);
            NativeMethods.ActivateRow(list, "row-activated", target);
            var deadline = Environment.TickCount64 + TimeoutMilliseconds;
            string? current;
            do
            {
                _ = NativeMethods.Iterate(0);
                current = TakeString(NativeMethods.GetCurrentFolder(dialog));
            }
            while (current != paths[1] && Environment.TickCount64 < deadline);
            return (before, after, current);
        }
        finally
        {
            NativeMethods.Destroy(dialog);
        }
    }

    /// <summary>Reads all application rows in display order once present.</summary>
    /// <param name="list">The GTK list.</param>
    /// <param name="paths">The expected shortcut paths.</param>
    /// <param name="target">The second displayed shortcut.</param>
    /// <returns>The actual path order.</returns>
    private static string[] ReadRows(nint list, string[] paths, out nint target)
    {
        var deadline = Environment.TickCount64 + TimeoutMilliseconds;
        var result = new string[paths.Length];
        target = 0;
        do
        {
            _ = NativeMethods.Iterate(0);
            var count = 0;
            for (var i = 0; count < paths.Length; i++)
            {
                var row = NativeMethods.SidebarRowAt(list, i);
                if (row == 0)
                {
                    break;
                }

                NativeMethods.ReadUri(row, "uri", out var value, 0);
                if (GetShortcut(value, paths) is { } path)
                {
                    target = count == 1 ? row : target;

                    result[count] = path;
                    count++;
                }
            }

            if (count == paths.Length)
            {
                return result;
            }
        }
        while (Environment.TickCount64 < deadline);
        throw new TimeoutException("GTK did not populate every shortcut.");
    }

    /// <summary>Maps a native location to an application path.</summary>
    /// <param name="value">The owned URI pointer.</param>
    /// <param name="paths">Registered paths.</param>
    /// <returns>The matching path or null.</returns>
    private static string? GetShortcut(nint value, string[] paths) =>
        Uri.TryCreate(TakeString(value), UriKind.Absolute, out var uri) && uri.IsFile && paths.Contains(uri.LocalPath) ? uri.LocalPath : null;

    /// <summary>Consumes a GLib string.</summary>
    /// <param name="value">The owned pointer.</param>
    /// <returns>The decoded value.</returns>
    private static string? TakeString(nint value)
    {
        try
        {
            return Marshal.PtrToStringUTF8(value);
        }
        finally
        {
            NativeMethods.Free(value);
        }
    }
}
