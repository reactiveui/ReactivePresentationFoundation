// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Observes GTK's shared recent setting and an independently stored recent item.</summary>
    /// <param name="directory">An owned temporary directory for the test manager's database.</param>
    /// <returns>The observed setting values and history state.</returns>
    private static (int Baseline, int Outer, int Inner, int AfterInner, int During, int After, bool Seeded, bool Retained) ObserveRecentSettings(string directory)
    {
        const int HoldTicks = 12;
        const int SignalMatchData = 16;
        const string uri = "file:///rpf-recent-history-sentinel";
        var baseline = ReadRecentEnabled();
        var filename = Path.Combine(directory, "recent-test.xbel");
        SeedRecent(filename, uri);
        var manager = NativeMethods.CreateRecentManager(NativeMethods.RecentManagerType(), "filename", filename, 0);
        try
        {
            var seeded = NativeMethods.HasRecentItem(manager, uri) != 0;
            int outerSetting;
            int innerSetting;
            int afterInner;
            var during = -1;
            var retained = false;
            using (var outer = CreateBackend(new OpenFolderDialog { AddToRecent = false }))
            {
                outerSetting = ReadRecentEnabled();
                using (var inner = CreateBackend(new OpenFolderDialog { AddToRecent = true }))
                {
                    innerSetting = ReadRecentEnabled();
                }

                afterInner = ReadRecentEnabled();
                _ = Drive(() => InvokeBackend(outer, "Show"), (window, isMessage, tick) =>
                {
                    if (isMessage || tick < HoldTicks)
                    {
                        return;
                    }

                    during = ReadRecentEnabled();
                    retained = NativeMethods.HasRecentItem(manager, uri) != 0;
                    NativeMethods.Respond(window, Cancel);
                });
            }

            return (baseline, outerSetting, innerSetting, afterInner, during, ReadRecentEnabled(), seeded, retained);
        }
        finally
        {
            _ = NativeMethods.DisconnectByData(NativeMethods.RecentSettings(), SignalMatchData, 0, 0, 0, 0, manager);
            NativeMethods.UnrefRecent(manager);
        }
    }

    /// <summary>Checks that dialog lifetimes do not change the shared setting or erase existing history.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRecentObservations((int Baseline, int Outer, int Inner, int AfterInner, int During, int After, bool Seeded, bool Retained) observed)
    {
        await Assert.That(observed.Baseline).IsEqualTo(1).Because("the regression requires GTK recent history to be enabled in an isolated test environment");
        await Assert.That(observed.Seeded).IsTrue();
        await Assert.That(observed.Retained).IsTrue();
        await Assert.That(observed.Outer).IsEqualTo(observed.Baseline);
        await Assert.That(observed.Inner).IsEqualTo(observed.Baseline);
        await Assert.That(observed.AfterInner).IsEqualTo(observed.Baseline);
        await Assert.That(observed.During).IsEqualTo(observed.Baseline);
        await Assert.That(observed.After).IsEqualTo(observed.Baseline);
    }

    /// <summary>Reads GTK's global recent-files preference without modifying it.</summary>
    /// <returns>The current native boolean.</returns>
    private static int ReadRecentEnabled()
    {
        NativeMethods.GetRecentBoolean(NativeMethods.RecentSettings(), "gtk-recent-files-enabled", out var value, 0);
        return value;
    }

    /// <summary>Creates a test-owned recent database with a sentinel item.</summary>
    /// <param name="filename">The test-owned database path.</param>
    /// <param name="uri">The sentinel URI.</param>
    private static void SeedRecent(string filename, string uri)
    {
        var bookmark = NativeMethods.NewBookmark();
        try
        {
            NativeMethods.SetBookmarkMimeType(bookmark, uri, "text/plain");
            NativeMethods.AddBookmarkApplication(bookmark, uri, "RPF test", "rpf-test %u");
            if (NativeMethods.SaveBookmark(bookmark, filename, 0) == 0)
            {
                throw new IOException("Could not create the test recent-items database.");
            }
        }
        finally
        {
            NativeMethods.FreeBookmark(bookmark);
        }
    }

    /// <summary>Declares GTK APIs used independently by this regression test.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the GTK settings singleton.</summary>
        /// <returns>The borrowed settings object.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_settings_get_default")]
        internal static partial nint RecentSettings();

        /// <summary>Gets a boolean GObject property.</summary>
        /// <param name="instance">The object.</param>
        /// <param name="property">The property name.</param>
        /// <param name="value">The result.</param>
        /// <param name="terminator">The native argument terminator.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_get", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void GetRecentBoolean(nint instance, string property, out int value, nint terminator);

        /// <summary>Gets the GTK recent manager type.</summary>
        /// <returns>The native GType.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_recent_manager_get_type")]
        internal static partial nuint RecentManagerType();

        /// <summary>Creates a manager with a test-owned filename.</summary>
        /// <param name="type">The native GType.</param>
        /// <param name="property">The property name.</param>
        /// <param name="filename">The database path.</param>
        /// <param name="terminator">The native argument terminator.</param>
        /// <returns>The owned manager.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_new", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint CreateRecentManager(nuint type, string property, string filename, nint terminator);

        /// <summary>Checks whether a manager contains an item.</summary>
        /// <param name="manager">The manager.</param>
        /// <param name="uri">The item URI.</param>
        /// <returns>The native boolean.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_recent_manager_has_item", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int HasRecentItem(nint manager, string uri);

        /// <summary>Disconnects GTK's settings callback for the test-owned manager.</summary>
        /// <param name="instance">The settings object.</param>
        /// <param name="mask">The data-match flag.</param>
        /// <param name="signal">The unused signal identifier.</param>
        /// <param name="detail">The unused detail.</param>
        /// <param name="closure">The unused closure.</param>
        /// <param name="function">The unused callback pointer.</param>
        /// <param name="data">The manager to match.</param>
        /// <returns>The number of disconnected handlers.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_handlers_disconnect_matched")]
        internal static partial uint DisconnectByData(nint instance, int mask, uint signal, uint detail, nint closure, nint function, nint data);

        /// <summary>Releases an owned GObject.</summary>
        /// <param name="instance">The owned object.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
        internal static partial void UnrefRecent(nint instance);

        /// <summary>Creates an empty GLib bookmark file.</summary>
        /// <returns>The owned bookmark object.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_bookmark_file_new")]
        internal static partial nint NewBookmark();

        /// <summary>Sets the MIME type for a bookmark.</summary>
        /// <param name="bookmark">The bookmark file.</param>
        /// <param name="uri">The item URI.</param>
        /// <param name="mime">The MIME type.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_bookmark_file_set_mime_type", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void SetBookmarkMimeType(nint bookmark, string uri, string mime);

        /// <summary>Registers an application for a bookmark.</summary>
        /// <param name="bookmark">The bookmark file.</param>
        /// <param name="uri">The item URI.</param>
        /// <param name="application">The application name.</param>
        /// <param name="command">The command line.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_bookmark_file_add_application", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void AddBookmarkApplication(nint bookmark, string uri, string application, string command);

        /// <summary>Saves the bookmark file to a test-owned path.</summary>
        /// <param name="bookmark">The bookmark file.</param>
        /// <param name="filename">The destination path.</param>
        /// <param name="error">The optional native error pointer.</param>
        /// <returns>The native success flag.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_bookmark_file_to_file", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int SaveBookmark(nint bookmark, string filename, nint error);

        /// <summary>Releases a GLib bookmark file.</summary>
        /// <param name="bookmark">The owned bookmark file.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_bookmark_file_free")]
        internal static partial void FreeBookmark(nint bookmark);
    }
}
