// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises an owned GTK chooser against an isolated Wayland compositor.</summary>
[NotInParallel]
public sealed partial class WaylandGtkDialogOwnerTests
{
    /// <summary>The chooser title used to identify this test's widget.</summary>
    private const string DialogTitle = "RPF isolated Wayland owner test";

    /// <summary>The GTK cancellation response.</summary>
    private const int Cancel = -6;

    /// <summary>The GTK acceptance response.</summary>
    private const int Accept = -3;

    /// <summary>The timer interval while waiting for the chooser.</summary>
    private const int TickMilliseconds = 50;

    /// <summary>The maximum number of timer ticks before timing out.</summary>
    private const int MaximumTicks = 200;

    /// <summary>The minimum number of ticks for GTK to load a directory.</summary>
    private const int SelectionTick = 4;

    /// <summary>A Wayland-owned folder chooser can be cancelled and releases its owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnedChooserCanBeCancelled()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_WAYLAND_DIALOG_OWNER_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Wayland display with RPF_WAYLAND_DIALOG_OWNER_TESTS=1.");
            return;
        }

        var dataDirectory = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (!IsIsolatedDataDirectory(dataDirectory))
        {
            Skip.Test("Set XDG_DATA_HOME to an isolated rpf-dialog-test-* directory under the temporary directory.");
            return;
        }

        var result = await Task.Run(RunDialog);
        await Assert.That(result.Result).IsFalse();
        await Assert.That(result.ChooserFound).IsTrue();
        await Assert.That(result.OwnerEnabled).IsTrue();
        await Assert.That(result.OnlyOwnerSuppressedAtVeto).IsTrue();
        await Assert.That(result.OnlyOwnerSuppressedAfterVeto).IsTrue();
        await Assert.That(result.InputRestored).IsTrue();
        await Assert.That(result.Vetoes).IsEqualTo(1);
    }

    /// <summary>Checks that GTK will use a fresh temporary directory for its recent-file data.</summary>
    /// <param name="dataDirectory">The configured data directory.</param>
    /// <returns>Whether the directory is isolated and agrees with GLib's cached setting.</returns>
    private static bool IsIsolatedDataDirectory(string? dataDirectory)
    {
        if (string.IsNullOrEmpty(dataDirectory))
        {
            return false;
        }

        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataDirectory));
        var directory = new DirectoryInfo(path);
        var temporary = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
        var glibDirectory = Marshal.PtrToStringUTF8(NativeMethods.GetUserDataDirectory());
        if (!directory.Exists || directory.LinkTarget is not null)
        {
            return false;
        }

        using var entries = directory.EnumerateFileSystemInfos().GetEnumerator();
        return
            string.Equals(directory.Parent?.FullName, temporary, StringComparison.Ordinal) &&
            directory.Name.StartsWith("rpf-dialog-test-", StringComparison.Ordinal) &&
            !entries.MoveNext() &&
            string.Equals(Path.TrimEndingDirectorySeparator(glibDirectory ?? string.Empty), path, StringComparison.Ordinal);
    }

    /// <summary>Creates and drives the owner and chooser on one thread.</summary>
    /// <returns>The dialog outcome and observed lifecycle state.</returns>
    private static (bool? Result, bool ChooserFound, bool OwnerEnabled, int Vetoes,
        bool OnlyOwnerSuppressedAtVeto, bool OnlyOwnerSuppressedAfterVeto, bool InputRestored) RunDialog()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        LinuxWpfBootstrap.Initialize();
        var owner = new Window { Title = "RPF isolated Wayland owner" };
        var other = new Window { Title = "RPF independent Wayland window" };
        var suppressedAtVeto = false;
        var suppressedAfterVeto = false;
        var found = false;
        var ticks = 0;
        var vetoes = 0;
        var dialog = new OpenFolderDialog { Title = DialogTitle, InitialDirectory = Path.GetTempPath(), AddToRecent = false };
        dialog.FolderOk += (_, args) =>
        {
            suppressedAtVeto = OnlyOwnerSuppressed(owner, other);
            vetoes++;
            args.Cancel = true;
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += (_, _) =>
        {
            ticks++;
            var afterVeto = vetoes > 0;
            if (afterVeto)
            {
                suppressedAfterVeto = OnlyOwnerSuppressed(owner, other);
            }

            found |= GtkTestDispatcher.Invoke(() => DriveChooser(ticks, afterVeto));
        };
        try
        {
            owner.Show();
            other.Show();
            timer.Start();
            var result = dialog.ShowDialog(owner);
            var restored = owner.NativeHost is PlatformWpfWindow { IsDialogInputSuppressed: false }
                && other.NativeHost is PlatformWpfWindow { IsDialogInputSuppressed: false };
            return (result, found, owner.IsEnabled, vetoes, suppressedAtVeto, suppressedAfterVeto, restored);
        }
        finally
        {
            timer.Stop();
            other.Close();
            owner.Close();
            PresentationRuntime.HostFactory = previousFactory;
        }
    }

    /// <summary>Drives the live widget only on its GTK thread.</summary>
    /// <param name="ticks">The current poll number.</param>
    /// <param name="afterVeto">Whether the caller has vetoed a selection.</param>
    /// <returns>Whether the chooser was visible.</returns>
    private static bool DriveChooser(int ticks, bool afterVeto)
    {
        var widget = FindChooser();
        if (widget != 0)
        {
            if (afterVeto || ticks >= MaximumTicks)
            {
                NativeMethods.Respond(widget, Cancel);
            }
            else if (ticks >= SelectionTick && NativeMethods.SetFilename(GtkChooserLookup.Find(widget), Path.GetTempPath()) != 0)
            {
                NativeMethods.Respond(widget, Accept);
            }
        }
        else if (ticks >= MaximumTicks)
        {
            throw new TimeoutException("The isolated GTK chooser did not appear.");
        }

        return widget != 0;
    }

    /// <summary>Checks native input admission without changing either window's managed enabled state.</summary>
    /// <param name="owner">The explicit dialog owner.</param>
    /// <param name="other">The independently opened window.</param>
    /// <returns>Whether only the owner is protected from input.</returns>
    private static bool OnlyOwnerSuppressed(Window owner, Window other) =>
        owner.NativeHost is PlatformWpfWindow { IsDialogInputSuppressed: true }
        && other.NativeHost is PlatformWpfWindow { IsDialogInputSuppressed: false } && owner.IsEnabled && other.IsEnabled;

    /// <summary>Finds this process's chooser among GTK top-level widgets.</summary>
    /// <returns>The borrowed GTK widget, or zero.</returns>
    private static nint FindChooser()
    {
        var list = NativeMethods.ListWindows();
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var widget = Marshal.ReadIntPtr(node);
                if (Marshal.PtrToStringUTF8(NativeMethods.GetTitle(widget)) == DialogTitle && NativeMethods.IsVisible(widget) != 0)
                {
                    return widget;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeList(list);
        }
    }

    /// <summary>Declares GTK test operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Lists GTK top-level windows.</summary>
        /// <returns>An owned GList of borrowed widgets.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_list_toplevels")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint ListWindows();

        /// <summary>Gets a GTK window title.</summary>
        /// <param name="window">The GTK window.</param>
        /// <returns>The borrowed UTF-8 title.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_title")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetTitle(nint window);

        /// <summary>Selects an existing folder in the chooser.</summary>
        /// <param name="chooser">The GTK chooser.</param>
        /// <param name="path">The existing folder.</param>
        /// <returns>Nonzero if the selection request succeeded.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_filename", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int SetFilename(nint chooser, string path);

        /// <summary>Checks whether the GTK widget has been shown.</summary>
        /// <param name="widget">The GTK widget.</param>
        /// <returns>Nonzero when visible.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_visible")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int IsVisible(nint widget);

        /// <summary>Sends a response to the test chooser.</summary>
        /// <param name="dialog">The GTK dialog.</param>
        /// <param name="response">The response identifier.</param>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_response")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void Respond(nint dialog, int response);

        /// <summary>Frees a GLib list without freeing its borrowed elements.</summary>
        /// <param name="list">The list.</param>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void FreeList(nint list);

        /// <summary>Gets GLib's cached user-data directory.</summary>
        /// <returns>The borrowed UTF-8 path.</returns>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_data_dir")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetUserDataDirectory();
    }
}
