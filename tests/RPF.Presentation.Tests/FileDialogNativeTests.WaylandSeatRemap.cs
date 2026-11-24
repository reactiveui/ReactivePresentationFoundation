// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Enables the isolated RDP keyboard probe.</summary>
    private const string SeatRemapInputVariable = "RPF_RUN_WAYLAND_SEAT_REMAP_INPUT";

    /// <summary>Enables explicit folder restoration in the remap experiment.</summary>
    private const string SeatRemapRestoreVariable = "RPF_RUN_WAYLAND_SEAT_REMAP_RESTORE";

    /// <summary>Gets whether the explicit sequential subset restoration experiment is enabled.</summary>
    private static bool SequentialRemapSelectionEnabled =>
        Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMAP_SEQUENTIAL") == "1" &&
        Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMAP_MULTIPLE_FILES") == "1" &&
        Environment.GetEnvironmentVariable(SeatRemapRestoreVariable) == "1";

    /// <summary>Experiments with moving an existing chooser to a freshly opened Wayland display.</summary>
    /// <remarks>
    /// Sequential mode verifies exact captured multi-file subset restoration, including exclusion of a sentinel,
    /// after each individual request is reported by GTK. The optional input probe rechecks folder and selection
    /// when its injected key is observed. This experiment makes no owner or production recovery parity claim.
    /// </remarks>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WaylandSeatRemapWhileRootProbeIsBlocked()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMAP_TEST") != "1")
        {
            Skip.Test("Use the isolated Weston RDP seat runner with RPF_RUN_WAYLAND_SEAT_REMAP_TEST=1.");
            return;
        }

        if (!HasIsolatedKeyboardFailureDirectories())
        {
            Skip.Test("Use separate fresh rpf-dialog-test-* data and state directories under the system temporary directory.");
            return;
        }

        var sync = GetSeatRemapSyncDirectory();
        var root = Directory.CreateTempSubdirectory("rpf-seat-chooser-");
        var multiple = Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMAP_MULTIPLE_FILES") == "1";
        var single = Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMAP_SELECTED_FILE") == "1";
        var (selectedFiles, excludedFile) = await PrepareRemapFiles(root.FullName, multiple, single);

        var gate = new RootProbeGate(RunOnGtkWorker(static () => Environment.CurrentManagedThreadId));
        CommonItemDialog model = Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMAP_FOLDER") == "1"
            ? new OpenFolderDialog { InitialDirectory = root.FullName, RootDirectory = root.FullName, AddToRecent = false }
            : new OpenFileDialog { InitialDirectory = root.FullName, RootDirectory = root.FullName, AddToRecent = false, Multiselect = multiple };
        Func<string, bool> exists = gate.Exists;
        var backend = RunOnGtkWorker(() => (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, exists], null)!);
        var state = new SeatRemapObservation(gate, backend, sync, root.FullName, selectedFiles, excludedFile);
        try
        {
            var accepted = Drive(() => RunOnGtkWorker(() => (bool)InvokeBackend(backend, "Show")!), state.Step, maximumTicks: 500);
            await state.FinishWrites();
            var cleanup = RunOnGtkWorker(() => InspectKeyboardFailureCleanup(backend, state.Probe));
            await Assert.That(state.Failure).IsNull();
            await Assert.That(state.RemovedOriginal).IsTrue();
            await Assert.That(state.ReconnectedDefault).IsTrue();
            await Assert.That(state.ChooserStatePreserved).IsTrue();
            if (Environment.GetEnvironmentVariable(SeatRemapInputVariable) == "1")
            {
                await Assert.That(state.InputObserved).IsTrue();
            }

            await AssertSeatRemapRestoration(state);
            await Assert.That(state.ResponsiveTicksAfterRemoval >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(state.CancelledWhileBlocked).IsTrue();
            await Assert.That(accepted).IsFalse();
            await Assert.That(gate.WorkerThread).IsTrue();
            await Assert.That(gate.Finished).IsFalse();
            await Assert.That(cleanup.closed).IsTrue();
            await Assert.That(cleanup.cancelled).IsTrue();
            await Assert.That(cleanup.detached).IsTrue();
            await Assert.That(cleanup.presentation).IsFalse();
            await Assert.That(cleanup.keyMonitorDisconnected).IsTrue();
        }
        finally
        {
            await CleanupSeatRemap(state, backend, gate, root, sync);
        }

        await Assert.That(gate.Finished).IsTrue();
        await Assert.That(gate.TimedOut).IsFalse();
        await File.WriteAllTextAsync(Path.Combine(sync, "chooser-complete"), "remap experiment cancelled; cleanup verified; no owner parity claim\n");
    }

    /// <summary>Creates selected files and an optional unselected sentinel.</summary>
    /// <param name="root">The temporary folder.</param>
    /// <param name="multiple">Whether to select two files.</param>
    /// <param name="single">Whether to select one file.</param>
    /// <returns>The selection and optional sentinel paths.</returns>
    private static async Task<(string[] Selected, string? Excluded)> PrepareRemapFiles(string root, bool multiple, bool single)
    {
        var selected = GetRemapSelectedFiles(root, multiple, single);
        foreach (var name in selected)
        {
            await File.WriteAllTextAsync(name, "selected before seat removal");
        }

        var excluded = multiple && (Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMAP_RESTORE_SELECTION") == "1" || SequentialRemapSelectionEnabled)
            ? Path.Combine(root, "unselected.txt")
            : null;
        if (excluded is not null)
        {
            await File.WriteAllTextAsync(excluded, "not selected before seat removal");
        }

        return (selected, excluded);
    }

    /// <summary>Creates the requested test selection paths under the temporary root.</summary>
    /// <param name="root">The temporary folder.</param>
    /// <param name="multiple">Whether to select two files.</param>
    /// <param name="single">Whether to select one file when not selecting two.</param>
    /// <returns>The absolute paths to create and select.</returns>
    private static string[] GetRemapSelectedFiles(string root, bool multiple, bool single)
    {
        if (multiple)
        {
            return [Path.Combine(root, "first.txt"), Path.Combine(root, "second.txt")];
        }

        return single ? [Path.Combine(root, "selected.txt")] : [];
    }

    /// <summary>Checks whether every desired name appears in the available selection.</summary>
    /// <param name="available">Names selected by GTK.</param>
    /// <param name="desired">Names to find.</param>
    /// <returns>Whether every desired name is present.</returns>
    private static bool ContainsEveryName(string[] available, string[] desired)
    {
        foreach (var name in desired)
        {
            if (Array.IndexOf(available, name) < 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Closes native resources and releases the probe even if cleanup fails.</summary>
    /// <param name="state">The display observation.</param>
    /// <param name="backend">The chooser backend.</param>
    /// <param name="gate">The blocked startup probe.</param>
    /// <param name="root">The temporary folder.</param>
    /// <param name="sync">The marker directory.</param>
    /// <returns>The cleanup task.</returns>
    private static async Task CleanupSeatRemap(SeatRemapObservation state, IDisposable backend, RootProbeGate gate, DirectoryInfo root, string sync)
    {
        try
        {
            _ = RunOnGtkWorker(() => DisposeSeatRemap(state, backend));
        }
        finally
        {
            gate.Release();
            gate.WaitForFinish();
            try
            {
                await state.FinishWrites();
                await File.WriteAllTextAsync(Path.Combine(sync, "remap-observations.txt"), state.Describe());
            }
            finally
            {
                root.Delete(recursive: true);
            }
        }
    }

    /// <summary>Releases the chooser and its separate display even if another cleanup step fails.</summary>
    /// <param name="state">The display observation.</param>
    /// <param name="backend">The chooser backend.</param>
    /// <returns>True after cleanup.</returns>
    private static bool DisposeSeatRemap(SeatRemapObservation state, IDisposable backend)
    {
        try
        {
            state.Detach();
        }
        finally
        {
            try
            {
                backend.Dispose();
            }
            finally
            {
                state.CloseNewDisplay();
            }
        }

        return true;
    }

    /// <summary>Checks the optional restoration path when requested.</summary>
    /// <param name="state">The observed remap state.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertSeatRemapRestoration(SeatRemapObservation state)
    {
        if (Environment.GetEnvironmentVariable(SeatRemapRestoreVariable) != "1")
        {
            return;
        }

        await Assert.That(state.RestoreAttempted).IsTrue();
        await Assert.That(state.RestoreAccepted).IsTrue();
        if (SequentialRemapSelectionEnabled)
        {
            await Assert.That(state.SelectionRestoreAttempted).IsTrue();
            await Assert.That(state.SequentialSelectionRestored).IsTrue();
            return;
        }

        if (Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMAP_RESTORE_SELECTION") != "1")
        {
            return;
        }

        await Assert.That(state.SelectionRestoreAttempted).IsTrue();
    }

    /// <summary>Validates a fresh harness-owned marker directory separate from GTK state.</summary>
    /// <returns>The absolute marker directory.</returns>
    private static string GetSeatRemapSyncDirectory()
    {
        var value = Environment.GetEnvironmentVariable("RPF_SEAT_TEST_SYNC_DIR");
        if (string.IsNullOrEmpty(value) || !Path.IsPathFullyQualified(value))
        {
            throw new InvalidOperationException("RPF_SEAT_TEST_SYNC_DIR must name an absolute private marker directory.");
        }

        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
        var temporary = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())) + Path.DirectorySeparatorChar;
        if (!IsFreshSeatRemapDirectory(path, temporary))
        {
            throw new InvalidOperationException("The marker directory must be a fresh, non-link rpf-seat-test-* directory under the system temporary directory.");
        }

        foreach (var variable in new[] { DataHomeVariable, "XDG_STATE_HOME" })
        {
            if (RemapOverlapsStateDirectory(path, variable))
            {
                throw new InvalidOperationException("The marker directory must be separate from GTK data and state directories.");
            }
        }

        return path;
    }

    /// <summary>Checks that the marker directory is a fresh temporary directory.</summary>
    /// <param name="path">The marker directory.</param>
    /// <param name="temporary">The system temporary directory prefix.</param>
    /// <returns>Whether the directory is fresh and valid.</returns>
    private static bool IsFreshSeatRemapDirectory(string path, string temporary)
    {
        if (!path.StartsWith(temporary, StringComparison.Ordinal) ||
            !Path.GetFileName(path).StartsWith("rpf-seat-test-", StringComparison.Ordinal) ||
            !Directory.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
        {
            return false;
        }

        using var entries = Directory.EnumerateFileSystemEntries(path).GetEnumerator();
        return !entries.MoveNext();
    }

    /// <summary>Checks whether a marker directory overlaps a GTK state directory.</summary>
    /// <param name="path">The marker directory.</param>
    /// <param name="variable">The GTK state environment variable.</param>
    /// <returns>Whether the directories overlap.</returns>
    private static bool RemapOverlapsStateDirectory(string path, string variable)
    {
        var state = Environment.GetEnvironmentVariable(variable)!;
        var statePath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(state));
        return path == statePath || path.StartsWith(statePath + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            statePath.StartsWith(path + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    /// <summary>Provides native functions used by the seat remap experiment.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens a separately owned connection using the default display name.</summary>
        /// <param name="name">The display name, or zero for the default.</param>
        /// <returns>The opened display, or zero on failure.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_display_open")]
        internal static partial nint RemapDisplayOpen(nint name);

        /// <summary>Gets the borrowed screen for a live display.</summary>
        /// <param name="display">The live display.</param>
        /// <returns>The borrowed screen, or zero if unavailable.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_display_get_default_screen")]
        internal static partial nint RemapDisplayScreen(nint display);

        /// <summary>Moves the existing chooser onto a different display's screen.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="screen">The destination screen.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_set_screen")]
        internal static partial void RemapWindowScreen(nint window, nint screen);

        /// <summary>Gets the chooser's current borrowed screen.</summary>
        /// <param name="widget">The chooser widget.</param>
        /// <returns>The borrowed screen.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_screen")]
        internal static partial nint RemapWidgetScreen(nint widget);

        /// <summary>Closes the separately opened display after all chooser resources are disposed.</summary>
        /// <param name="display">The owned display.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_display_close")]
        internal static partial void RemapDisplayClose(nint display);

        /// <summary>Selects a local file in the chooser before seat removal.</summary>
        /// <param name="chooser">The chooser implementation.</param>
        /// <param name="filename">The absolute file name.</param>
        /// <returns>Whether GTK accepted the selection request.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_select_filename", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int RemapSelectFilename(nint chooser, string filename);

        /// <summary>Removes a local file from a chooser selection.</summary>
        /// <param name="chooser">The chooser implementation.</param>
        /// <param name="filename">The absolute filename.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_unselect_filename", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void RemapUnselectFilename(nint chooser, string filename);
    }

    /// <summary>Observes native display signals without retaining removed seats or blocking GTK.</summary>
    /// <param name="gate">The blocked startup probe.</param>
    /// <param name="backend">The native chooser backend.</param>
    /// <param name="sync">The private harness marker directory.</param>
    /// <param name="root">The expected initial chooser folder.</param>
    /// <param name="selectedFiles">Files to select before disconnecting.</param>
    /// <param name="excludedFile">An optional file that must remain unselected.</param>
    private sealed class SeatRemapObservation(RootProbeGate gate, IDisposable backend, string sync, string root, string[] selectedFiles, string? excludedFile)
    {
        /// <summary>The number of pump turns between input attempts.</summary>
        private const uint InputRetryTicks = 10;

        /// <summary>The round trip must finish before the probe's thirty-second watchdog.</summary>
        private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(20);

        /// <summary>The monotonic scenario clock.</summary>
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        /// <summary>Pending local marker writes, awaited only outside GTK dispatch.</summary>
        private readonly List<Task> _writes = [];

        /// <summary>The sequential filename requests sent to GTK.</summary>
        private readonly List<string> _sequentialRequests = [];

        /// <summary>The sequential requests subsequently observed in GTK's selection.</summary>
        private readonly List<string> _sequentialObserved = [];

        /// <summary>The display, whose lifetime is owned by GTK.</summary>
        private nint _display;

        /// <summary>The original seat address, compared only and never dereferenced.</summary>
        private nint _original;

        /// <summary>The separately owned display, closed only after chooser disposal.</summary>
        private nint _newDisplay;

        /// <summary>The opened display address, retained only as a diagnostic value.</summary>
        private nint _openedDisplayIdentity;

        /// <summary>Asynchronous local marker existence check; never awaited in GTK dispatch.</summary>
        private Task<bool>? _wireCheck;

        /// <summary>The chooser state captured immediately before moving screens.</summary>
        private (string? Folder, string[] Names)? _before;

        /// <summary>The latest chooser state observed after remapping.</summary>
        private (string? Folder, string[] Names)? _after;

        /// <summary>The first state observed after the screen change.</summary>
        private (string? Folder, string[] Names)? _firstAfter;

        /// <summary>Whether the existing window has moved screens.</summary>
        private bool _remapped;

        /// <summary>The rooted callbacks and native connection identifiers.</summary>
        private (SeatSignalHandler? Removed, nuint RemovedId) _signals;

        /// <summary>Whether readiness was queued.</summary>
        private bool _ready;

        /// <summary>The number of file selection requests sent to GTK.</summary>
        private int _selectionRequests;

        /// <summary>The last selection observed while preparing the disconnect.</summary>
        private string[] _initialSelection = [];

        /// <summary>Whether the setup has removed the deliberately excluded file.</summary>
        private bool _excludedInitially;

        /// <summary>Whether the removal marker was queued.</summary>
        private bool _removedMarker;

        /// <summary>The optional end-to-end input probe for the remapped chooser.</summary>
        private SeatRdpInput? _input;

        /// <summary>Counts input retry ticks while waiting for the RDP client to focus.</summary>
        private uint _inputTicks;

        /// <summary>The outstanding filename, which GTK must report before another request.</summary>
        private string? _pendingSequentialName;

        /// <summary>Receives a real GdkDisplay seat lifecycle signal.</summary>
        /// <param name="display">The source display.</param>
        /// <param name="seat">The borrowed seat, used solely for address equality.</param>
        /// <param name="data">Unused callback data.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void SeatSignalHandler(nint display, nint seat, nint data);

        /// <summary>Gets the original probe for post-cancel cleanup inspection.</summary>
        internal object? Probe { get; private set; }

        /// <summary>Gets whether the native callback identified the original seat.</summary>
        internal bool RemovedOriginal { get; private set; }

        /// <summary>Gets whether folder and selected names survived the screen move.</summary>
        internal bool ChooserStatePreserved { get; private set; }

        /// <summary>Gets whether explicit folder restoration was attempted.</summary>
        internal bool RestoreAttempted { get; private set; }

        /// <summary>Gets whether GTK accepted the folder restoration request.</summary>
        internal bool RestoreAccepted { get; private set; }

        /// <summary>Gets whether experimental selection restoration was attempted.</summary>
        internal bool SelectionRestoreAttempted { get; private set; }

        /// <summary>Gets whether GTK reported the exact captured subset after sequential requests.</summary>
        internal bool SequentialSelectionRestored { get; private set; }

        /// <summary>Gets whether GTK exposed the newly added seat as its current default.</summary>
        internal bool ReconnectedDefault { get; private set; }

        /// <summary>Gets the responsive pump ticks following removal.</summary>
        internal int ResponsiveTicksAfterRemoval { get; private set; }

        /// <summary>Gets whether cancellation happened before releasing the probe.</summary>
        internal bool CancelledWhileBlocked { get; private set; }

        /// <summary>Gets whether the remapped chooser received the injected key.</summary>
        internal bool InputObserved => _input?.Observed == true;

        /// <summary>Gets the bounded scenario failure.</summary>
        internal string? Failure { get; private set; }

        /// <summary>Advances via the normal asynchronous GTK driver ticks.</summary>
        /// <param name="window">The visible chooser.</param>
        /// <param name="message">Whether a message box appeared.</param>
        /// <param name="tick">The driver's tick count.</param>
        internal void Step(nint window, bool message, int tick)
        {
            _ = tick;
            if (message || _clock.Elapsed >= Deadline || gate.Finished)
            {
                Failure ??= message ? "Unexpected message dialog." : "Seat round trip exceeded its deadline or the blocked probe completed early.";
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (!_ready && gate.Started && !TryInitialize(window))
            {
                return;
            }

            try
            {
                AdvanceRemoval(window);
                DriveInputIfEnabled(window);
            }
            catch (Exception exception)
            {
                Failure = exception.ToString();
                NativeMethods.Respond(window, Cancel);
            }
        }

        /// <summary>Awaits marker I/O outside the native pump.</summary>
        /// <returns>The completion task.</returns>
        internal Task FinishWrites() => Task.WhenAll(_writes);

        /// <summary>Disconnects the display callbacks before backend disposal.</summary>
        internal void Detach()
        {
            _input?.StopObserving();
            if (_signals.RemovedId != 0)
            {
                _ = Call("Disconnect", _display, _signals.RemovedId);
            }

            GC.KeepAlive(_signals.Removed);
            _signals = default;
        }

        /// <summary>Closes only the owned display, after the backend has disposed its window.</summary>
        internal void CloseNewDisplay()
        {
            if (_newDisplay == 0)
            {
                return;
            }

            NativeMethods.RemapDisplayClose(_newDisplay);
            _newDisplay = 0;
        }

        /// <summary>Formats evidence without claiming keyboard or repeat validation.</summary>
        /// <returns>The observation report.</returns>
        internal string Describe() =>
            $"original=0x{_original:x}\nnew-display=0x{_openedDisplayIdentity:x}\nremoved-original={RemovedOriginal}\n" +
            $"remapped={_remapped}\nreconnected-default={ReconnectedDefault}\nchooser-state-preserved={ChooserStatePreserved}\n" +
            $"before-folder={FormatFolder(_before)}\nafter-folder={FormatFolder(_after)}\n" +
            $"first-after-folder={FormatFolder(_firstAfter)}\nrestore-attempted={RestoreAttempted}\nrestore-accepted={RestoreAccepted}\n" +
            $"excluded-file={excludedFile ?? "<none>"}\nselection-restore-attempted={SelectionRestoreAttempted}\n" +
            $"sequential-selection-enabled={SequentialRemapSelectionEnabled}\nsequential-selection-restored={SequentialSelectionRestored}\n" +
            $"sequential-requests={string.Join('|', _sequentialRequests)}\nsequential-observed={string.Join('|', _sequentialObserved)}\nsequential-pending={_pendingSequentialName ?? "<none>"}\n" +
            $"requested-files={string.Join('|', selectedFiles)}\nselection-requests={_selectionRequests}\ninitial-names={string.Join('|', _initialSelection)}\n" +
            $"before-names={string.Join('|', _before?.Names ?? [])}\nafter-names={string.Join('|', _after?.Names ?? [])}\n" +
            $"responsive-ticks-after-removal={ResponsiveTicksAfterRemoval}\ncancelled-while-blocked={CancelledWhileBlocked}\n" +
            $"failure={Failure}\nkeyboard-input-observed={InputObserved}\nowner-parity=not-validated\nseat-added-marker=successful-screen-remap-not-old-display-signal\n";

        /// <summary>Formats a captured folder for the diagnostic report.</summary>
        /// <param name="state">The captured state, if present.</param>
        /// <returns>The folder or a null marker.</returns>
        private static string FormatFolder((string? Folder, string[] Names)? state) => state?.Folder ?? "<null>";

        /// <summary>Completes observation once the removed seat has a replacement.</summary>
        /// <param name="window">The chooser window.</param>
        private void AdvanceRemoval(nint window)
        {
            if (!RemovedOriginal)
            {
                return;
            }

            ResponsiveTicksAfterRemoval++;
            if (!_removedMarker)
            {
                _removedMarker = true;
                Write("seat-removed");
            }

            if (ReconnectedDefault)
            {
                return;
            }

            if (!WireReconnected() || !TryOpenDisplay(window))
            {
                return;
            }

            AdvanceRemap(window);
        }

        /// <summary>Checks the wire marker without blocking GTK dispatch.</summary>
        /// <returns>Whether the wire has reconnected.</returns>
        private bool WireReconnected()
        {
            _wireCheck ??= Task.Run(() => File.Exists(Path.Combine(sync, "wire-reconnected")));
            if (!_wireCheck.IsCompleted)
            {
                return false;
            }

            if (_wireCheck.GetAwaiter().GetResult())
            {
                return true;
            }

            _wireCheck = null;
            return false;
        }

        /// <summary>Opens a separate display after the wire reconnects.</summary>
        /// <param name="window">The chooser window to cancel on failure.</param>
        /// <returns>Whether the separate display is available.</returns>
        private bool TryOpenDisplay(nint window)
        {
            if (_newDisplay != 0)
            {
                return true;
            }

            var opened = NativeMethods.RemapDisplayOpen(0);
            if (opened == _display)
            {
                Failure = "gdk_display_open returned the shared original display.";
                NativeMethods.Respond(window, Cancel);
                return false;
            }

            _newDisplay = opened;
            _openedDisplayIdentity = opened;
            if (_newDisplay != 0)
            {
                return true;
            }

            Failure = "gdk_display_open could not connect after wire-reconnected.";
            NativeMethods.Respond(window, Cancel);
            return false;
        }

        /// <summary>Moves the chooser to the replacement screen and checks its state.</summary>
        /// <param name="window">The chooser window.</param>
        private void AdvanceRemap(nint window)
        {
            // These borrowed objects are queried afresh and never retained across pump turns.
            var seat = NativeMethods.NestedPointerSeat(_newDisplay);
            if (seat == 0 || NativeMethods.QueuedSeatKeyboard(seat) == 0)
            {
                return;
            }

            var screen = NativeMethods.RemapDisplayScreen(_newDisplay);
            if (screen == 0)
            {
                return;
            }

            if (!_remapped)
            {
                MoveWhenReady(window, screen);
                return;
            }

            ChooserStatePreserved = IsChooserStatePreserved(window);
            TryRestoreFolder(window);
            TryRestoreSelection(window);
            if (!ChooserStatePreserved || NativeMethods.RemapWidgetScreen(window) != screen ||
                ResponsiveTicksAfterRemoval < BlockedResponsiveTicks)
            {
                return;
            }

            ReconnectedDefault = true;
            Write("seat-added");
            CompleteRemapIfNoInputRequested(window);
        }

        /// <summary>Cancels the original experiment when no input probe was requested.</summary>
        /// <param name="window">The remapped chooser.</param>
        private void CompleteRemapIfNoInputRequested(nint window)
        {
            if (Environment.GetEnvironmentVariable(SeatRemapInputVariable) == "1")
            {
                return;
            }

            CancelledWhileBlocked = gate.Started && !gate.Released && !gate.Finished;
            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Runs the optional probe only after moving to the replacement screen.</summary>
        /// <param name="window">The remapped chooser.</param>
        private void DriveInputIfEnabled(nint window)
        {
            if (!ReconnectedDefault || Environment.GetEnvironmentVariable(SeatRemapInputVariable) != "1")
            {
                return;
            }

            AdvanceInput(window);
        }

        /// <summary>Waits for a real RDP key to reach the remapped chooser.</summary>
        /// <param name="window">The remapped chooser.</param>
        private void AdvanceInput(nint window)
        {
            _input ??= new SeatRdpInput(window);
            if (_input.CallbackFailure is { } failure)
            {
                throw new InvalidOperationException("The GTK input observer failed.", failure);
            }

            if (_input.Observed)
            {
                ChooserStatePreserved = IsChooserStatePreserved(window);
                if (!ChooserStatePreserved)
                {
                    Failure = "The remapped chooser folder or selection changed after keyboard input.";
                }

                CancelledWhileBlocked = gate.Started && !gate.Released && !gate.Finished;
                NativeMethods.Respond(window, Cancel);
                return;
            }

            _inputTicks++;
            if (_inputTicks % InputRetryTicks != 1)
            {
                return;
            }

            _ = _input.TrySend();
        }

        /// <summary>Moves only after the requested initial folder is visible.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="screen">The replacement screen.</param>
        private void MoveWhenReady(nint window, nint screen)
        {
            var folder = CurrentFolder(window);
            if (folder != root)
            {
                return;
            }

            var names = SelectedNames(window);
            if (selectedFiles.Length != 0 && !MatchesRequestedSelection(names))
            {
                return;
            }

            _before = (folder, names);
            NativeMethods.RemapWindowScreen(window, screen);
            _remapped = true;
        }

        /// <summary>Compares the chooser state captured before remapping.</summary>
        /// <param name="window">The chooser window.</param>
        /// <returns>Whether its folder and selected names are unchanged.</returns>
        private bool IsChooserStatePreserved(nint window)
        {
            _after = (CurrentFolder(window), SelectedNames(window));
            _firstAfter ??= _after;
            return _before.HasValue && _after.Value.Folder == _before.Value.Folder &&
                _after.Value.Names.SequenceEqual(_before.Value.Names, StringComparer.Ordinal);
        }

        /// <summary>Optionally probes explicit restoration after recording the changed state.</summary>
        /// <param name="window">The chooser window.</param>
        private void TryRestoreFolder(nint window)
        {
            if (ChooserStatePreserved || RestoreAttempted || _before?.Folder is not { Length: > 0 } folder ||
                Environment.GetEnvironmentVariable(SeatRemapRestoreVariable) != "1")
            {
                return;
            }

            RestoreAttempted = true;
            RestoreAccepted = NativeMethods.SetCurrentFolder(window, folder) != 0;
        }

        /// <summary>Experiments with restoring an exact subset after folder restoration.</summary>
        /// <param name="window">The chooser window.</param>
        private void TryRestoreSelection(nint window)
        {
            if (SequentialRemapSelectionEnabled)
            {
                TryRestoreSelectionSequentially(window);
                return;
            }

            TryRestoreSelectionBySelectAll(window);
        }

        /// <summary>Experiments with selecting all visible names before excluding the others.</summary>
        /// <param name="window">The chooser window.</param>
        private void TryRestoreSelectionBySelectAll(nint window)
        {
            if (excludedFile is null || ChooserStatePreserved || !RestoreAccepted || CurrentFolder(window) != root || !_before.HasValue)
            {
                return;
            }

            NativeMethods.SelectAll(window);
            var available = SelectedNames(window);
            if (Array.IndexOf(available, excludedFile) < 0 || !ContainsEveryName(available, _before.Value.Names))
            {
                return;
            }

            SelectionRestoreAttempted = true;
            foreach (var name in available)
            {
                if (Array.IndexOf(_before.Value.Names, name) < 0)
                {
                    NativeMethods.RemapUnselectFilename(FileChooser(window), name);
                }
            }
        }

        /// <summary>Requests one missing captured filename per observed GTK selection transition.</summary>
        /// <param name="window">The chooser window, driven under the existing scenario deadline.</param>
        private void TryRestoreSelectionSequentially(nint window)
        {
            if (excludedFile is null || !RestoreAccepted || !_before.HasValue || CurrentFolder(window) != _before.Value.Folder)
            {
                return;
            }

            var names = SelectedNames(window);
            if (!ObserveSequentialRequest(names))
            {
                return;
            }

            SequentialSelectionRestored = SelectionRestoreAttempted && Array.IndexOf(names, excludedFile) < 0 &&
                names.Order(StringComparer.Ordinal).SequenceEqual(_before.Value.Names.Order(StringComparer.Ordinal), StringComparer.Ordinal);
            foreach (var name in _before.Value.Names)
            {
                if (Array.IndexOf(names, name) >= 0)
                {
                    continue;
                }

                SelectionRestoreAttempted = true;
                _ = NativeMethods.RemapSelectFilename(FileChooser(window), name);
                _sequentialRequests.Add(name);
                _pendingSequentialName = name;
                return;
            }
        }

        /// <summary>Waits until GTK reports the last requested filename.</summary>
        /// <param name="names">The current selection.</param>
        /// <returns>Whether another selection can be requested.</returns>
        private bool ObserveSequentialRequest(string[] names)
        {
            if (_pendingSequentialName is not { } pending)
            {
                return true;
            }

            if (Array.IndexOf(names, pending) < 0)
            {
                return false;
            }

            foreach (var previouslyObserved in _sequentialObserved)
            {
                if (Array.IndexOf(names, previouslyObserved) < 0)
                {
                    throw new InvalidOperationException("GTK dropped a previously restored filename while selecting another.");
                }
            }

            _sequentialObserved.Add(pending);
            _pendingSequentialName = null;
            return true;
        }

        /// <summary>Connects the display callbacks once the blocked probe has started.</summary>
        /// <param name="window">The visible chooser.</param>
        /// <returns>Whether observation is ready.</returns>
        private bool TryInitialize(nint window)
        {
            if (!PrepareInitialSelection(window))
            {
                return false;
            }

            var gdk = NativeMethods.EscapeGdkWindow(window);
            _display = gdk == 0 ? 0 : NativeMethods.EscapeGdkDisplay(gdk);
            if (_display == 0 || NativeMethods.IsInstance(_display, NativeMethods.NestedWaylandDisplayType()) == 0)
            {
                Failure = "A native GDK Wayland display is required.";
                NativeMethods.Respond(window, Cancel);
                return false;
            }

            _original = NativeMethods.NestedPointerSeat(_display);
            if (_original == 0)
            {
                return false;
            }

            Probe = Backend.GetField("_folderRootProbe", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend);
            SeatSignalHandler removed = ObserveRemoved;
            _signals = (removed, 0);
            _signals.RemovedId = (nuint)Call(ConnectMethod, _display, "seat-removed", Marshal.GetFunctionPointerForDelegate(removed), (nint)0, (nint)0, 0)!;
            if (_signals.RemovedId == 0)
            {
                Failure = "The native display seat lifecycle handlers were not connected.";
                NativeMethods.Respond(window, Cancel);
                return false;
            }

            _ready = true;
            Write("chooser-ready");
            return true;
        }

        /// <summary>Waits until an optional file is selected before the seat is disconnected.</summary>
        /// <param name="window">The chooser window.</param>
        /// <returns>Whether the requested selection is visible to GTK.</returns>
        private bool PrepareInitialSelection(nint window)
        {
            if (selectedFiles.Length == 0)
            {
                return true;
            }

            if (CurrentFolder(window) != root)
            {
                return false;
            }

            _initialSelection = SelectedNames(window);
            if (!AdvanceInitialSelection(window))
            {
                return false;
            }

            return MatchesRequestedSelection(_initialSelection);
        }

        /// <summary>Advances the test's initial selection and sentinel exclusion.</summary>
        /// <param name="window">The chooser window.</param>
        /// <returns>Whether the requested selection may be checked.</returns>
        private bool AdvanceInitialSelection(nint window)
        {
            if (excludedFile is not null && !_excludedInitially && Array.IndexOf(_initialSelection, excludedFile) >= 0)
            {
                NativeMethods.RemapUnselectFilename(FileChooser(window), excludedFile);
                _excludedInitially = true;
                return false;
            }

            if (_selectionRequests == 0)
            {
                _selectionRequests++;
                if (selectedFiles.Length > 1)
                {
                    NativeMethods.SelectAll(window);
                }
                else if (NativeMethods.RemapSelectFilename(FileChooser(window), selectedFiles[0]) == 0)
                {
                    Failure = "GTK rejected the initial file selection.";
                    NativeMethods.Respond(window, Cancel);
                }

                return false;
            }

            if (excludedFile is null || _excludedInitially)
            {
                return true;
            }

            NativeMethods.SelectAll(window);
            return false;
        }

        /// <summary>Checks the requested set independently of GTK's selection order.</summary>
        /// <param name="names">The names reported by GTK.</param>
        /// <returns>Whether the requested files are selected.</returns>
        private bool MatchesRequestedSelection(string[] names) =>
            names.Order(StringComparer.Ordinal).SequenceEqual(selectedFiles.Order(StringComparer.Ordinal), StringComparer.Ordinal);

        /// <summary>Queues marker output without waiting on GTK's owner thread.</summary>
        /// <param name="name">The marker file name.</param>
        private void Write(string name) => _writes.Add(File.WriteAllTextAsync(Path.Combine(sync, name), Describe()));

        /// <summary>Records the real removal of the previously observed default seat.</summary>
        /// <param name="display">The display.</param>
        /// <param name="seat">The borrowed address.</param>
        /// <param name="data">Unused data.</param>
        private void ObserveRemoved(nint display, nint seat, nint data) => RemovedOriginal |= display == _display && seat == _original;
    }
}
