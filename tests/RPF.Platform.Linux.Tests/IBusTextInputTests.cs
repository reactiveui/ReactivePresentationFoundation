// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Presentation;
using RPF.Wayland;
using TUnit.Core.Enums;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux.Tests;

/// <summary>Checks the IBus input method against an IBus daemon served in process on a private bus.</summary>
public sealed class IBusTextInputTests
{
    /// <summary>The surface of the first window.</summary>
    private const uint FirstSurface = 3;

    /// <summary>The surface of the second window.</summary>
    private const uint SecondSurface = 7;

    /// <summary>The keysym of the letter n.</summary>
    private const uint KeyN = 0x6e;

    /// <summary>The keysym of the letter b.</summary>
    private const uint KeyB = 0x62;

    /// <summary>The keysym of Return.</summary>
    private const uint KeyReturn = 0xff0d;

    /// <summary>The Linux key code of N.</summary>
    private const uint CodeN = 49;

    /// <summary>The Linux key code of B.</summary>
    private const uint CodeB = 48;

    /// <summary>The Linux key code of Enter.</summary>
    private const uint CodeEnter = 28;

    /// <summary>The X11 Shift bit.</summary>
    private const uint ShiftMask = 1;

    /// <summary>The release bit of IBus.</summary>
    private const uint ReleaseMask = 1U << 30;

    /// <summary>The IBus underline attribute.</summary>
    private const uint Underline = 1;

    /// <summary>The IBus background attribute.</summary>
    private const uint Background = 3;

    /// <summary>The single underline value.</summary>
    private const uint SingleLine = 1;

    /// <summary>The IBus purpose of an email address.</summary>
    private const uint EmailPurpose = 6;

    /// <summary>The IBus hint that asks for spell checking.</summary>
    private const uint IBusSpellCheck = 1;

    /// <summary>The IBus hint that asks for word completion.</summary>
    private const uint IBusWordCompletion = 4;

    /// <summary>The zwp_text_input_v3 hint that asks for completion.</summary>
    private const uint CompletionHint = 1;

    /// <summary>The zwp_text_input_v3 hint that asks for spell checking.</summary>
    private const uint SpellCheckHint = 2;

    /// <summary>The IBus capabilities that RPF asks for: preedit text, focus and surrounding text.</summary>
    private const uint Capabilities = 1 | 8 | 32;

    /// <summary>The request that gives the context the focus.</summary>
    private const string FocusIn = "FocusIn";

    /// <summary>A preedit text of two letters.</summary>
    private const string TwoLetters = "ka";

    /// <summary>A preedit text of three letters.</summary>
    private const string ThreeLetters = "kan";

    /// <summary>A preedit text whose first character is outside the basic plane.</summary>
    private const string WideText = "𠮷野家";

    /// <summary>The number of Unicode scalars of <see cref="WideText"/>.</summary>
    private const uint WideScalars = 3;

    /// <summary>The cursor in <see cref="WideText"/>, in Unicode scalars.</summary>
    private const uint WideCursorScalars = 2;

    /// <summary>The cursor in <see cref="WideText"/>, in UTF-16 code units.</summary>
    private const int WideCursorUnits = 3;

    /// <summary>The UTF-16 length of a surrogate pair.</summary>
    private const int PairLength = 2;

    /// <summary>The highlight colour of the target clause.</summary>
    private const uint Highlight = 0xC0C0FF;

    /// <summary>The surrounding text of the checks, with a character outside the basic plane after its first letter.</summary>
    private const string Surrounding = "a𠮷b";

    /// <summary>The cursor in <see cref="Surrounding"/>, after the wide character, in UTF-16 code units.</summary>
    private const int SurroundingCursor = 3;

    /// <summary>The cursor in <see cref="Surrounding"/>, in Unicode scalars.</summary>
    private const int SurroundingCursorScalars = 2;

    /// <summary>The left edge of the caret.</summary>
    private const int CaretX = 10;

    /// <summary>The top edge of the caret.</summary>
    private const int CaretY = 20;

    /// <summary>The width of the caret.</summary>
    private const int CaretWidth = 2;

    /// <summary>The height of the caret.</summary>
    private const int CaretHeight = 16;

    /// <summary>The number of keys that two-key checks expect.</summary>
    private const int TwoKeys = 2;

    /// <summary>A short answer timeout, in milliseconds.</summary>
    private const int ShortAnswerTimeout = 200;

    /// <summary>The number of scalars that the engine deletes before the cursor.</summary>
    private const uint DeletedScalars = 2;

    /// <summary>A preedit text, a commit and the cancel of the composition become preedit and commit notifications in order, and the keys the engine used do not reach the window.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task PreeditAndCommitBecomeCompositionNotifications()
    {
        await using var session = await Session.StartAsync();
        session.Daemon.KeyEngine = (keySym, _, state) =>
        {
            if ((state & ReleaseMask) != 0)
            {
                return true;
            }

            if (keySym == KeyN)
            {
                session.Daemon.SendPreedit("n", 1, true, (Underline, SingleLine, 0, 1));
            }
            else if (keySym == KeyReturn)
            {
                session.Daemon.SendCommit("ん");
                session.Daemon.SendPreedit(string.Empty, 0, false);
            }

            return true;
        };

        await session.FocusAsync(FirstSurface);
        await session.TypeAsync(FirstSurface, KeyN, CodeN);
        var preedit = await session.NextAsync(FirstSurface);
        await Assert.That(preedit.Kind).IsEqualTo(NativeTextInputEventKind.Preedit);
        await Assert.That(preedit.Text).IsEqualTo("n");
        await Assert.That(preedit.Caret).IsEqualTo(1);
        await Assert.That(preedit.Runs!.Count).IsEqualTo(1);
        await Assert.That(preedit.Runs[0]).IsEqualTo(new(0, 1, ImePreeditStyle.Input));

        await session.TypeAsync(FirstSurface, KeyReturn, CodeEnter);
        var commit = await session.NextAsync(FirstSurface);
        await Assert.That(commit.Kind).IsEqualTo(NativeTextInputEventKind.Commit);
        await Assert.That(commit.Text).IsEqualTo("ん");
        await Session.SettleAsync();
        await Assert.That(session.Input.TryDequeue(FirstSurface, out _)).IsFalse();
        await Assert.That(session.Target.Keys.Count).IsEqualTo(0);
    }

    /// <summary>A preedit that IBus hides or empties without a commit cancels the composition with an empty preedit, once.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task HiddenOrEmptiedPreeditCancelsTheComposition()
    {
        await using var session = await Session.StartAsync();
        await session.FocusAsync(FirstSurface);
        session.Daemon.SendPreedit(TwoLetters, PairLength, true);
        await Assert.That((await session.NextAsync(FirstSurface)).Text).IsEqualTo(TwoLetters);
        session.Daemon.SendSignal("HidePreeditText");
        var hidden = await session.NextAsync(FirstSurface);
        await Assert.That(hidden.Kind).IsEqualTo(NativeTextInputEventKind.Preedit);
        await Assert.That(hidden.Text).IsEqualTo(string.Empty);

        session.Daemon.SendSignal("ShowPreeditText");
        await Assert.That((await session.NextAsync(FirstSurface)).Text).IsEqualTo(TwoLetters);
        session.Daemon.SendPreedit(string.Empty, 0, true);
        await Assert.That((await session.NextAsync(FirstSurface)).Text).IsEqualTo(string.Empty);
        session.Daemon.SendPreedit(string.Empty, 0, false);
        await Session.SettleAsync();
        await Assert.That(session.Input.TryDequeue(FirstSurface, out _)).IsFalse();
    }

    /// <summary>The cursor and the clauses of IBus count Unicode scalars and become UTF-16 positions; a highlighted clause is the target clause.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task CursorAndClausesBecomeUtf16Positions()
    {
        await using var session = await Session.StartAsync();
        await session.FocusAsync(FirstSurface);
        session.Daemon.SendPreedit(WideText, WideCursorScalars, true, (Underline, SingleLine, 0, WideScalars), (Background, Highlight, 1, WideScalars));
        var preedit = await session.NextAsync(FirstSurface);
        await Assert.That(preedit.Caret).IsEqualTo(WideCursorUnits);
        await Assert.That(preedit.Runs!.Count).IsEqualTo(TwoKeys);
        await Assert.That(preedit.Runs[0]).IsEqualTo(new(0, PairLength, ImePreeditStyle.Input));
        await Assert.That(preedit.Runs[1]).IsEqualTo(new(PairLength, WideText.Length - PairLength, ImePreeditStyle.TargetConverted));
    }

    /// <summary>The context gets the focus of the window that has keyboard focus and takes composition, with its content type, caret and surrounding text.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task FocusFollowsTheWindowThatTakesComposition()
    {
        await using var session = await Session.StartAsync();
        session.Input.SetEnabled(FirstSurface, true, TextInputPurpose.Email);
        session.Input.SetContentHints(FirstSurface, SpellCheckHint | CompletionHint);
        session.Input.SetCursorRectangle(FirstSurface, CaretX, CaretY, CaretWidth, CaretHeight);
        session.Input.SetSurroundingText(FirstSurface, Surrounding, SurroundingCursor, 1);
        session.Input.SetEnabled(SecondSurface, true, TextInputPurpose.Normal);
        session.Input.OnKeyboardFocus(FirstSurface);
        await session.Daemon.WaitForRequestAsync(FocusIn);
        var requests = session.Daemon.Requests();
        await Assert.That(requests).Contains($"SetCapabilities {Capabilities}");
        await Assert.That(requests).Contains($"Set org.freedesktop.IBus.InputContext.ContentType {EmailPurpose} {IBusSpellCheck | IBusWordCompletion}");
        await Assert.That(requests).Contains($"SetCursorLocationRelative {CaretX} {CaretY} {CaretWidth} {CaretHeight}");
        await Assert.That(requests).Contains($"SetSurroundingText {Surrounding} {SurroundingCursorScalars} 1");
        await Assert.That(session.Input.ContextSurface).IsEqualTo(FirstSurface);

        session.Input.OnKeyboardFocus(SecondSurface);
        await Assert.That(session.Input.ContextSurface).IsEqualTo(SecondSurface);
        session.Input.SetEnabled(SecondSurface, false, TextInputPurpose.Normal);
        await Assert.That(session.Input.ContextSurface).IsEqualTo(0U);
        session.Input.SetEnabled(SecondSurface, true, TextInputPurpose.Password);
        await Assert.That(session.Input.ContextSurface).IsEqualTo(0U);
        session.Input.SetEnabled(SecondSurface, true, TextInputPurpose.Normal);
        session.Input.OnKeyboardFocus(0);
        await Assert.That(session.Input.ContextSurface).IsEqualTo(0U);
        await Session.SettleAsync();
        var focus = Array.FindAll(session.Daemon.Requests(), static request => request is FocusIn or "FocusOut");
        await Assert.That(string.Join(",", focus)).IsEqualTo("FocusIn,FocusOut,FocusIn,FocusOut,FocusIn,FocusOut");
    }

    /// <summary>A key that the engine did not use reaches the window after the commit that came before it, with the keysym, code and state sent to IBus.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task UnusedKeysReachTheWindowInOrderWithTheCommits()
    {
        await using var session = await Session.StartAsync();
        session.Daemon.KeyEngine = (keySym, _, state) =>
        {
            if (keySym == KeyN && (state & ReleaseMask) == 0)
            {
                session.Daemon.SendCommit("N");
                return true;
            }

            return keySym == KeyN;
        };

        await session.FocusAsync(FirstSurface);
        await Assert.That(session.Input.TryFilter(FirstSurface, Key(KeyN, CodeN, true, ShiftMask))).IsTrue();
        await Assert.That(session.Input.TryFilter(FirstSurface, Key(KeyB, CodeB, true, ShiftMask))).IsTrue();
        await Assert.That(session.Input.TryFilter(FirstSurface, Key(KeyB, CodeB, false, ShiftMask))).IsTrue();
        await session.Daemon.WaitForRequestAsync($"ProcessKeyEvent {KeyB:x} {CodeB} {ReleaseMask | ShiftMask:x}");
        await session.WaitAnsweredAsync();

        // The commit comes first: the keys wait behind it until the window took it.
        session.Input.ReleaseKeys();
        await Assert.That(session.Target.Keys.Count).IsEqualTo(0);
        await Assert.That(session.Input.TryDequeue(FirstSurface, out var commit)).IsTrue();
        await Assert.That(commit.Text).IsEqualTo("N");
        session.Input.ReleaseKeys();
        await Assert.That(session.Target.Keys.Count).IsEqualTo(TwoKeys);
        await Assert.That(session.Target.Keys[0].Key.KeySym).IsEqualTo(KeyB);
        await Assert.That(session.Target.Keys[0].Key.Pressed).IsTrue();
        await Assert.That(session.Target.Keys[1].Key.Pressed).IsFalse();
        await Assert.That(session.Target.Keys[0].Surface).IsEqualTo(FirstSurface);
        await Assert.That(session.Daemon.Requests()).Contains($"ProcessKeyEvent {KeyN:x} {CodeN} {ShiftMask:x}");
    }

    /// <summary>
    /// A subsurface that holds the keyboard focus of its window takes the context, the keys of the window and the notifications, and the window gets them back when the
    /// redirect ends.
    /// </summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task ASubsurfaceThatHoldsTheFocusOfItsWindowTakesTheContext()
    {
        await using var session = await Session.StartAsync();
        session.Daemon.KeyEngine = (keySym, _, state) =>
        {
            if (keySym == KeyN && (state & ReleaseMask) == 0)
            {
                session.Daemon.SendPreedit("n", 1, true);
            }

            return keySym == KeyN;
        };

        session.Input.SetEnabled(SecondSurface, true, TextInputPurpose.Normal);
        session.Input.OnKeyboardFocus(FirstSurface);
        var withoutRedirect = session.Input.ContextSurface;
        session.Input.OnKeyboardRedirect(FirstSurface, SecondSurface);
        await Assert.That(session.Input.ContextSurface).IsEqualTo(SecondSurface);
        await session.Daemon.WaitForRequestAsync(FocusIn);

        await session.TypeAsync(FirstSurface, KeyN, CodeN);
        var preedit = await session.NextAsync(SecondSurface);
        await session.TypeAsync(FirstSurface, KeyB, CodeB);
        await session.WaitForKeysAsync(TwoKeys);
        var keySurfaces = session.Target.Keys.ConvertAll(static entry => entry.Surface);
        var parentNotified = session.Input.TryDequeue(FirstSurface, out _);

        session.Input.OnKeyboardRedirect(FirstSurface, 0);
        using (Assert.Multiple())
        {
            await Assert.That(withoutRedirect).IsEqualTo(0U);
            await Assert.That(preedit.Kind).IsEqualTo(NativeTextInputEventKind.Preedit);
            await Assert.That(preedit.Text).IsEqualTo("n");
            await Assert.That(keySurfaces).IsEquivalentTo([SecondSurface, SecondSurface]);
            await Assert.That(parentNotified).IsFalse();
            await Assert.That(session.Input.ContextSurface).IsEqualTo(0U);
        }
    }

    /// <summary>A key that the engine sends on reaches the window as a key of the layout.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task ForwardedKeysReachTheWindow()
    {
        await using var session = await Session.StartAsync();
        await session.FocusAsync(FirstSurface);
        session.Daemon.SendForwardKey(KeyB, CodeB, ShiftMask);
        await session.WaitForKeysAsync(1);
        var key = session.Target.Keys[0].Key;
        await Assert.That(key.EvdevCode).IsEqualTo(CodeB);
        await Assert.That(key.Pressed).IsTrue();
        await Assert.That(key.Modifiers).IsEqualTo(KeyMap.ShiftFlag);
        await Assert.That(key.KeySym).IsEqualTo(KeyB);
    }

    /// <summary>Keys of a window that takes no composition are not held, and a key whose answer fails or is overdue reaches the window.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task KeysWithoutAnAnswerReachTheWindow()
    {
        await using var session = await Session.StartAsync(answerTimeout: ShortAnswerTimeout);
        await session.FocusAsync(FirstSurface);
        await Assert.That(session.Input.TryFilter(SecondSurface, Key(KeyB, CodeB, true, 0))).IsFalse();

        session.Daemon.KeyEngine = static (_, _, _) => null;
        await Assert.That(session.Input.TryFilter(FirstSurface, Key(KeyB, CodeB, true, 0))).IsTrue();
        await session.WaitForKeysAsync(1);

        session.Daemon.KeyEngine = static (_, _, _) => true;
        session.Daemon.AnswerDelay = TimeSpan.FromSeconds(1);
        await Assert.That(session.Input.TryFilter(FirstSurface, Key(KeyN, CodeN, true, 0))).IsTrue();
        await Assert.That(session.Input.TimeUntilRelease()).IsGreaterThan(0);
        await session.WaitForKeysAsync(TwoKeys);
        await Assert.That(session.Target.Keys[1].Key.KeySym).IsEqualTo(KeyN);
    }

    /// <summary>A deletion around the cursor counts Unicode scalars of the surrounding text and becomes UTF-16 code units.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task DeletionCountsScalarsOfTheSurroundingText()
    {
        await using var session = await Session.StartAsync();
        session.Input.SetSurroundingText(FirstSurface, $"{Surrounding}c", SurroundingCursor, SurroundingCursor);
        await session.FocusAsync(FirstSurface);
        session.Daemon.SendDeleteSurroundingText(-1, DeletedScalars);
        var delete = await session.NextAsync(FirstSurface);
        await Assert.That(delete.Kind).IsEqualTo(NativeTextInputEventKind.DeleteSurroundingText);
        await Assert.That(delete.DeleteBefore).IsEqualTo(PairLength);
        await Assert.That(delete.DeleteAfter).IsEqualTo(1);
    }

    /// <summary>The open state follows the global engine: an input method engine is open, a keyboard layout engine is closed.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task OpenStateFollowsTheGlobalEngine()
    {
        await using var session = await Session.StartAsync(engine: "anthy");
        await session.FocusAsync(FirstSurface);
        var opened = await session.NextAsync(FirstSurface);
        await Assert.That(opened.Kind).IsEqualTo(NativeTextInputEventKind.ModeChanged);
        await Assert.That(opened.Open).IsEqualTo(1);
        await Assert.That(opened.Conversion).IsEqualTo(NativeTextInputMode.Unchanged);
        session.Daemon.SendGlobalEngineChanged("xkb:us::eng");
        var closed = await session.NextAsync(FirstSurface);
        await Assert.That(closed.Kind).IsEqualTo(NativeTextInputEventKind.ModeChanged);
        await Assert.That(closed.Open).IsEqualTo(0);
    }

    /// <summary>A reset of the window resets the engine and drops the notifications that wait, so that a completed composition does not start again.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task ResetDropsWaitingNotifications()
    {
        await using var session = await Session.StartAsync();
        await session.FocusAsync(FirstSurface);
        session.Daemon.SendPreedit(TwoLetters, PairLength, true);
        session.Daemon.SendPreedit(ThreeLetters, (uint)ThreeLetters.Length, true);
        await Session.SettleAsync();
        session.Input.Reset(FirstSurface);
        await session.Daemon.WaitForRequestAsync("Reset");
        session.Daemon.SendPreedit(string.Empty, 0, false);
        await Session.SettleAsync();
        await Assert.That(session.Input.TryDequeue(FirstSurface, out _)).IsFalse();
    }

    /// <summary>Code that continues after the start may block its thread until a key is answered: the start does not resume it on the receive loop of the connection.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task CodeAfterTheStartMayWaitForAnAnswer()
    {
        using var answered = new ManualResetEventSlim();
        await using var session = await Session.StartAsync(wake: answered.Set);
        session.Input.SetEnabled(FirstSurface, true, TextInputPurpose.Normal);
        session.Input.OnKeyboardFocus(FirstSurface);
        answered.Reset();
        _ = session.Input.TryFilter(FirstSurface, Key(KeyB, CodeB, true, 0));

        // Blocks the thread on purpose, as a window thread that waits for its next event does.
        var woken = answered.Wait(IBusTestWait.Deadline);
        session.Input.ReleaseKeys();
        await Assert.That(woken).IsTrue();
        await Assert.That(session.Target.Keys.Count).IsEqualTo(1);
    }

    /// <summary>Without an IBus daemon the windows keep their keys.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task WithoutADaemonKeysAreNotHeld()
    {
        var target = new KeyTarget();
        using var input = new IBusTextInput(static cancellation => OwnedBus.ConnectAsync("unix:path=/rpf-no-ibus-here", cancellation), target, static () => { }, "rpf-tests");
        input.Start();
        await input.Started;
        input.SetEnabled(FirstSurface, true, TextInputPurpose.Normal);
        input.OnKeyboardFocus(FirstSurface);
        await Assert.That(input.IsConnected).IsFalse();
        await Assert.That(input.TryFilter(FirstSurface, Key(KeyB, CodeB, true, 0))).IsFalse();
    }

    /// <summary>Creates a key.</summary>
    /// <param name="keySym">The keysym.</param>
    /// <param name="code">The Linux key code.</param>
    /// <param name="pressed">Whether the key went down.</param>
    /// <param name="mask">The X11 modifier mask.</param>
    /// <returns>The key.</returns>
    private static WaylandKeyEvent Key(uint keySym, uint code, bool pressed, uint mask) => new(code, pressed, (mask & ShiftMask) != 0 ? KeyMap.ShiftFlag : 0, pressed ? keySym : 0, '\0', keySym, mask);

    /// <summary>Records the keys that reach the windows.</summary>
    private sealed class KeyTarget : IIBusKeyTarget
    {
        /// <summary>Gets the keys.</summary>
        internal List<(uint Surface, WaylandKeyEvent Key)> Keys { get; } = [];

        /// <inheritdoc />
        public void Deliver(uint surface, in WaylandKeyEvent key)
        {
            lock (Keys)
            {
                Keys.Add((surface, key));
            }
        }
    }

    /// <summary>A private bus, the fake daemon and an input method connected to it.</summary>
    private sealed class Session : IAsyncDisposable
    {
        /// <summary>The time that signals on their way get to arrive, in milliseconds.</summary>
        private const int SettleMilliseconds = 100;

        /// <summary>The private bus.</summary>
        private readonly PrivateBusDaemon _bus;

        /// <summary>Initializes a new instance of the <see cref="Session"/> class.</summary>
        /// <param name="bus">The private bus.</param>
        /// <param name="daemon">The fake daemon.</param>
        /// <param name="input">The input method.</param>
        /// <param name="target">The key target.</param>
        private Session(PrivateBusDaemon bus, FakeIBusDaemon daemon, IBusTextInput input, KeyTarget target)
        {
            _bus = bus;
            Daemon = daemon;
            Input = input;
            Target = target;
        }

        /// <summary>Gets the fake daemon.</summary>
        internal FakeIBusDaemon Daemon { get; }

        /// <summary>Gets the input method.</summary>
        internal IBusTextInput Input { get; }

        /// <summary>Gets the key target.</summary>
        internal KeyTarget Target { get; }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            Input.Dispose();
            await Task.Yield();
            Daemon.Dispose();
            _bus.Dispose();
        }

        /// <summary>Starts a session.</summary>
        /// <param name="engine">The global engine of the daemon.</param>
        /// <param name="answerTimeout">The time an unanswered key waits.</param>
        /// <param name="wake">Wakes the window thread, or null for nothing.</param>
        /// <returns>The session.</returns>
        internal static async Task<Session> StartAsync(string engine = "xkb:us::eng", int answerTimeout = IBusTextInput.AnswerTimeoutMilliseconds, Action? wake = null)
        {
            var bus = await PrivateBusDaemon.StartAsync();
            FakeIBusDaemon? daemon = null;
            IBusTextInput? input = null;
            try
            {
                daemon = await FakeIBusDaemon.StartAsync(bus.Address);
                daemon.GlobalEngine = engine;
                var target = new KeyTarget();
                var address = bus.Address;
                input = new(cancellation => OwnedBus.ConnectAsync(address, cancellation), target, wake ?? (static () => { }), "rpf-tests", answerTimeout);
                input.Start();
                await input.Started.WaitAsync(IBusTestWait.Deadline);
                return new(bus, daemon, input, target);
            }
            catch
            {
                input?.Dispose();
                daemon?.Dispose();
                bus.Dispose();
                throw;
            }
        }

        /// <summary>Lets the signals that are on their way arrive.</summary>
        /// <returns>The asynchronous operation.</returns>
        internal static Task SettleAsync() => Task.Delay(SettleMilliseconds);

        /// <summary>Gives a window the keyboard focus with composition enabled and waits until the context has the focus.</summary>
        /// <param name="surface">The surface.</param>
        /// <returns>The asynchronous operation.</returns>
        internal async Task FocusAsync(uint surface)
        {
            Input.SetEnabled(surface, true, TextInputPurpose.Normal);
            Input.OnKeyboardFocus(surface);
            Input.ReleaseKeys();
            await Assert.That(Input.ContextSurface).IsEqualTo(surface);
            await Daemon.WaitForRequestAsync(FocusIn);
        }

        /// <summary>Presses and releases a key and waits for the answers.</summary>
        /// <param name="surface">The surface.</param>
        /// <param name="keySym">The keysym.</param>
        /// <param name="code">The code.</param>
        /// <returns>The asynchronous operation.</returns>
        internal async Task TypeAsync(uint surface, uint keySym, uint code)
        {
            _ = Input.TryFilter(surface, Key(keySym, code, true, 0));
            _ = Input.TryFilter(surface, Key(keySym, code, false, 0));
            await WaitAnsweredAsync();
        }

        /// <summary>Waits until every key was answered.</summary>
        /// <returns>The asynchronous operation.</returns>
        internal async Task WaitAnsweredAsync()
        {
            if (!await IBusTestWait.UntilAsync(() => Input.TimeUntilRelease() <= 0))
            {
                throw new TimeoutException("The keys were not answered.");
            }

            await SettleAsync();
        }

        /// <summary>Waits for the next notification of a surface.</summary>
        /// <param name="surface">The surface.</param>
        /// <returns>The notification.</returns>
        internal async Task<NativeTextInputEvent> NextAsync(uint surface)
        {
            NativeTextInputEvent input = default;
            if (!await IBusTestWait.UntilAsync(() =>
            {
                Input.ReleaseKeys();
                return Input.TryDequeue(surface, out input);
            }))
            {
                throw new TimeoutException("No notification arrived.");
            }

            return input;
        }

        /// <summary>Waits until the keys reach the window.</summary>
        /// <param name="count">The number of keys.</param>
        /// <returns>The asynchronous operation.</returns>
        internal async Task WaitForKeysAsync(int count)
        {
            if (!await IBusTestWait.UntilAsync(() =>
            {
                Input.ReleaseKeys();
                lock (Target.Keys)
                {
                    return Target.Keys.Count >= count;
                }
            }))
            {
                throw new TimeoutException("The keys did not arrive.");
            }
        }
    }
}
