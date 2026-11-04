// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises a save confirmation when its owner closes during the response.</summary>
public sealed partial class WaylandActiveDialogOwnerTests
{
    /// <summary>The GTK affirmative response.</summary>
    private const int ConfirmationYes = -8;

    /// <summary>Allows time for GTK to load the selected directory.</summary>
    private const int ConfirmationSubmitTick = 8;

    /// <summary>Closing an owner after Yes cancels the pending create confirmation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClosingOwnerDuringCreateConfirmationCancelsSave()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_WAYLAND_CONFIRMATION_OWNER_CLOSE_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Wayland display with RPF_WAYLAND_CONFIRMATION_OWNER_CLOSE_TESTS=1.");
            return;
        }

        VerifyIsolation();
        var result = await Task.Run(RunConfirmationOwnerCloseScenario).WaitAsync(TimeSpan.FromSeconds(OwnerCloseWatchdogSeconds));
        await Assert.That(result.Result).IsFalse();
        await Assert.That(result.ChooserFound).IsTrue();
        await Assert.That(result.ConfirmationFound).IsTrue();
        await Assert.That(result.OwnerClosed).IsTrue();
        await Assert.That(result.OwnerHostReleased).IsTrue();
        await Assert.That(result.ChooserReleased).IsTrue();
        await Assert.That(result.ConfirmationReleased).IsTrue();
        await Assert.That(result.WatchdogTriggered).IsFalse();
        await Assert.That(result.CloseToReturnMilliseconds).IsLessThan(TimeoutMilliseconds);
        await Assert.That(result.Callbacks).IsEqualTo(0);
        await Assert.That(result.FileName).IsEqualTo(result.PreviousFileName);
    }

    /// <summary>Runs the native chooser and its nested confirmation on the dispatcher thread.</summary>
    /// <returns>The observed lifecycle and selection state.</returns>
    private static ConfirmationOwnerCloseResult RunConfirmationOwnerCloseScenario()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-confirmation-owner-close-{Guid.NewGuid():N}");
        var previous = Path.Combine(directory, "previous.txt");
        var selected = $"new-{Guid.NewGuid():N}.txt";
        _ = Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(previous, "previous");
            using var backend = new WaylandNativeWindowBackend();
            PlatformWpfBootstrap.Initialize(backend);
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(app);
            return ShowConfirmationOwnerCloseDialog(directory, previous, selected);
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            File.Delete(previous);
            Directory.Delete(directory);
        }
    }

    /// <summary>Drives the chooser through its nested confirmation.</summary>
    /// <param name="directory">The isolated selection directory.</param>
    /// <param name="previous">The previous file name.</param>
    /// <param name="selected">The new file name.</param>
    /// <returns>The resulting lifecycle state.</returns>
    private static ConfirmationOwnerCloseResult ShowConfirmationOwnerCloseDialog(string directory, string previous, string selected)
    {
        var owner = new Window { Title = "RPF Wayland confirmation owner close test" };
        var ownerClosed = false;
        var callbacks = 0;
        owner.Closed += (_, _) => ownerClosed = true;
        var dialog = new SaveFileDialog { Title = DialogTitle, FileName = previous, InitialDirectory = directory, CreatePrompt = true, AddToRecent = false };
        dialog.FileOk += (_, _) => callbacks++;
        var driver = new ConfirmationDriver(owner, directory, selected);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += driver.Tick;
        try
        {
            owner.Show();
            timer.Start();
            var result = dialog.ShowDialog(owner);
            var elapsed = driver.CloseWatch.IsRunning ? driver.CloseWatch.Elapsed.TotalMilliseconds : double.MaxValue;
            return new(
                result,
                driver.ChooserFound,
                driver.ConfirmationFound,
                ownerClosed,
                owner.NativeHost is null,
                FindAnyChooser() == 0,
                driver.ConfirmationReleased,
                driver.Watchdog,
                elapsed,
                callbacks,
                dialog.FileName,
                previous);
        }
        finally
        {
            timer.Stop();
            owner.Close();
        }
    }

    /// <summary>Finds a nested GTK window owned by the chooser.</summary>
    /// <param name="chooser">The chooser window.</param>
    /// <param name="visibleOnly">Whether the window must be visible.</param>
    /// <returns>The borrowed window or zero.</returns>
    private static nint FindConfirmation(nint chooser, bool visibleOnly)
    {
        var list = NativeMethods.ListWindows();
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var window = Marshal.ReadIntPtr(node);
                if (NativeMethods.GetTransientFor(window) == chooser && (!visibleOnly || NativeMethods.IsVisible(window) != 0))
                {
                    return window;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeList(list);
        }
    }

    /// <summary>Checks whether GTK still lists a previously observed window.</summary>
    /// <param name="window">The borrowed pointer value, used only for comparison.</param>
    /// <returns>Whether the window remains in the top-level list.</returns>
    private static bool IsTopLevel(nint window)
    {
        var list = NativeMethods.ListWindows();
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                if (Marshal.ReadIntPtr(node) == window)
                {
                    return true;
                }
            }

            return false;
        }
        finally
        {
            NativeMethods.FreeList(list);
        }
    }

    /// <summary>Declares GTK operations used to drive the save confirmation.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets a GTK window's transient parent.</summary>
        /// <param name="window">The GTK window.</param>
        /// <returns>The borrowed parent or zero.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_transient_for")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetTransientFor(nint window);

        /// <summary>Sets the chooser's current directory.</summary>
        /// <param name="chooser">The GTK chooser.</param>
        /// <param name="path">The directory path.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_current_folder", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int SetCurrentFolder(nint chooser, string path);

        /// <summary>Sets the name for a new save target.</summary>
        /// <param name="chooser">The GTK chooser.</param>
        /// <param name="name">The new file name.</param>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_current_name", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void SetCurrentName(nint chooser, string name);
    }

    /// <summary>Drives the nested GTK event loop on the dispatcher thread.</summary>
    /// <param name="owner">The dialog owner.</param>
    /// <param name="directory">The destination directory.</param>
    /// <param name="selected">The new destination file name.</param>
    private sealed class ConfirmationDriver(Window owner, string directory, string selected)
    {
        /// <summary>The test start time.</summary>
        private readonly long _start = Stopwatch.GetTimestamp();

        /// <summary>The observed confirmation pointer, used only for comparison.</summary>
        private nint _confirmation;

        /// <summary>The number of timer ticks.</summary>
        private int _ticks;

        /// <summary>Whether the save name was set.</summary>
        private bool _nameSet;

        /// <summary>Whether the chooser was submitted.</summary>
        private bool _submitted;

        /// <summary>Gets whether the chooser was observed.</summary>
        public bool ChooserFound { get; private set; }

        /// <summary>Gets whether the confirmation was observed.</summary>
        public bool ConfirmationFound { get; private set; }

        /// <summary>Gets whether fallback cancellation was needed.</summary>
        public bool Watchdog { get; private set; }

        /// <summary>Gets whether GTK no longer lists the confirmation.</summary>
        public bool ConfirmationReleased => ConfirmationFound && !IsTopLevel(_confirmation);

        /// <summary>Gets the close-to-return stopwatch.</summary>
        public Stopwatch CloseWatch { get; } = new();

        /// <summary>Advances the native interaction.</summary>
        /// <param name="sender">The timer sender.</param>
        /// <param name="args">The timer arguments.</param>
        public void Tick(object? sender, EventArgs args)
        {
            _ticks++;
            var chooser = FindChooser();
            if (chooser == 0)
            {
                if (Stopwatch.GetElapsedTime(_start).TotalMilliseconds >= TimeoutMilliseconds)
                {
                    throw new TimeoutException("The GTK save chooser did not appear on the isolated Wayland display.");
                }

                return;
            }

            ChooserFound = true;
            var message = FindConfirmation(chooser, visibleOnly: true);
            if (Stopwatch.GetElapsedTime(_start).TotalMilliseconds >= TimeoutMilliseconds)
            {
                Watchdog = true;
                NativeMethods.Respond(message != 0 ? message : chooser, Cancel);
            }
            else if (message != 0 && !ConfirmationFound)
            {
                _confirmation = message;
                ConfirmationFound = true;
                CloseWatch.Restart();
                NativeMethods.Respond(message, ConfirmationYes);
                owner.Close();
            }
            else
            {
                SelectAndSubmit(chooser);
            }
        }

        /// <summary>Sets the new filename and submits it after GTK loads the directory.</summary>
        /// <param name="chooser">The native chooser.</param>
        private void SelectAndSubmit(nint chooser)
        {
            if (!_nameSet && _ticks >= OwnerCloseSelectionTick)
            {
                _nameSet = NativeMethods.SetCurrentFolder(chooser, directory) != 0;
                if (_nameSet)
                {
                    NativeMethods.SetCurrentName(chooser, selected);
                }
            }
            else if (_nameSet && !_submitted && _ticks >= ConfirmationSubmitTick)
            {
                _submitted = true;
                NativeMethods.Respond(chooser, OwnerCloseAccept);
            }
        }
    }

    /// <summary>The lifecycle and selection state after the confirmation.</summary>
    /// <param name="Result">The dialog result.</param>
    /// <param name="ChooserFound">Whether the chooser appeared.</param>
    /// <param name="ConfirmationFound">Whether the nested confirmation appeared.</param>
    /// <param name="OwnerClosed">Whether the owner raised Closed.</param>
    /// <param name="OwnerHostReleased">Whether the owner released its native host.</param>
    /// <param name="ChooserReleased">Whether GTK released the chooser.</param>
    /// <param name="ConfirmationReleased">Whether GTK released the confirmation.</param>
    /// <param name="WatchdogTriggered">Whether fallback cancellation was needed.</param>
    /// <param name="CloseToReturnMilliseconds">The time from closing to returning.</param>
    /// <param name="Callbacks">The number of FileOk callbacks.</param>
    /// <param name="FileName">The stored file name after returning.</param>
    /// <param name="PreviousFileName">The initial file name.</param>
    private sealed record ConfirmationOwnerCloseResult(
        bool? Result,
        bool ChooserFound,
        bool ConfirmationFound,
        bool OwnerClosed,
        bool OwnerHostReleased,
        bool ChooserReleased,
        bool ConfirmationReleased,
        bool WatchdogTriggered,
        double CloseToReturnMilliseconds,
        int Callbacks,
        string FileName,
        string PreviousFileName);
}
