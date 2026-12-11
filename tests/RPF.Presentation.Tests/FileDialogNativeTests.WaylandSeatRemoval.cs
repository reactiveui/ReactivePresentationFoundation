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
    /// <summary>Enables the same-display replacement-seat input probe.</summary>
    private const string SeatRemovalInputVariable = "RPF_RUN_WAYLAND_SEAT_REMOVAL_INPUT";

    /// <summary>Requires held-key observations across removal.</summary>
    private const string SeatRemovalHeldVariable = "RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_KEY";

    /// <summary>One initial press followed by at least one repeated press.</summary>
    private const int MinimumHeldPresses = 2;

    /// <summary>The custom GTK folder chooser acceptance response.</summary>
    private const int SeatFolderAcceptResponse = 1;

    /// <summary>The GDK key press event kind.</summary>
    private const int SeatKeyPressEvent = 8;

    /// <summary>The GDK key release event kind.</summary>
    private const int SeatKeyReleaseEvent = 9;

    /// <summary>Gets whether Return is selected for the opt-in held acceptance probe.</summary>
    private static bool HeldReturn => Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_RETURN") == "1";

    /// <summary>Gets the keysym submitted by the same-display fixture.</summary>
    private static uint SeatRemovalKey => HeldReturn ? 0xff0dU : 0xffc5U;

    /// <summary>Checks real Weston RDP seat removal and reconnection during blocked startup.</summary>
    /// <remarks>Opt-in input probes check replacement F8 and held F8 repeat retirement.</remarks>
    /// <returns>The assertion task.</returns>
    [Test]
    public Task WaylandSeatRemovalAndReconnectWhileRootProbeIsBlocked() => VerifyWaylandSeatRemoval(folder: false);

    /// <summary>Checks seat removal and reconnection while an open-folder chooser is starting.</summary>
    /// <remarks>Opt-in probes check replacement F8, held repeat retirement, and held Return followed by one fresh acceptance.</remarks>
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

        ValidateHeldSeatEnvironment(folder);
        var sync = GetSeatRemovalSyncDirectory();
        var root = Directory.CreateTempSubdirectory("rpf-seat-chooser-");
        var gate = new RootProbeGate(RunOnGtkWorker(static () => Environment.CurrentManagedThreadId));
        CommonItemDialog model = folder
            ? new OpenFolderDialog { InitialDirectory = root.FullName, RootDirectory = root.FullName, AddToRecent = false }
            : new OpenFileDialog { InitialDirectory = root.FullName, RootDirectory = root.FullName, AddToRecent = false };
        Func<string, bool> exists = gate.Exists;
        var backend = RunOnGtkWorker(() => (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, exists], null)!);
        var state = new SeatRemovalObservation(gate, backend, sync, root.FullName);
        try
        {
            var accepted = Drive(() => RunOnGtkWorker(() => (bool)InvokeBackend(backend, "Show")!), state.Step, maximumTicks: 500);
            state.AcceptedResult = accepted;
            await state.FinishWrites();
            var cleanup = RunOnGtkWorker(() => InspectKeyboardFailureCleanup(backend, state.Probe));
            await Assert.That(state.Failure).IsNull();
            await Assert.That(state.RemovedOriginal).IsTrue();
            await Assert.That(state.AddedAfterRemoval).IsTrue();
            await Assert.That(state.ReconnectedDefault).IsTrue();
            await AssertSeatRemovalInput(state);

            await Assert.That(state.ResponsiveTicksAfterRemoval >= BlockedResponsiveTicks).IsTrue();
            await Assert.That(state.CancelledWhileBlocked).IsEqualTo(!HeldReturn);
            await Assert.That(accepted).IsEqualTo(HeldReturn);
            await Assert.That(!HeldReturn || state.FreshReturnSubmitted).IsTrue();
            await AssertHeldReturnSelection(backend, root.FullName);

            await Assert.That(gate.WorkerThread).IsTrue();
            await Assert.That(gate.Finished).IsEqualTo(HeldReturn);
            await AssertSeatRemovalCleanup(cleanup);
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
        await WriteSeatRemovalCompletion(sync, state.ReplacementInputObserved);
    }

    /// <summary>Checks the exact native folder result after a deliberate fresh Return.</summary>
    /// <param name="backend">The accepted native chooser.</param>
    /// <param name="expectedFolder">The fixture root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertHeldReturnSelection(IDisposable backend, string expectedFolder)
    {
        if (!HeldReturn)
        {
            return;
        }

        var names = RunOnGtkWorker(() => (string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!);
        await Assert.That(names.SequenceEqual([expectedFolder])).IsTrue();
    }

    /// <summary>Checks the optional replacement-seat input and focus-only click observations.</summary>
    /// <param name="state">The completed native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertSeatRemovalInput(SeatRemovalObservation state)
    {
        if (Environment.GetEnvironmentVariable(SeatRemovalInputVariable) != "1")
        {
            return;
        }

        await Assert.That(state.ReplacementInputObserved).IsTrue();
        if (Environment.GetEnvironmentVariable(SeatRemovalHeldVariable) == "1")
        {
            await Assert.That(state.OriginalHeldPresses >= MinimumHeldPresses).IsTrue();
            await Assert.That(state.OriginalEarlyReleases).IsEqualTo(0);
            await Assert.That(state.OldInputQuiet).IsTrue();
            await Assert.That(state.StaleHeldEvents).IsEqualTo(0);
            await Assert.That(HeldReturn || state.ReplacementReleaseObserved).IsTrue();
            await Assert.That(state.ReplacementFocusQuiet).IsTrue();
        }

        if (Environment.GetEnvironmentVariable("RPF_SEAT_TEST_FOCUS_EMPTY_LIST") != "1")
        {
            return;
        }

        await Assert.That(state.FocusBeforeVerified).IsTrue();
        await Assert.That(state.FocusAfterVerified).IsTrue();
    }

    /// <summary>Rejects incomplete direct-client configuration for the held-key scenario.</summary>
    /// <param name="folder">Whether the scenario uses a folder chooser.</param>
    private static void ValidateHeldSeatEnvironment(bool folder)
    {
        if (HeldReturn && !folder)
        {
            throw new InvalidOperationException("Held Return currently requires the folder chooser test.");
        }

        if (HeldReturn && Environment.GetEnvironmentVariable(SeatRemovalHeldVariable) != "1")
        {
            throw new InvalidOperationException("Held Return requires held-key mode from the isolated runner.");
        }

        if (Environment.GetEnvironmentVariable(SeatRemovalHeldVariable) != "1")
        {
            return;
        }

        if (Environment.GetEnvironmentVariable(SeatRemovalInputVariable) == "1" &&
            Environment.GetEnvironmentVariable("RPF_SEAT_TEST_FOCUS_EMPTY_LIST") == "1" &&
            Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_SEAT_REMAP_TEST") != "1")
        {
            return;
        }

        throw new InvalidOperationException("Held-key mode requires same-display removal, replacement input and guarded empty-list focus.");
    }

    /// <summary>Publishes the completed chooser state to the isolated runner.</summary>
    /// <param name="sync">The private synchronization directory.</param>
    /// <param name="observed">Whether input arrived on the replacement seat.</param>
    /// <returns>The asynchronous file write.</returns>
    private static Task WriteSeatRemovalCompletion(string sync, bool observed) =>
        File.WriteAllTextAsync(
            Path.Combine(sync, "chooser-complete"),
            $"accepted={HeldReturn}; cleanup verified; replacement key observed={observed}; held-key mode={Environment.GetEnvironmentVariable(SeatRemovalHeldVariable) == "1"}\n");

    /// <summary>Checks the chooser and startup guard cleanup after seat removal.</summary>
    /// <param name="cleanup">The captured cleanup state.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertSeatRemovalCleanup((bool closed, bool cancelled, bool detached, bool presentation, bool keyMonitorDisconnected) cleanup)
    {
        await Assert.That(cleanup.closed).IsTrue();
        await Assert.That(cleanup.cancelled).IsEqualTo(!HeldReturn);
        await Assert.That(cleanup.detached).IsTrue();
        await Assert.That(cleanup.presentation).IsFalse();
        await Assert.That(cleanup.keyMonitorDisconnected).IsTrue();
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
    /// <param name="expectedFolder">The empty chooser fixture directory.</param>
    private sealed class SeatRemovalObservation(RootProbeGate gate, IDisposable backend, string sync, string expectedFolder)
    {
        /// <summary>The native signal disconnection method name.</summary>
        private const string DisconnectMethod = "Disconnect";

        /// <summary>Spacing between input attempts in GTK driver ticks.</summary>
        private const uint InputRetryTicks = 10;

        /// <summary>The round trip must finish before the probe's thirty-second watchdog.</summary>
        private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(20);

        /// <summary>The bounded interval allowed for already queued old input.</summary>
        private static readonly TimeSpan InputDrain = TimeSpan.FromMilliseconds(250);

        /// <summary>The quiet interval required after replacement focus before fresh input.</summary>
        private static readonly TimeSpan FocusQuiet = TimeSpan.FromMilliseconds(750);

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

        /// <summary>The optional input sender.</summary>
        private SeatRdpInput? _input;

        /// <summary>The rooted replacement-seat input observer.</summary>
        private InputSignalHandler? _inputHandler;

        /// <summary>The rooted chooser finalization observer.</summary>
        private InputWeakHandler? _inputWeakHandler;

        /// <summary>The borrowed observed chooser, or zero after finalization.</summary>
        private nint _inputWindow;

        /// <summary>The input signal connection, or zero after finalization.</summary>
        private nuint _inputSignal;

        /// <summary>The key-release signal connection.</summary>
        private nuint _releaseSignal;

        /// <summary>Whether the original hold was submitted exactly once.</summary>
        private bool _holdSubmitted;

        /// <summary>Whether the witnessed repeat marker was queued.</summary>
        private bool _holdMarker;

        /// <summary>The monotonic start of the post-release drain interval.</summary>
        private TimeSpan? _drainStart;

        /// <summary>The monotonic start of the post-focus quiet interval.</summary>
        private TimeSpan? _focusQuietStart;

        /// <summary>The probe-completion quiet interval preceding deliberate Return.</summary>
        private TimeSpan? _probeQuietStart;

        /// <summary>Whether replacement input has been deliberately submitted.</summary>
        private bool _replacementSubmitted;

        /// <summary>The rooted key-release observer.</summary>
        private InputSignalHandler? _releaseHandler;

        /// <summary>The number of input driver ticks.</summary>
        private uint _inputTicks;

        /// <summary>The number of F8 attempts submitted to the isolated RDP client.</summary>
        private int _inputAttempts;

        /// <summary>The number of attempts whose press and release were submitted.</summary>
        private int _inputSubmissions;

        /// <summary>The first exception captured by the input observer.</summary>
        private Exception? _inputFailure;

        /// <summary>Receives a real GdkDisplay seat lifecycle signal.</summary>
        /// <param name="display">The source display.</param>
        /// <param name="seat">The borrowed seat, used solely for address equality.</param>
        /// <param name="data">Unused callback data.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void SeatSignalHandler(nint display, nint seat, nint data);

        /// <summary>Observes a native key press and its borrowed event.</summary>
        /// <param name="window">The signal source.</param>
        /// <param name="inputEvent">The borrowed native event.</param>
        /// <param name="data">Unused callback data.</param>
        /// <returns>Zero to continue dispatch.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int InputSignalHandler(nint window, nint inputEvent, nint data);

        /// <summary>Forgets the chooser if GTK finalizes it before cleanup.</summary>
        /// <param name="data">Unused callback data.</param>
        /// <param name="instance">The finalized object identity.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void InputWeakHandler(nint data, nint instance);

        /// <summary>Gets whether Cancel held GTK child focus before the original Return setup.</summary>
        internal bool OriginalCancelFocused { get; private set; }

        /// <summary>Gets or sets the completed Show result for early-close diagnostics.</summary>
        internal bool? AcceptedResult { get; set; }

        /// <summary>Gets whether exactly one fresh Return pair was submitted.</summary>
        internal bool FreshReturnSubmitted { get; private set; }

        /// <summary>Gets the original probe for post-cancel cleanup inspection.</summary>
        internal object? Probe { get; private set; }

        /// <summary>Gets whether the native callback identified the original seat.</summary>
        internal bool RemovedOriginal { get; private set; }

        /// <summary>Gets whether a real seat-added callback followed removal.</summary>
        internal bool AddedAfterRemoval { get; private set; }

        /// <summary>Gets whether GTK exposed the newly added seat as its current default.</summary>
        internal bool ReconnectedDefault { get; private set; }

        /// <summary>Gets whether F8 arrived from the replacement seat on the original display.</summary>
        internal bool ReplacementInputObserved { get; private set; }

        /// <summary>Gets original-seat F8 presses following one submitted hold.</summary>
        internal int OriginalHeldPresses { get; private set; }

        /// <summary>Gets chooser-observed releases before seat removal.</summary>
        internal int OriginalEarlyReleases { get; private set; }

        /// <summary>Gets events after the allowed drain and before replacement input.</summary>
        internal int StaleHeldEvents { get; private set; }

        /// <summary>Gets whether the bounded quiet interval completed.</summary>
        internal bool OldInputQuiet { get; private set; }

        /// <summary>Gets whether replacement-seat F8 release arrived.</summary>
        internal bool ReplacementReleaseObserved { get; private set; }

        /// <summary>Gets whether replacement focus remained quiet before deliberate fresh input.</summary>
        internal bool ReplacementFocusQuiet { get; private set; }

        /// <summary>Gets whether the optional click had a verified initial folder and empty selection.</summary>
        internal bool FocusBeforeVerified => _input?.FocusBeforeVerified == true;

        /// <summary>Gets whether the optional click preserved folder and selection after native dispatch.</summary>
        internal bool FocusAfterVerified => _input?.FocusAfterVerified == true;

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
            if (message || _clock.Elapsed >= Deadline || (gate.Finished && !HeldReturn))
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
                AdvanceHeldInput(window);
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
            StopInputObservation();
            if (_signals.RemovedId != 0)
            {
                _ = Call(DisconnectMethod, _display, _signals.RemovedId);
            }

            if (_signals.AddedId != 0)
            {
                _ = Call(DisconnectMethod, _display, _signals.AddedId);
            }

            GC.KeepAlive(_signals.Removed);
            GC.KeepAlive(_signals.Added);
            _signals = default;
        }

        /// <summary>Formats the observed native lifecycle and optional input evidence.</summary>
        /// <returns>The observation report.</returns>
        internal string Describe() =>
            $"original=0x{_original:x}\nadded=0x{_added:x}\nremoved-original={RemovedOriginal}\n" +
            $"added-after-removal={AddedAfterRemoval}\nreconnected-default={ReconnectedDefault}\n" +
            $"responsive-ticks-after-removal={ResponsiveTicksAfterRemoval}\ncancelled-while-blocked={CancelledWhileBlocked}\n" +
            $"accepted-result={AcceptedResult}\noriginal-cancel-focused={OriginalCancelFocused}\nfailure={Failure}\nkey-attempts={_inputAttempts}\nkey-submissions={_inputSubmissions}\n" +
            $"replacement-key-observed={ReplacementInputObserved}\nreplacement-key-release={ReplacementReleaseObserved}\n" +
            $"original-held-presses={OriginalHeldPresses}\noriginal-early-releases={OriginalEarlyReleases}\n" +
            $"old-input-quiet={OldInputQuiet}\nstale-held-events={StaleHeldEvents}\n" +
            $"replacement-focus-quiet={ReplacementFocusQuiet}\nheld-return={HeldReturn}\nfresh-return-submitted={FreshReturnSubmitted}\n" +
            (_input?.FocusDiagnostics ?? "focus-phase=input-observer-not-created\n");

        /// <summary>Focuses the native accept widget only after startup and its quiet interval.</summary>
        /// <param name="window">The live chooser.</param>
        /// <returns>Whether GTK verifies the accept widget has child focus.</returns>
        private static bool FocusFreshReturnAcceptance(nint window)
        {
            var accept = NativeMethods.ResponseWidget(window, SeatFolderAcceptResponse);
            if (accept == 0 || NativeMethods.InitialHintSensitive(accept) == 0)
            {
                return false;
            }

            NativeMethods.EscapeGrabFocus(accept);
            return NativeMethods.GtkWindowFocus(window) == accept;
        }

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
            if (Environment.GetEnvironmentVariable(SeatRemovalInputVariable) == "1")
            {
                return;
            }

            CancelledWhileBlocked = gate.Started && !gate.Released && !gate.Finished;
            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Drives optional input only after the replacement is GTK's default seat.</summary>
        /// <param name="window">The chooser still on its original display.</param>
        private void DriveInputIfEnabled(nint window)
        {
            if (!ReconnectedDefault || Environment.GetEnvironmentVariable(SeatRemovalInputVariable) != "1")
            {
                return;
            }

            AdvanceInput(window);
        }

        /// <summary>Witnesses one held press and repeat before permitting disconnect, then drains old input.</summary>
        /// <param name="window">The original chooser.</param>
        private void AdvanceHeldInput(nint window)
        {
            if (Environment.GetEnvironmentVariable(SeatRemovalHeldVariable) != "1" || !_ready)
            {
                return;
            }

            if (!RemovedOriginal)
            {
                AdvanceOriginalHold(window);
                return;
            }

            if (OldInputQuiet || !File.Exists(Path.Combine(sync, "held-key-released")))
            {
                return;
            }

            _drainStart ??= _clock.Elapsed;
            if (_clock.Elapsed - _drainStart.Value < TimeSpan.FromSeconds(1))
            {
                return;
            }

            if (StaleHeldEvents != 0)
            {
                throw new InvalidOperationException("Held-key events continued after the 250ms old-input drain interval.");
            }

            OldInputQuiet = true;
            _input!.StopObserving();
            _input = new(window);
            Write("old-input-quiet");
        }

        /// <summary>Focuses the original seat and submits one press without release.</summary>
        /// <param name="window">The chooser on its original seat.</param>
        private void AdvanceOriginalHold(nint window)
        {
            if (!PrepareInputObservation(window) || !_input!.TryFocusEmptyList(window, expectedFolder, _original))
            {
                return;
            }

            PrepareOriginalReturnFocus(window);

            if (!_holdSubmitted)
            {
                _holdSubmitted = _input.TryHold();
                if (HeldReturn && !_holdSubmitted)
                {
                    throw new InvalidOperationException("The single original Return hold submission failed.");
                }

                return;
            }

            if (OriginalEarlyReleases != 0)
            {
                throw new InvalidOperationException("The original held key was released before disconnect; held-repeat proof is invalid.");
            }

            if (OriginalHeldPresses < MinimumHeldPresses || _holdMarker)
            {
                return;
            }

            _holdMarker = true;
            Write("original-held-repeat");
        }

        /// <summary>Clears Cancel child focus only in the explicitly selected Return setup.</summary>
        /// <param name="window">The live original-seat chooser.</param>
        private void PrepareOriginalReturnFocus(nint window)
        {
            if (!HeldReturn || _holdSubmitted)
            {
                return;
            }

            OriginalCancelFocused = NativeMethods.GtkWindowFocus(window) == NativeMethods.ResponseWidget(window, Cancel);
            if (Environment.GetEnvironmentVariable("RPF_SEAT_TEST_RETURN_CLEAR_CANCEL_FOCUS") != "1")
            {
                return;
            }

            NativeMethods.SeatSetFocus(window, 0);
            if (NativeMethods.GtkWindowFocus(window) == 0)
            {
                return;
            }

            throw new InvalidOperationException("Return setup could not clear native Cancel child focus.");
        }

        /// <summary>Classifies only witnessed F8 events without retaining any native event or seat.</summary>
        /// <param name="inputEvent">The borrowed event.</param>
        /// <param name="release">Whether this callback is a release.</param>
        private void ObserveInputEvent(nint inputEvent, bool release)
        {
            if (NativeMethods.HeldKeyValue(inputEvent, out var key) == 0 || key != SeatRemovalKey)
            {
                return;
            }

            var seat = NativeMethods.HeldEventSeat(inputEvent);
            ObserveOriginalInput(seat, release);
            ObserveRetiredInput(seat);
            if (!ReconnectedDefault || !_replacementSubmitted || seat != _added || _added == 0)
            {
                return;
            }

            ReplacementInputObserved |= !release;
            ReplacementReleaseObserved |= release;
        }

        /// <summary>Counts original-seat input before disconnection.</summary>
        /// <param name="seat">The borrowed identity, never dereferenced.</param>
        /// <param name="release">Whether this is a release.</param>
        private void ObserveOriginalInput(nint seat, bool release)
        {
            if (RemovedOriginal || seat != _original || !_holdSubmitted)
            {
                return;
            }

            OriginalHeldPresses += release ? 0 : 1;
            OriginalEarlyReleases += release ? 1 : 0;
        }

        /// <summary>Rejects input from retired sources after the bounded drain.</summary>
        /// <param name="seat">The borrowed event seat identity.</param>
        private void ObserveRetiredInput(nint seat)
        {
            if (!RemovedOriginal || (_replacementSubmitted && seat == _added) || !_drainStart.HasValue ||
                _clock.Elapsed - _drainStart.Value < InputDrain)
            {
                return;
            }

            StaleHeldEvents++;
        }

        /// <summary>Observes release without propagating exceptions through GTK.</summary>
        /// <param name="window">The signal source.</param>
        /// <param name="inputEvent">The borrowed event.</param>
        /// <param name="data">Unused callback data.</param>
        /// <returns>Zero to continue dispatch.</returns>
        private int ObserveReleaseInput(nint window, nint inputEvent, nint data)
        {
            try
            {
                if (!HeldReturn)
                {
                    ObserveInputEvent(inputEvent, release: true);
                }
            }
            catch (Exception exception)
            {
                _inputFailure ??= exception;
            }

            return 0;
        }

        /// <summary>Submits F8 until GTK reports it on the newly added seat.</summary>
        /// <param name="window">The chooser still on its original display.</param>
        private void AdvanceInput(nint window)
        {
            if (!PrepareInputObservation(window))
            {
                return;
            }

            if (TryCompleteReplacementInput(window))
            {
                return;
            }

            if (!_input!.TryFocusEmptyList(window, expectedFolder, _added))
            {
                return;
            }

            if (!WaitForReplacementQuiet())
            {
                return;
            }

            if (HeldReturn)
            {
                AdvanceFreshReturn(window);
                return;
            }

            _inputTicks++;
            if (_inputTicks % InputRetryTicks != 1)
            {
                return;
            }

            RecordInputSubmission();
        }

        /// <summary>Cancels the F8 case after its required replacement input is witnessed.</summary>
        /// <param name="window">The live chooser.</param>
        /// <returns>Whether the case has completed.</returns>
        private bool TryCompleteReplacementInput(nint window)
        {
            if (HeldReturn || !ReplacementInputObserved ||
                (Environment.GetEnvironmentVariable(SeatRemovalHeldVariable) == "1" && !ReplacementReleaseObserved))
            {
                return false;
            }

            _input!.VerifyFocusSelection(window);
            CancelledWhileBlocked = gate.Started && !gate.Released && !gate.Finished;
            StopInputObservation();
            NativeMethods.Respond(window, Cancel);
            return true;
        }

        /// <summary>Releases startup, observes another quiet interval, then submits one Return pair.</summary>
        /// <param name="window">The live chooser.</param>
        private void AdvanceFreshReturn(nint window)
        {
            if (FreshReturnSubmitted)
            {
                return;
            }

            gate.Release();
            if (!gate.Finished)
            {
                return;
            }

            _probeQuietStart ??= _clock.Elapsed;
            if (_clock.Elapsed - _probeQuietStart.Value < FocusQuiet)
            {
                return;
            }

            if (!FocusFreshReturnAcceptance(window))
            {
                return;
            }

            RecordInputSubmission();
            if (!_replacementSubmitted)
            {
                throw new InvalidOperationException("The single fresh Return submission failed; do not retry a possibly partial pair.");
            }

            FreshReturnSubmitted = true;
        }

        /// <summary>Requires a second quiet interval after native replacement focus.</summary>
        /// <returns>Whether fresh input may now be submitted.</returns>
        private bool WaitForReplacementQuiet()
        {
            if (Environment.GetEnvironmentVariable(SeatRemovalHeldVariable) != "1")
            {
                return true;
            }

            _focusQuietStart ??= _clock.Elapsed;
            if (StaleHeldEvents != 0)
            {
                throw new InvalidOperationException("Unsolicited held-key events arrived before fresh replacement input.");
            }

            ReplacementFocusQuiet = _clock.Elapsed - _focusQuietStart.Value >= FocusQuiet;
            return ReplacementFocusQuiet;
        }

        /// <summary>Waits for the private RDP client and checks input observer readiness.</summary>
        /// <param name="window">The chooser still on its original display.</param>
        /// <returns>Whether native input observation is ready.</returns>
        private bool PrepareInputObservation(nint window)
        {
            if (!File.Exists(Path.Combine(sync, "rdp-pid")))
            {
                return false;
            }

            if (_input is null)
            {
                InitializeInputObservation(window);
            }

            var failure = _inputFailure ?? _input!.CallbackFailure;
            if (failure is null)
            {
                return true;
            }

            throw new InvalidOperationException("The GTK input observer failed.", failure);
        }

        /// <summary>Connects replacement-seat input observers before any optional input.</summary>
        /// <param name="window">The chooser still on its original display.</param>
        private void InitializeInputObservation(nint window)
        {
            _writes.Add(WriteSeatWidgetTree(window, sync));
            _input = new(window);
            _inputHandler = ObserveReplacementInput;
            _releaseHandler = ObserveReleaseInput;
            _inputWeakHandler = ObserveInputFinalized;
            _inputWindow = window;
            NativeMethods.RdpWeakRef(window, Marshal.GetFunctionPointerForDelegate(_inputWeakHandler), 0);
            _inputSignal = (nuint)Call(ConnectMethod, window, HeldReturn ? "event" : "key-press-event", Marshal.GetFunctionPointerForDelegate(_inputHandler), (nint)0, (nint)0, 0)!;
            _releaseSignal = (nuint)Call(ConnectMethod, window, "key-release-event", Marshal.GetFunctionPointerForDelegate(_releaseHandler), (nint)0, (nint)0, 0)!;
            if (_inputSignal != 0 && _releaseSignal != 0)
            {
                return;
            }

            throw new InvalidOperationException("Could not connect the replacement-seat input observer.");
        }

        /// <summary>Records whether the isolated RDP client accepted both key transitions.</summary>
        private void RecordInputSubmission()
        {
            _inputAttempts++;
            if (!_input!.TrySend())
            {
                return;
            }

            _inputSubmissions++;
            _replacementSubmitted = true;
        }

        /// <summary>Records F8 only when the event belongs to the replacement seat.</summary>
        /// <param name="window">The signal source.</param>
        /// <param name="inputEvent">The borrowed native event.</param>
        /// <param name="data">Unused callback data.</param>
        /// <returns>Zero to continue dispatch.</returns>
        private int ObserveReplacementInput(nint window, nint inputEvent, nint data)
        {
            try
            {
                var kind = HeldReturn ? NativeMethods.SeatEventType(inputEvent) : SeatKeyPressEvent;
                if (kind is SeatKeyPressEvent or SeatKeyReleaseEvent)
                {
                    ObserveInputEvent(inputEvent, release: kind == SeatKeyReleaseEvent);
                }
            }
            catch (Exception exception)
            {
                _inputFailure ??= exception;
            }

            return 0;
        }

        /// <summary>Clears the borrowed chooser when GTK finalizes it.</summary>
        /// <param name="data">Unused callback data.</param>
        /// <param name="instance">The finalized object identity.</param>
        private void ObserveInputFinalized(nint data, nint instance)
        {
            _inputWindow = 0;
            _inputSignal = 0;
            _releaseSignal = 0;
        }

        /// <summary>Disconnects both input observers while the chooser is alive.</summary>
        private void StopInputObservation()
        {
            _input?.StopObserving();
            if (_inputWindow != 0)
            {
                if (_inputSignal != 0)
                {
                    _ = Call(DisconnectMethod, _inputWindow, _inputSignal);
                }

                if (_releaseSignal != 0)
                {
                    _ = Call(DisconnectMethod, _inputWindow, _releaseSignal);
                }

                NativeMethods.RdpWeakUnref(_inputWindow, Marshal.GetFunctionPointerForDelegate(_inputWeakHandler!), 0);
                _inputWindow = 0;
                _inputSignal = 0;
                _releaseSignal = 0;
            }

            GC.KeepAlive(_inputHandler);
            GC.KeepAlive(_inputWeakHandler);
            GC.KeepAlive(_releaseHandler);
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
