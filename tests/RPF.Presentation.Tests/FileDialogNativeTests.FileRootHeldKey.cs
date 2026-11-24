// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks a Return key held across completion of a file root probe.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyHeldFileReturn()
    {
        if (Environment.GetEnvironmentVariable("RPF_NESTED_WESTON_PID") is not null)
        {
            await VerifyWaylandHeldFileReturn();
            return;
        }

        const uint laterTimestamp = 2;
        var repeatTime = Backend.GetMethod("SameStartupRepeatTime", BindingFlags.Static | BindingFlags.NonPublic)!;
        foreach (var (release, press, expected) in new[] { (1U, 1U, true), (1U, laterTimestamp, false), (0U, 1U, false), (1U, 0U, false), (0U, 0U, false) })
        {
            await Assert.That((bool)repeatTime.Invoke(null, [release, press])!).IsEqualTo(expected);
        }

        var root = Directory.CreateTempSubdirectory("rpf-held-return-");
        try
        {
            var path = Path.Combine(root.FullName, "selected.txt");
            await File.WriteAllTextAsync(path, "test");
            foreach (var saving in new[] { false, true })
            {
                var selected = saving ? Path.Combine(root.FullName, "saved.txt") : path;
                await VerifyHeldFileReturnCase(root.FullName, selected, saving, changeFocus: false, releaseOutside: false, queueBacklog: false);
                await VerifyHeldFileReturnCase(root.FullName, selected, saving, changeFocus: true, releaseOutside: false, queueBacklog: false);
                await VerifyHeldFileReturnCase(root.FullName, selected, saving, changeFocus: true, releaseOutside: true, queueBacklog: false);
                await VerifyHeldFileReturnCase(root.FullName, selected, saving, changeFocus: true, releaseOutside: false, queueBacklog: true);
                await VerifyHeldFileReturnCase(root.FullName, selected, saving, changeFocus: true, releaseOutside: false, queueBacklog: false, releaseBeforeRepeat: true);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Exercises one held-key case with optional focus loss.</summary>
    /// <param name="root">The root directory.</param>
    /// <param name="path">The selected filename.</param>
    /// <param name="saving">Whether to use a save chooser.</param>
    /// <param name="changeFocus">Whether to focus away and back while the key is held.</param>
    /// <param name="releaseOutside">Whether to release the held key while the chooser lacks focus.</param>
    /// <param name="queueBacklog">Whether to queue focus, repeats and release before GTK pumps them.</param>
    /// <param name="releaseBeforeRepeat">Whether to release after focus returns without an intervening repeat.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyHeldFileReturnCase(string root, string path, bool saving, bool changeFocus, bool releaseOutside, bool queueBacklog, bool releaseBeforeRepeat = false)
    {
        FileDialog model = saving ? new SaveFileDialog() : new OpenFileDialog();
        model.InitialDirectory = root;
        model.RootDirectory = root;
        model.FileName = path;
        model.AddToRecent = false;
        var gate = new RootProbeGate(RunOnGtkWorker(static () => Environment.CurrentManagedThreadId));
        Func<string, bool> exists = gate.Exists;
        var backend = RunOnGtkWorker(() => (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, exists], null)!);
        var options = new HeldFileReturnOptions(saving, changeFocus, releaseOutside, queueBacklog, releaseBeforeRepeat);
        var state = new HeldFileReturnObservation(gate, path, options, backend);
        try
        {
            _ = RunOnGtkWorker(() =>
            {
                state.Attach((nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!);
                return true;
            });
            var accepted = Drive(() => RunOnGtkWorker(() => (bool)InvokeBackend(backend, "Show")!), state.Step);
            await Assert.That(accepted).IsTrue();
            await Assert.That(state.InitialDown).IsTrue();
            await Assert.That(state.RepeatConfigured).IsTrue();
            await Assert.That(state.RepeatObserved).IsEqualTo(!releaseBeforeRepeat);
            await Assert.That(state.SurvivedRepeat).IsEqualTo(!releaseOutside);
            await Assert.That(state.KeyReleased).IsTrue();
            await Assert.That(state.FreshReturnSent).IsTrue();
            await Assert.That(state.FocusLost).IsEqualTo(changeFocus);
            await Assert.That(state.FocusReturned).IsEqualTo(changeFocus);
            var names = RunOnGtkWorker(() => (string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!);
            await Assert.That(names.SequenceEqual([path])).IsTrue();
            await Assert.That(RunOnGtkWorker(state.StartupHandlersDisconnected)).IsTrue();
            await Assert.That(gate.TimedOut).IsFalse();
        }
        finally
        {
            _ = RunOnGtkWorker(() =>
            {
                state.Detach();
                return true;
            });
            gate.Release();
            gate.WaitForFinish();
            _ = RunOnGtkWorker(() =>
            {
                backend.Dispose();
                return true;
            });
        }
    }

    /// <summary>Settings for a held Return scenario.</summary>
    /// <param name="Saving">Whether this is a save chooser.</param>
    /// <param name="ChangeFocus">Whether to move focus away and back.</param>
    /// <param name="ReleaseOutside">Whether to release the key while focus is elsewhere.</param>
    /// <param name="QueueBacklog">Whether to queue focus and keyboard events together.</param>
    /// <param name="ReleaseBeforeRepeat">Whether to release before a repeat.</param>
    private readonly record struct HeldFileReturnOptions(
        bool Saving,
        bool ChangeFocus,
        bool ReleaseOutside,
        bool QueueBacklog,
        bool ReleaseBeforeRepeat);

    /// <summary>Declares the GTK event query used by the held-key test.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads the symbol from a GDK key event.</summary>
        /// <param name="keyEvent">The borrowed event.</param>
        /// <param name="keyval">The key symbol.</param>
        /// <returns>Nonzero for a key event.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_keyval")]
        internal static partial int HeldKeyValue(nint keyEvent, out uint keyval);

        /// <summary>Disables auto-repeat for the isolated X11 display.</summary>
        /// <param name="display">The X11 display.</param>
        /// <returns>The Xlib status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libX11.so.6", EntryPoint = "XAutoRepeatOff")]
        internal static partial int DisableHeldKeyRepeat(nint display);
    }

    /// <summary>Drives a held Return through native startup and then a deliberate acceptance.</summary>
    /// <param name="gate">The held root worker.</param>
    /// <param name="path">The selected file.</param>
    /// <param name="options">The scenario settings.</param>
    /// <param name="backend">The scoped native backend.</param>
    private sealed class HeldFileReturnObservation(RootProbeGate gate, string path, HeldFileReturnOptions options, IDisposable backend)
    {
        /// <summary>The native signal disconnection method name.</summary>
        private const string DisconnectMethod = "Disconnect";

        /// <summary>The stage waiting to send the initial key press.</summary>
        private const int WaitingForProbe = 0;

        /// <summary>The stage holding the key while the probe is blocked.</summary>
        private const int HoldingBeforeRelease = 1;

        /// <summary>The stage waiting for the interactive chooser.</summary>
        private const int WaitingForChooser = 2;

        /// <summary>The stage waiting to restore X11 focus.</summary>
        private const int WaitingForFocusReturn = 6;

        /// <summary>The stage observing the repeated key press.</summary>
        private const int WaitingAfterRepeat = 3;

        /// <summary>The stage observing the released key.</summary>
        private const int WaitingAfterRelease = 4;

        /// <summary>The final acceptance stage.</summary>
        private const int AcceptanceRequested = 5;

        /// <summary>The maximum ticks allowed for the X server to emit a repeat.</summary>
        private const int RepeatObservationTicks = 30;

        /// <summary>The current test stage.</summary>
        private int _stage;

        /// <summary>The tick at which the current wait started.</summary>
        private int _stageTick;

        /// <summary>The native dialog carrying the test observer.</summary>
        private nint _window;

        /// <summary>The rooted observer callback.</summary>
        private HeldKeyHandler? _keyHandler;

        /// <summary>The test observer signal identifier.</summary>
        private nuint _keySignal;

        /// <summary>The rooted focus-loss observer.</summary>
        private HeldKeyHandler? _focusOutHandler;

        /// <summary>The rooted focus-return observer.</summary>
        private HeldKeyHandler? _focusInHandler;

        /// <summary>The focus-loss signal identifier.</summary>
        private nuint _focusOutSignal;

        /// <summary>The focus-return signal identifier.</summary>
        private nuint _focusInSignal;

        /// <summary>The display owning the temporary focus target.</summary>
        private nint _targetDisplay;

        /// <summary>The display whose auto-repeat was disabled for the regression.</summary>
        private nint _repeatDisplay;

        /// <summary>The temporary X11 focus target.</summary>
        private nuint _focusTarget;

        /// <summary>Whether the first press after an outside release was sent.</summary>
        private bool _sentAfterOutsideRelease;

        /// <summary>The startup press handler captured before the root probe completes.</summary>
        private nuint _startupPressSignal;

        /// <summary>The startup release handler captured before the root probe completes.</summary>
        private nuint _startupReleaseSignal;

        /// <summary>The startup focus-loss handler captured before the root probe completes.</summary>
        private nuint _startupFocusOutSignal;

        /// <summary>The startup focus-return handler captured before the root probe completes.</summary>
        private nuint _startupFocusInSignal;

        /// <summary>The test-only GTK key callback.</summary>
        /// <param name="window">The signal source.</param>
        /// <param name="keyEvent">The borrowed key event.</param>
        /// <param name="data">The callback data.</param>
        /// <returns>Zero so GTK can continue dispatch.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int HeldKeyHandler(nint window, nint keyEvent, nint data);

        /// <summary>Gets whether the initial press was sent.</summary>
        internal bool InitialDown { get; private set; }

        /// <summary>Gets whether X11 auto-repeat was configured.</summary>
        internal bool RepeatConfigured { get; private set; }

        /// <summary>Gets whether GTK actually received the repeated press.</summary>
        internal bool RepeatObserved { get; private set; }

        /// <summary>Gets whether the chooser stayed open after the repeat.</summary>
        internal bool SurvivedRepeat { get; private set; }

        /// <summary>Gets whether the held key was released.</summary>
        internal bool KeyReleased { get; private set; }

        /// <summary>Gets whether a fresh Return was sent after release.</summary>
        internal bool FreshReturnSent { get; private set; }

        /// <summary>Gets whether GTK observed the deliberate focus loss.</summary>
        internal bool FocusLost { get; private set; }

        /// <summary>Gets whether GTK observed focus returning.</summary>
        internal bool FocusReturned { get; private set; }

        /// <summary>Checks native startup handlers were disconnected after a fresh key press.</summary>
        /// <returns>Whether the handlers are retired.</returns>
        internal bool StartupHandlersDisconnected() =>
            _startupPressSignal != 0 && _startupReleaseSignal != 0 && _startupFocusOutSignal != 0 && _startupFocusInSignal != 0 &&
            NativeMethods.StartupSignalConnected(_window, _startupPressSignal) == 0 &&
            NativeMethods.StartupSignalConnected(_window, _startupReleaseSignal) == 0 &&
            NativeMethods.StartupSignalConnected(_window, _startupFocusOutSignal) == 0 &&
            NativeMethods.StartupSignalConnected(_window, _startupFocusInSignal) == 0;

        /// <summary>Installs the test observer before the startup key guard.</summary>
        /// <param name="window">The native chooser.</param>
        internal void Attach(nint window)
        {
            _window = window;
            _keyHandler = ObserveKey;
            _keySignal = (nuint)Call(ConnectMethod, window, "key-press-event", Marshal.GetFunctionPointerForDelegate(_keyHandler), (nint)0, (nint)0, 0)!;
            _focusOutHandler = ObserveFocusOut;
            _focusInHandler = ObserveFocusIn;
            _focusOutSignal = (nuint)Call(ConnectMethod, window, "focus-out-event", Marshal.GetFunctionPointerForDelegate(_focusOutHandler), (nint)0, (nint)0, 0)!;
            _focusInSignal = (nuint)Call(ConnectMethod, window, "focus-in-event", Marshal.GetFunctionPointerForDelegate(_focusInHandler), (nint)0, (nint)0, 0)!;
        }

        /// <summary>Disconnects the test observer while its chooser is still alive.</summary>
        internal void Detach()
        {
            if (_repeatDisplay != 0)
            {
                _ = NativeMethods.EnableKeyRepeat(_repeatDisplay);
                _ = NativeMethods.EscapeFlush(_repeatDisplay);
                _repeatDisplay = 0;
            }

            if (_keySignal != 0)
            {
                _ = Call(DisconnectMethod, _window, _keySignal);
                _keySignal = 0;
            }

            if (_focusOutSignal != 0)
            {
                _ = Call(DisconnectMethod, _window, _focusOutSignal);
                _focusOutSignal = 0;
            }

            if (_focusInSignal != 0)
            {
                _ = Call(DisconnectMethod, _window, _focusInSignal);
                _focusInSignal = 0;
            }

            if (_focusTarget != 0)
            {
                _ = NativeMethods.EscapeDestroyWindow(_targetDisplay, _focusTarget);
                _focusTarget = 0;
            }

            GC.KeepAlive(_keyHandler);
            GC.KeepAlive(_focusOutHandler);
            GC.KeepAlive(_focusInHandler);
        }

        /// <summary>Advances the native key and chooser state.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="message">Whether the window is a message.</param>
        /// <param name="tick">The automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < BlockedResponsiveTicks)
            {
                return;
            }

            if (AdvanceInitialStages(window, tick))
            {
                return;
            }

            if (_stage == WaitingForFocusReturn && FocusLost && tick - _stageTick >= BlockedResponsiveTicks)
            {
                RestoreHeldKeyFocus(window, tick);
                return;
            }

            AdvanceAfterRepeat(window, tick);
        }

        /// <summary>Advances the held key and root-probe startup stages.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tick">The automation tick.</param>
        /// <returns>Whether this tick was handled.</returns>
        private bool AdvanceInitialStages(nint window, int tick)
        {
            if (_stage == WaitingForProbe && gate.Started)
            {
                BeginHeldKey(window, tick);
                return true;
            }

            if (_stage == HoldingBeforeRelease && tick - _stageTick >= BlockedResponsiveTicks)
            {
                gate.Release();
                _stage = WaitingForChooser;
                return true;
            }

            if (_stage != WaitingForChooser)
            {
                return false;
            }

            RequestRepeatedReturn(window, tick);
            return true;
        }

        /// <summary>Starts a held key while the root probe is blocked.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tick">The automation tick.</param>
        private void BeginHeldKey(nint window, int tick)
        {
            _startupPressSignal = (nuint)Backend.GetField("_startupKeySignal", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            _startupReleaseSignal = (nuint)Backend.GetField("_startupKeyReleaseSignal", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            _startupFocusOutSignal = (nuint)Backend.GetField(nameof(_startupFocusOutSignal), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            _startupFocusInSignal = (nuint)Backend.GetField(nameof(_startupFocusInSignal), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            if (options.ReleaseBeforeRepeat)
            {
                var gdkWindow = NativeMethods.EscapeGdkWindow(window);
                _repeatDisplay = NativeMethods.EscapeXDisplay(NativeMethods.EscapeGdkDisplay(gdkWindow));
                RepeatConfigured = NativeMethods.DisableHeldKeyRepeat(_repeatDisplay) != 0;
            }
            else
            {
                RepeatConfigured = EnableChooserKeyRepeat(window);
            }

            InitialDown = SendReturnEdge(window, pressed: true);
            _stage = HoldingBeforeRelease;
            _stageTick = tick;
        }

        /// <summary>Returns focus to the chooser while retaining the held-key state.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tick">The automation tick.</param>
        private void RestoreHeldKeyFocus(nint window, int tick)
        {
            if (options.ReleaseOutside)
            {
                KeyReleased = SendReturnEdge(window, pressed: false, focusChooser: false);
            }

            _stage = WaitingAfterRepeat;
            _stageTick = tick;
            SetChooserKeyboardFocus(window, focusChooser: true);
        }

        /// <summary>Releases the held key and later accepts the file.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="tick">The automation tick.</param>
        private void AdvanceAfterRepeat(nint window, int tick)
        {
            if (AdvanceFocusRelease(window, tick))
            {
                return;
            }

            if (_stage == WaitingAfterRepeat && tick - _stageTick >= BlockedResponsiveTicks &&
                (RepeatObserved || tick - _stageTick >= RepeatObservationTicks))
            {
                FinishRepeatObservation(window, tick);
                return;
            }

            if (_stage != WaitingAfterRelease || tick - _stageTick < BlockedResponsiveTicks)
            {
                return;
            }

            FreshReturnSent = SendReturn(window);
            _stage = AcceptanceRequested;
        }

        /// <summary>Handles release cases that depend on focus returning.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tick">The automation tick.</param>
        /// <returns>Whether this tick was handled.</returns>
        private bool AdvanceFocusRelease(nint window, int tick)
        {
            if (_stage == WaitingAfterRepeat && options.ReleaseBeforeRepeat && FocusReturned)
            {
                SurvivedRepeat = true;
                KeyReleased = SendReturnEdge(window, pressed: false);
                _stage = WaitingAfterRelease;
                _stageTick = tick;
                return true;
            }

            if (_stage != WaitingAfterRepeat || !options.ReleaseOutside)
            {
                return false;
            }

            AcceptAfterOutsideRelease(window);
            return true;
        }

        /// <summary>Sends the first deliberate press after an outside release.</summary>
        /// <param name="window">The chooser.</param>
        private void AcceptAfterOutsideRelease(nint window)
        {
            if (!FocusReturned || _sentAfterOutsideRelease)
            {
                return;
            }

            NativeMethods.EscapeGrabFocus(NativeMethods.ResponseWidget(window, Accept));
            FreshReturnSent = SendReturn(window);
            _sentAfterOutsideRelease = FreshReturnSent;
        }

        /// <summary>Completes the repeat observation and releases the key.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="tick">The automation tick.</param>
        private void FinishRepeatObservation(nint window, int tick)
        {
            SurvivedRepeat = true;
            if (!options.ReleaseOutside && !options.QueueBacklog)
            {
                KeyReleased = SendReturnEdge(window, pressed: false);
            }

            _stage = WaitingAfterRelease;
            _stageTick = tick;
        }

        /// <summary>Waits for startup, selects the file, and injects a repeated key press.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="tick">The automation tick.</param>
        private void RequestRepeatedReturn(nint window, int tick)
        {
            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            var accept = NativeMethods.ResponseWidget(window, Accept);
            if (tree == 0 || NativeMethods.Visible(tree) == 0 || accept == 0 || NativeMethods.InitialHintSensitive(accept) == 0)
            {
                return;
            }

            if (options.Saving)
            {
                _ = Call("CurrentName", window, Path.GetFileName(path));
            }
            else
            {
                _ = Call("SetFileName", window, path);
            }

            NativeMethods.EscapeGrabFocus(accept);
            _stage = options.ChangeFocus ? WaitingForFocusReturn : WaitingAfterRepeat;
            _stageTick = tick;
            if (!options.ChangeFocus)
            {
                return;
            }

            (_targetDisplay, _focusTarget) = CreateChooserFocusTarget(window);
            _ = NativeMethods.EscapeSetFocus(_targetDisplay, _focusTarget, 1, 0);
            _ = NativeMethods.EscapeFlush(_targetDisplay);
            if (!options.QueueBacklog)
            {
                return;
            }

            QueueFocusAndRepeatBacklog(window);
        }

        /// <summary>Queues a focus round trip, repeats, and release without pumping GTK.</summary>
        /// <param name="window">The GTK chooser.</param>
        private void QueueFocusAndRepeatBacklog(nint window)
        {
            const int backlogMilliseconds = 350;
            SetChooserKeyboardFocus(window, focusChooser: true);
            _ = SpinWait.SpinUntil(static () => false, TimeSpan.FromMilliseconds(backlogMilliseconds));
            KeyReleased = SendReturnEdge(window, pressed: false, focusChooser: false);
            _ = NativeMethods.EscapeSync(_targetDisplay, 0);
            _stage = WaitingAfterRepeat;
        }

        /// <summary>Records actual GTK delivery of Return.</summary>
        /// <param name="window">The signal source.</param>
        /// <param name="keyEvent">The borrowed key event.</param>
        /// <param name="data">The callback data.</param>
        /// <returns>Zero to continue event dispatch.</returns>
        private int ObserveKey(nint window, nint keyEvent, nint data)
        {
            RepeatObserved |= _stage == WaitingAfterRepeat && NativeMethods.HeldKeyValue(keyEvent, out var key) != 0 && key == 0xff0d;
            return 0;
        }

        /// <summary>Records focus leaving the chooser during the held-key case.</summary>
        /// <param name="window">The signal source.</param>
        /// <param name="focusEvent">The borrowed event.</param>
        /// <param name="data">The callback data.</param>
        /// <returns>Zero to continue event dispatch.</returns>
        private int ObserveFocusOut(nint window, nint focusEvent, nint data)
        {
            FocusLost |= options.ChangeFocus && _focusTarget != 0 && !FocusReturned;
            return 0;
        }

        /// <summary>Records focus returning after the deliberate focus loss.</summary>
        /// <param name="window">The signal source.</param>
        /// <param name="focusEvent">The borrowed event.</param>
        /// <param name="data">The callback data.</param>
        /// <returns>Zero to continue event dispatch.</returns>
        private int ObserveFocusIn(nint window, nint focusEvent, nint data)
        {
            FocusReturned |= FocusLost && _stage == WaitingAfterRepeat;
            return 0;
        }
    }
}
