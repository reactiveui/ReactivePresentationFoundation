// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using GtkRecentNative = Microsoft.Win32.NativeMethods;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Checks the production GTK signal binding against a private recent database.</summary>
[NotInParallel]
public sealed partial class GtkRecentShutdownAotTests
{
    /// <summary>Emitting GTK's changed signal writes an accepted item without pumping its delayed timer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RecentChangedSignalWritesPendingBookmark()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_GTK_RECENT_LAUNCH_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Linux display.");
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException("GTK could not initialize the isolated display.");
        }

        var root = Directory.CreateTempSubdirectory("rpf-recent-signal-");
        try
        {
            var file = Path.Combine(root.FullName, "recent.xbel");
            var uri = new Uri(root.FullName).AbsoluteUri;
            var result = WritePending(file, uri);
            await Assert.That(result.Enabled).IsTrue();
            await Assert.That(result.Added).IsTrue();
            await Assert.That(result.Before).IsFalse();
            await Assert.That(result.After).IsTrue();
            await Assert.That(result.Content).Contains(uri);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Registers an item and emits the production signal before a GTK loop can run.</summary>
    /// <param name="file">The private bookmark file.</param>
    /// <param name="uri">The selected folder URI.</param>
    /// <returns>The setting, registration and file observations.</returns>
    private static unsafe (bool Enabled, bool Added, bool Before, bool After, string Content) WritePending(string file, string uri)
    {
        const int fieldCount = 7;
        var manager = NativeMethods.NewManager(NativeMethods.ManagerType(), "filename", file, 0);
        if (manager == 0)
        {
            throw new InvalidOperationException("GTK could not create a private recent manager.");
        }

        var mime = Marshal.StringToCoTaskMemUTF8("inode/directory");
        var app = Marshal.StringToCoTaskMemUTF8("RPF test");
        var command = Marshal.StringToCoTaskMemUTF8("rpf-test %u");
        var item = Marshal.StringToCoTaskMemUTF8(uri);
        try
        {
            GtkRecentNative.GetBooleanProperty(GtkRecentNative.GetDefaultGtkSettings(), "gtk-recent-files-enabled", out var enabled, 0);
            Span<nint> data = stackalloc nint[fieldCount];
            data.Clear();
            data[2] = mime;
            data[3] = app;
            data[4] = command;
            bool added;
            fixed (nint* values = data)
            {
                added = GtkRecentNative.AddRecentItemFull(manager, item, (nint)values) != 0;
            }

            var before = File.Exists(file);
            GtkRecentNative.EmitRecentChanged(manager, "changed");
            var after = File.Exists(file);
            return (enabled != 0, added, before, after, after ? File.ReadAllText(file) : string.Empty);
        }
        finally
        {
            Marshal.FreeCoTaskMem(item);
            Marshal.FreeCoTaskMem(command);
            Marshal.FreeCoTaskMem(app);
            Marshal.FreeCoTaskMem(mime);
            NativeMethods.Unref(manager);
        }
    }

    /// <summary>Additional GTK APIs for a private test manager.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Initializes GTK.</summary>
        /// <param name="argc">The native argument count pointer.</param>
        /// <param name="argv">The native argument vector pointer.</param>
        /// <returns>Nonzero when initialization succeeds.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_init_check")]
        internal static partial int Init(nint argc, nint argv);

        /// <summary>Gets GTK's recent-manager type.</summary>
        /// <returns>The native type identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_recent_manager_get_type")]
        internal static partial nuint ManagerType();

        /// <summary>Creates a manager with a private filename.</summary>
        /// <param name="type">The native type.</param>
        /// <param name="property">The filename property.</param>
        /// <param name="filename">The private database path.</param>
        /// <param name="terminator">The null varargs terminator.</param>
        /// <returns>The owned GTK manager.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_new", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint NewManager(nuint type, string property, string filename, nint terminator);

        /// <summary>Releases a GTK object.</summary>
        /// <param name="instance">The owned object.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
        internal static partial void Unref(nint instance);
    }
}
