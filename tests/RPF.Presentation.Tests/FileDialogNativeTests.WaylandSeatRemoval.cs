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
    /// <summary>Checks real Weston RDP seat removal and reconnection during blocked startup.</summary>
    /// <remarks>This test sends no keyboard input and does not validate held keys or repeat cancellation.</remarks>
    /// <returns>The assertion task.</returns>
    [Test]
    public Task WaylandSeatRemovalAndReconnectWhileRootProbeIsBlocked() => VerifyWaylandSeatRemoval(folder: false);

    /// <summary>Checks seat removal and reconnection while an open-folder chooser is starting.</summary>
    /// <remarks>This test sends no keyboard input and does not validate held keys or repeat cancellation.</remarks>
    /// <returns>The assertion task.</returns>
    [Test]
    public Task WaylandFolderSeatRemovalAndReconnectWhileRootProbeIsBlocked() => VerifyWaylandSeatRemoval(folder: true);

    /// <summary>Runs the real-seat scenario with a file or folder chooser.</summary>
    /// <param name="folder">Whether to use an open-folder chooser.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyWaylandSeatRemoval(bool folder)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST") != "1")
        {
            Skip.Test("Use the isolated Weston RDP seat runner with RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST=1.");
            return;
        }

        if (!HasIsolatedKeyboardFailureDirectories())
        {
            Skip.Test("Use separate fresh rpf-dialog-test-* data and state directories under the system temporary directory.");
            return;
        }

        var sync = GetSeatRemovalSyncDirectory();
        var root = Directory.CreateTempSubdirectory("rpf-seat-chooser-");
        var gate = new RootProbeGate(RunOnGtkWorker(static () => Environment.CurrentManagedThreadId));
        CommonItemDialog model = folder
            ? new OpenFolderDialog { InitialDirectory = root.FullName, RootDirectory = root.FullName, AddToRecent = false }
            : new OpenFileDialog { InitialDirectory = root.FullName, RootDirectory = root.FullName, AddToRecent = false };
        Func<string, bool> exists = gate.Exists;
        var backend = RunOnGtkWorker(() => (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, exists], null)!);
        var state = new SeatRemovalObservation(gate, backend, sync);
        try
        {
            var accepted = Drive(() => RunOnGtkWorker(() => (bool)InvokeBackend(backend, "Show")!), state.Step, maximumTicks: 500);
            await state.FinishWrites();
            var cleanup = RunOnGtkWorker(() => InspectKeyboardFailureCleanup(backend, state.Probe));
            await Assert.That(state.Failure).IsNull();
            await Assert.That(state.RemovedOriginal).IsTrue();
            await Assert.That(state.AddedAfterRemoval).IsTrue();
            await Assert.That(state.ReconnectedDefault).IsTrue();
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
            _ = RunOnGtkWorker(() =>
            {
                state.Detach();
                backend.Dispose();
                return true;
            });
            gate.Release();
            gate.WaitForFinish();
            await state.FinishWrites();
            await File.WriteAllTextAsync(Path.Combine(sync, "observations.txt"), state.Describe());
            root.Delete(recursive: true);
        }

        await Assert.That(gate.Finished).IsTrue();
        await Assert.That(gate.TimedOut).IsFalse();
        await File.WriteAllTextAsync(Path.Combine(sync, "chooser-complete"), "cancelled; cleanup verified; no keyboard/repeat validation\n");
    }

    /// <summary>Validates a fresh harness-owned marker directory separate from GTK state.</summary>
    /// <returns>The absolute marker directory.</returns>
    private static string GetSeatRemovalSyncDirectory()
    {
        var value = Environment.GetEnvironmentVariable("RPF_SEAT_TEST_SYNC_DIR");
        if (string.IsNullOrEmpty(value) || !Path.IsPathFullyQualified(value))
        {
            throw new InvalidOperationException("RPF_SEAT_TEST_SYNC_DIR must name an absolute private marker directory.");
        }

        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
        var temporary = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())) + Path.DirectorySeparatorChar;
        if (!IsFreshSeatRemovalDirectory(path, temporary))
        {
            throw new InvalidOperationException("The marker directory must be a fresh, non-link rpf-seat-test-* directory under the system temporary directory.");
        }

        foreach (var variable in new[] { DataHomeVariable, "XDG_STATE_HOME" })
        {
            if (OverlapsStateDirectory(path, variable))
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
    private static bool IsFreshSeatRemovalDirectory(string path, string temporary)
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
    private static bool OverlapsStateDirectory(string path, string variable)
    {
        var state = Environment.GetEnvironmentVariable(variable)!;
        var statePath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(state));
        return path == statePath || path.StartsWith(statePath + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            statePath.StartsWith(path + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    /// <summary>Observes native display signals without retaining removed seats or blocking GTK.</summary>
    /// <param name="gate">The blocked startup probe.</param>
    /// <param name="backend">The native chooser backend.</param>
    /// <param name="sync">The private harness marker directory.</param>
    private sealed class SeatRemovalObservation(RootProbeGate gate, IDisposable backend, string sync)
    {
        /// <summary>The round trip must finish before the probe's thirty-second watchdog.</summary>
        private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(20);

        /// <summary>The monotonic scenario clock.</summary>
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        /// <summary>Pending local marker writes, awaited only outside GTK dispatch.</summary>
        private readonly List<Task> _writes = [];

        /// <summary>The display, whose lifetime is owned by GTK.</summary>
        private nint _display;

        /// <summary>The original seat address, compared only and never dereferenced.</summary>
        private nint _original;

        /// <summary>The latest seat-added address, compared only and never dereferenced.</summary>
        private nint _added;

        /// <summary>The rooted callbacks and native connection identifiers.</summary>
        private (SeatSignalHandler? Removed, SeatSignalHandler? Added, nuint RemovedId, nuint AddedId) _signals;

        /// <summary>Whether readiness was queued.</summary>
        private bool _ready;

        /// <summary>Whether the removal marker was queued.</summary>
        private bool _removedMarker;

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

        /// <summary>Gets whether a real seat-added callback followed removal.</summary>
        internal bool AddedAfterRemoval { get; private set; }

        /// <summary>Gets whether GTK exposed the newly added seat as its current default.</summary>
        internal bool ReconnectedDefault { get; private set; }

        /// <summary>Gets the responsive pump ticks following removal.</summary>
        internal int ResponsiveTicksAfterRemoval { get; private set; }

        /// <summary>Gets whether cancellation happened before releasing the probe.</summary>
        internal bool CancelledWhileBlocked { get; private set; }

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

            AdvanceRemoval(window);
        }

        /// <summary>Awaits marker I/O outside the native pump.</summary>
        /// <returns>The completion task.</returns>
        internal Task FinishWrites() => Task.WhenAll(_writes);

        /// <summary>Disconnects the display callbacks before backend disposal.</summary>
        internal void Detach()
        {
            if (_signals.RemovedId != 0)
            {
                _ = Call("Disconnect", _display, _signals.RemovedId);
            }

            if (_signals.AddedId != 0)
            {
                _ = Call("Disconnect", _display, _signals.AddedId);
            }

            GC.KeepAlive(_signals.Removed);
            GC.KeepAlive(_signals.Added);
            _signals = default;
        }

        /// <summary>Formats evidence without claiming keyboard or repeat validation.</summary>
        /// <returns>The observation report.</returns>
        internal string Describe() =>
            $"original=0x{_original:x}\nadded=0x{_added:x}\nremoved-original={RemovedOriginal}\n" +
            $"added-after-removal={AddedAfterRemoval}\nreconnected-default={ReconnectedDefault}\n" +
            $"responsive-ticks-after-removal={ResponsiveTicksAfterRemoval}\ncancelled-while-blocked={CancelledWhileBlocked}\n" +
            $"failure={Failure}\nkeyboard-input=none\nheld-key-and-repeat-validation=not-performed\n";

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

            if (ReconnectedDefault || !AddedAfterRemoval || NativeMethods.NestedPointerSeat(_display) != _added ||
                ResponsiveTicksAfterRemoval < BlockedResponsiveTicks)
            {
                return;
            }

            ReconnectedDefault = true;
            Write("seat-added");
            CancelledWhileBlocked = gate.Started && !gate.Released && !gate.Finished;
            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Connects the display callbacks once the blocked probe has started.</summary>
        /// <param name="window">The visible chooser.</param>
        /// <returns>Whether observation is ready.</returns>
        private bool TryInitialize(nint window)
        {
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
            SeatSignalHandler added = ObserveAdded;
            _signals = (removed, added, 0, 0);
            _signals.RemovedId = (nuint)Call(ConnectMethod, _display, "seat-removed", Marshal.GetFunctionPointerForDelegate(removed), (nint)0, (nint)0, 0)!;
            _signals.AddedId = (nuint)Call(ConnectMethod, _display, "seat-added", Marshal.GetFunctionPointerForDelegate(added), (nint)0, (nint)0, 0)!;
            if (_signals.RemovedId == 0 || _signals.AddedId == 0)
            {
                Failure = "The native display seat lifecycle handlers were not connected.";
                NativeMethods.Respond(window, Cancel);
                return false;
            }

            _ready = true;
            Write("chooser-ready");
            return true;
        }

        /// <summary>Queues marker output without waiting on GTK's owner thread.</summary>
        /// <param name="name">The marker file name.</param>
        private void Write(string name) => _writes.Add(File.WriteAllTextAsync(Path.Combine(sync, name), Describe()));

        /// <summary>Records the real removal of the previously observed default seat.</summary>
        /// <param name="display">The display.</param>
        /// <param name="seat">The borrowed address.</param>
        /// <param name="data">Unused data.</param>
        private void ObserveRemoved(nint display, nint seat, nint data) => RemovedOriginal |= display == _display && seat == _original;

        /// <summary>Records only native additions after the original seat was removed.</summary>
        /// <param name="display">The display.</param>
        /// <param name="seat">The borrowed address.</param>
        /// <param name="data">Unused data.</param>
        private void ObserveAdded(nint display, nint seat, nint data)
        {
            if (display != _display || !RemovedOriginal || seat == 0)
            {
                return;
            }

            _added = seat;
            AddedAfterRemoval = true;
        }
    }
}
