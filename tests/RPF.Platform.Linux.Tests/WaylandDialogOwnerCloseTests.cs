// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises the GTK chooser lifetime when its owner closes.</summary>
public sealed partial class WaylandActiveDialogOwnerTests
{
    /// <summary>Limits the entire test if the UI dispatcher stops pumping.</summary>
    private const int OwnerCloseWatchdogSeconds = 30;

    /// <summary>Allows GTK time to populate its folder selection.</summary>
    private const int OwnerCloseSelectionTick = 4;

    /// <summary>The GTK acceptance response.</summary>
    private const int OwnerCloseAccept = -3;

    /// <summary>Closing an owner dismisses its chooser, including during acceptance callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClosingOwnerDismissesChooser()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_WAYLAND_DIALOG_OWNER_CLOSE_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Wayland display with RPF_WAYLAND_DIALOG_OWNER_CLOSE_TESTS=1.");
            return;
        }

        VerifyIsolation();
        var results = await Task.Run(RunOwnerCloseScenarios).WaitAsync(TimeSpan.FromSeconds(OwnerCloseWatchdogSeconds));
        foreach (var result in results)
        {
            await Assert.That(result.Result).IsFalse();
            await Assert.That(result.ChooserFound).IsTrue();
            await Assert.That(result.OwnerClosed).IsTrue();
            await Assert.That(result.OwnerHostReleased).IsTrue();
            await Assert.That(result.ChooserReleased).IsTrue();
            await Assert.That(result.WatchdogTriggered).IsFalse();
            await Assert.That(result.CloseToReturnMilliseconds).IsLessThan(TimeoutMilliseconds);
        }

        await Assert.That(results[0].Callbacks).IsEqualTo(0);
        await Assert.That(results[1].Callbacks).IsEqualTo(1);
        await Assert.That(results[2].Callbacks).IsEqualTo(1);
        await Assert.That(results[1].FolderName).IsEqualTo(string.Empty);
        await Assert.That(Path.TrimEndingDirectorySeparator(results[2].FolderName)).IsEqualTo(Path.TrimEndingDirectorySeparator(Path.GetTempPath()));
    }

    /// <summary>Runs both scenarios on the GTK and dispatcher owner thread.</summary>
    /// <returns>The observed results.</returns>
    private static OwnerCloseResult[] RunOwnerCloseScenarios()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        using var backend = new WaylandNativeWindowBackend();
        try
        {
            PlatformWpfBootstrap.Initialize(backend);
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(app);
            return [RunOwnerCloseScenario(false, false), RunOwnerCloseScenario(true, true), RunOwnerCloseScenario(true, false)];
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
        }
    }

    /// <summary>Closes the owner after showing the chooser, or inside acceptance.</summary>
    /// <param name="closeDuringAcceptance">Whether to close from the FolderOk callback.</param>
    /// <param name="vetoAcceptance">Whether the callback callbacks the selection.</param>
    /// <returns>The observed lifecycle state.</returns>
    private static OwnerCloseResult RunOwnerCloseScenario(bool closeDuringAcceptance, bool vetoAcceptance)
    {
        var owner = new Window { Title = "RPF Wayland dialog owner close test" };
        var chooserFound = false;
        var ownerClosed = false;
        var watchdogTriggered = false;
        var callbacks = 0;
        var ticks = 0;
        var closeWatch = new Stopwatch();
        var start = Stopwatch.GetTimestamp();
        owner.Closed += (_, _) => ownerClosed = true;
        var dialog = new OpenFolderDialog { Title = DialogTitle, InitialDirectory = Path.GetTempPath(), AddToRecent = false };
        dialog.FolderOk += (_, args) =>
        {
            callbacks++;
            args.Cancel = vetoAcceptance;
            closeWatch.Restart();
            owner.Close();
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += (_, _) =>
        {
            ticks++;
            var chooser = FindChooser();
            if (chooser == 0)
            {
                return;
            }

            chooserFound = true;
            if (Stopwatch.GetElapsedTime(start).TotalMilliseconds >= TimeoutMilliseconds)
            {
                watchdogTriggered = true;
                NativeMethods.Respond(chooser, Cancel);
            }
            else if (!closeWatch.IsRunning && !closeDuringAcceptance)
            {
                closeWatch.Restart();
                owner.Close();
            }
            else if (!closeWatch.IsRunning && ticks >= OwnerCloseSelectionTick && NativeMethods.SetFilename(GtkChooserLookup.Find(chooser), Path.GetTempPath()) != 0)
            {
                NativeMethods.Respond(chooser, OwnerCloseAccept);
            }
        };
        try
        {
            owner.Show();
            timer.Start();
            var result = dialog.ShowDialog(owner);
            var elapsed = closeWatch.IsRunning ? closeWatch.Elapsed.TotalMilliseconds : double.MaxValue;
            return new(result, chooserFound, ownerClosed, owner.NativeHost is null, FindAnyChooser() == 0, watchdogTriggered, elapsed, callbacks, dialog.FolderName);
        }
        finally
        {
            timer.Stop();
            owner.Close();
        }
    }

    /// <summary>Finds the test chooser even if it is hidden but still retained by GTK.</summary>
    /// <returns>The borrowed widget or zero.</returns>
    private static nint FindAnyChooser()
    {
        var list = NativeMethods.ListWindows();
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var widget = Marshal.ReadIntPtr(node);
                if (Marshal.PtrToStringUTF8(NativeMethods.GetTitle(widget)) == DialogTitle)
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

    /// <summary>Declares GTK operations for the close test.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Selects a folder in the GTK chooser.</summary>
        /// <param name="chooser">The chooser.</param>
        /// <param name="path">The folder path.</param>
        /// <returns>Nonzero when the request succeeds.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_filename", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int SetFilename(nint chooser, string path);
    }

    /// <summary>The state observed after the chooser returns.</summary>
    /// <param name="Result">The dialog result.</param>
    /// <param name="ChooserFound">Whether the chooser appeared.</param>
    /// <param name="OwnerClosed">Whether the owner raised Closed.</param>
    /// <param name="OwnerHostReleased">Whether the owner released its native host.</param>
    /// <param name="ChooserReleased">Whether GTK released the chooser.</param>
    /// <param name="WatchdogTriggered">Whether fallback cancellation was required.</param>
    /// <param name="CloseToReturnMilliseconds">The delay between closing and returning.</param>
    /// <param name="Callbacks">The number of acceptance callbacks.</param>
    /// <param name="FolderName">The stored selected folder after the dialog returns.</param>
    private sealed record OwnerCloseResult(
        bool? Result,
        bool ChooserFound,
        bool OwnerClosed,
        bool OwnerHostReleased,
        bool ChooserReleased,
        bool WatchdogTriggered,
        double CloseToReturnMilliseconds,
        int Callbacks,
        string FolderName);
}
