// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;
using System.Runtime.InteropServices;
using RPF.Presentation;
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux;

/// <summary>
/// The IBus input method of the windows of a process, for a display server whose compositor offers no input method of its own: one IBus input
/// context that follows the keyboard focus, the keys of the focused window forwarded to it, and its preedit, commit and deletion signals turned into
/// the <see cref="NativeTextInputEvent"/> notifications that <see cref="ImeCompositionRouter"/> turns into WPF composition events.
/// </summary>
/// <remarks>
/// <para>
/// A key of a window whose control takes composition is held until IBus answers <c>ProcessKeyEvent</c>; a key that the engine did not use reaches the
/// window in its original order with the notifications (<see cref="IBusEventQueue"/>), and a key that it used is dropped, as GTK does. A key that IBus
/// does not answer within <see cref="AnswerTimeoutMilliseconds"/> reaches the window.
/// </para>
/// <para>
/// The members without a thread note run on the thread of the windows. The <see cref="IIBusContextSink"/> members run on the receive loop of the
/// connection and wake the windows.
/// </para>
/// </remarks>
internal sealed class IBusTextInput : IIBusContextSink, IWaylandKeyFilter, IDisposable
{
    /// <summary>The time an unanswered key waits before it reaches the window, in milliseconds.</summary>
    internal const int AnswerTimeoutMilliseconds = 3000;

    /// <summary>The IBus purpose for free text.</summary>
    internal const uint FreeFormPurpose = 0;

    /// <summary>The IBus purpose of alphabetic text.</summary>
    internal const uint AlphaPurpose = 1;

    /// <summary>The IBus purpose of digits.</summary>
    internal const uint DigitsPurpose = 2;

    /// <summary>The IBus purpose of a number.</summary>
    internal const uint NumberPurpose = 3;

    /// <summary>The IBus purpose of a telephone number.</summary>
    internal const uint PhonePurpose = 4;

    /// <summary>The IBus purpose of a URL.</summary>
    internal const uint UrlPurpose = 5;

    /// <summary>The IBus purpose of an e-mail address.</summary>
    internal const uint EmailPurpose = 6;

    /// <summary>The IBus purpose of a name.</summary>
    internal const uint NamePurpose = 7;

    /// <summary>The IBus purpose of a password.</summary>
    internal const uint PasswordPurpose = 8;

    /// <summary>The IBus purpose of a PIN.</summary>
    internal const uint PinPurpose = 9;

    /// <summary>The IBus hint for spell checking.</summary>
    internal const uint SpellCheckHint = 1;

    /// <summary>The IBus hint for word completion.</summary>
    internal const uint WordCompletionHint = 4;

    /// <summary>The IBus hint for lower case.</summary>
    internal const uint LowercaseHint = 8;

    /// <summary>The IBus hint for upper case characters.</summary>
    internal const uint UppercaseCharsHint = 16;

    /// <summary>The IBus hint for upper case words.</summary>
    internal const uint UppercaseWordsHint = 32;

    /// <summary>The IBus hint for upper case sentences.</summary>
    internal const uint UppercaseSentencesHint = 64;

    /// <summary>The IBus hint for private text that the engine must not learn.</summary>
    internal const uint PrivateHint = 2048;

    /// <summary>The prefix of the names of the engines that are plain keyboard layouts.</summary>
    private const string KeyboardLayoutPrefix = "xkb:";

    /// <summary>The X11 modifier bits that IBus reads: Shift, Lock, Control and Mod1 to Mod5.</summary>
    private const uint ModifierBits = 0xFF;

    /// <summary>The X11 bit of Shift.</summary>
    private const uint ShiftBit = 1;

    /// <summary>The X11 bit of Control.</summary>
    private const uint ControlBit = 4;

    /// <summary>The X11 bit of Mod1, Alt.</summary>
    private const uint AltBit = 8;

    /// <summary>The X11 bit of Mod4, Super.</summary>
    private const uint SuperBit = 64;

    /// <summary>The zwp_text_input_v3 hint for completion.</summary>
    private const uint CompletionContentHint = 1;

    /// <summary>The zwp_text_input_v3 hint for spell checking.</summary>
    private const uint SpellCheckContentHint = 2;

    /// <summary>The zwp_text_input_v3 hint for automatic capitalization.</summary>
    private const uint AutoCapitalizationContentHint = 4;

    /// <summary>The zwp_text_input_v3 hint for lower case.</summary>
    private const uint LowercaseContentHint = 8;

    /// <summary>The zwp_text_input_v3 hint for upper case.</summary>
    private const uint UppercaseContentHint = 16;

    /// <summary>The zwp_text_input_v3 hint for title case.</summary>
    private const uint TitlecaseContentHint = 32;

    /// <summary>The zwp_text_input_v3 hint for sensitive data.</summary>
    private const uint SensitiveDataContentHint = 128;

    /// <summary>The number of answered calls that are kept for reuse.</summary>
    private const int CallPoolSize = 8;

    /// <summary>Opens the connection to the IBus bus.</summary>
    private readonly Func<CancellationToken, Task<OwnedBus>> _connect;

    /// <summary>Receives the keys that reach the windows.</summary>
    private readonly IIBusKeyTarget _target;

    /// <summary>Wakes the thread of the windows.</summary>
    private readonly Action _wake;

    /// <summary>The client name that the daemon shows.</summary>
    private readonly string _clientName;

    /// <summary>The time an unanswered key waits, in milliseconds.</summary>
    private readonly int _answerTimeout;

    /// <summary>The keys and notifications in their order.</summary>
    private readonly IBusEventQueue _queue = new();

    /// <summary>The state that each surface asked for.</summary>
    private readonly Dictionary<uint, SurfaceState> _surfaces = [];

    /// <summary>The subsurface that stands in for a surface while that surface has keyboard focus, by the surface: a child source that holds the focus of its window.</summary>
    private readonly Dictionary<uint, uint> _redirects = [];

    /// <summary>Stops the connection attempt.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>Synchronizes the preedit state of the signals and the surrounding text that the deletions read.</summary>
    private readonly Lock _gate = new();

    /// <summary>The answered calls kept for reuse.</summary>
    private readonly IBusKeyCall?[] _calls = new IBusKeyCall?[CallPoolSize];

    /// <summary>
    /// Completes when the connection attempt finished. Its continuations run asynchronously, so that code waiting for it never runs on the receive
    /// loop of the connection, which it could block.
    /// </summary>
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The context once it is created.</summary>
    private IBusInputContext? _context;

    /// <summary>The surface that has keyboard focus, or zero.</summary>
    private uint _focus;

    /// <summary>The surface that the context has the focus for, or zero; the signals belong to it.</summary>
    private uint _contextSurface;

    /// <summary>Whether the state of the focused surface must be sent again, because the context was created after it changed.</summary>
    private int _syncNeeded;

    /// <summary>The preedit text that IBus sent last.</summary>
    private string _preeditText = string.Empty;

    /// <summary>The caret of <see cref="_preeditText"/>.</summary>
    private int _preeditCaret;

    /// <summary>The clause styles of <see cref="_preeditText"/>.</summary>
    private ImePreeditRun[]? _preeditRuns;

    /// <summary>Whether IBus shows the preedit text.</summary>
    private bool _preeditVisible;

    /// <summary>Whether a preedit text was reported and not yet committed or cleared.</summary>
    private bool _composing;

    /// <summary>The surrounding text that was sent last, which the deletions of IBus count in.</summary>
    private string _surroundingText = string.Empty;

    /// <summary>The cursor in <see cref="_surroundingText"/>, in UTF-16 code units.</summary>
    private int _surroundingCursor;

    /// <summary>Whether the global engine is an input method rather than a keyboard layout: one or zero.</summary>
    private int _engineOpen;

    /// <summary>Whether the open state was reported as open.</summary>
    private bool _reportedOpen;

    /// <summary>The number of calls kept in <see cref="_calls"/>.</summary>
    private int _callCount;

    /// <summary>Whether the input method was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="IBusTextInput"/> class.</summary>
    /// <param name="connect">Opens the connection to the IBus bus.</param>
    /// <param name="target">Receives the keys that reach the windows.</param>
    /// <param name="wake">Wakes the thread of the windows; called from the receive loop.</param>
    /// <param name="clientName">The client name that the daemon shows.</param>
    /// <param name="answerTimeout">The time an unanswered key waits, in milliseconds.</param>
    internal IBusTextInput(Func<CancellationToken, Task<OwnedBus>> connect, IIBusKeyTarget target, Action wake, string clientName, int answerTimeout = AnswerTimeoutMilliseconds)
    {
        ArgumentNullException.ThrowIfNull(connect);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(wake);
        ArgumentNullException.ThrowIfNull(clientName);
        _connect = connect;
        _target = target;
        _wake = wake;
        _clientName = clientName;
        _answerTimeout = Math.Max(1, answerTimeout);
    }

    /// <summary>Gets a task that completes when the connection attempt finished, whether or not it succeeded.</summary>
    internal Task Started => _started.Task;

    /// <summary>Gets a value indicating whether the input context exists.</summary>
    internal bool IsConnected => Volatile.Read(ref _context) is not null;

    /// <summary>Gets the surface that the input context has the focus for, or zero.</summary>
    internal uint ContextSurface => Volatile.Read(ref _contextSurface);

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _stop.Cancel();
        var context = Interlocked.Exchange(ref _context, null);
        if (context is not null && _contextSurface != 0)
        {
            context.FocusOut();
        }

        context?.Dispose();
        _stop.Dispose();
    }

    /// <inheritdoc />
    public bool TryFilter(WaylandWindow window, in WaylandKeyEvent key)
    {
        ArgumentNullException.ThrowIfNull(window);
        return TryFilter(window.SurfaceId, in key);
    }

    /// <inheritdoc />
    public void OnKeyboardFocus(uint surface)
    {
        if (_focus == surface)
        {
            return;
        }

        if (_focus != 0)
        {
            // A key that waits for the window that lost the focus would arrive after its leave event.
            _queue.Remove(Active(_focus), keys: true, notifications: false);
        }

        _focus = surface;
        Sync();
    }

    /// <inheritdoc />
    public void OnKeyboardRedirect(uint surface, uint target)
    {
        var before = Active(_focus);
        if (target == 0 || target == surface)
        {
            _ = _redirects.Remove(surface);
        }
        else
        {
            _redirects[surface] = target;
        }

        var after = Active(_focus);
        if (after == before)
        {
            return;
        }

        if (before != 0)
        {
            // The window that lost the focus of its parent was told that the keyboard left it.
            _queue.Remove(before, keys: true, notifications: false);
        }

        Sync();
    }

    /// <summary>Connects to IBus and creates the input context in the background. A daemon that cannot be reached leaves the windows without IBus.</summary>
    internal void Start() => _ = Task.Run(ConnectAsync);

    /// <summary>Enables or disables composition for a surface.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="enabled">Whether the focused control takes composition.</param>
    /// <param name="purpose">The kind of text of the control.</param>
    internal void SetEnabled(uint surface, bool enabled, TextInputPurpose purpose)
    {
        var state = State(surface);
        state.Enabled = enabled && purpose != TextInputPurpose.Password;
        state.Purpose = Purpose(purpose);
        state.ContentSent = false;
        Sync();
    }

    /// <summary>Sets the content hints of a surface, in the values of zwp_text_input_v3.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="hints">The hints.</param>
    internal void SetContentHints(uint surface, uint hints)
    {
        var state = State(surface);
        var converted = Hints(hints);
        if (state.Hints == converted)
        {
            return;
        }

        state.Hints = converted;
        state.ContentSent = false;
        Sync();
    }

    /// <summary>Sets the caret rectangle of a surface in the pixels of the window.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal void SetCursorRectangle(uint surface, int x, int y, int width, int height)
    {
        var state = State(surface);
        state.Rectangle = (x, y, width, height);
        if (surface == _contextSurface && Volatile.Read(ref _context) is { } context)
        {
            context.SetCursorLocation(x, y, width, height);
        }
    }

    /// <summary>Sets the text around the caret of a surface.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="text">The text.</param>
    /// <param name="cursor">The caret, in UTF-16 code units.</param>
    /// <param name="anchor">The other end of the selection, in UTF-16 code units.</param>
    internal void SetSurroundingText(uint surface, string text, int cursor, int anchor)
    {
        ArgumentNullException.ThrowIfNull(text);
        var state = State(surface);
        cursor = Math.Clamp(cursor, 0, text.Length);
        anchor = Math.Clamp(anchor, 0, text.Length);
        if (state.Text == text && state.Cursor == cursor && state.Anchor == anchor)
        {
            return;
        }

        (state.Text, state.Cursor, state.Anchor) = (text, cursor, anchor);
        if (surface == _contextSurface)
        {
            SendSurroundingText(state);
        }
    }

    /// <summary>Makes the engine forget its composition. The router already completed the composition with the preedit text, so the notifications that wait are dropped.</summary>
    /// <param name="surface">The surface.</param>
    internal void Reset(uint surface)
    {
        lock (_gate)
        {
            _composing = false;
            _preeditText = string.Empty;
            _preeditRuns = null;
        }

        _queue.Remove(surface, keys: false, notifications: true);
        if (surface == _contextSurface && Volatile.Read(ref _context) is { } context)
        {
            context.Reset();
        }
    }

    /// <summary>Forgets a closed surface.</summary>
    /// <param name="surface">The surface.</param>
    internal void Forget(uint surface)
    {
        _ = _surfaces.Remove(surface);
        _queue.Remove(surface, keys: true, notifications: true);
        _ = _redirects.Remove(surface);
        foreach (var pair in _redirects)
        {
            if (pair.Value == surface)
            {
                _ = _redirects.Remove(pair.Key);
                break;
            }
        }

        _focus = _focus == surface ? 0 : _focus;
        Sync();
    }

    /// <summary>Offers a key of a surface. A key of the surface that the context serves goes to IBus; any key goes behind the keys and notifications that wait.</summary>
    /// <param name="surface">The surface that has keyboard focus; the key belongs to the subsurface that stands in for it, if any.</param>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key was taken; it reaches the window later through <see cref="IIBusKeyTarget"/> unless IBus uses it.</returns>
    internal bool TryFilter(uint surface, in WaylandKeyEvent key)
    {
        surface = Active(surface);
        if (surface == _contextSurface && Volatile.Read(ref _context) is { } context)
        {
            var sequence = _queue.AddKey(surface, key, Math.Max(1, Environment.TickCount64 + _answerTimeout));
            var call = RentCall(sequence);
            try
            {
                var state = (key.ModifierMask & ModifierBits) | (key.Pressed ? 0 : IBusInputContext.ReleaseMask);
                _queue.AttachCall(sequence, context.ProcessKeyEvent(key.KeySym, key.EvdevCode, state, call));
            }
            catch (Exception error) when (IsUnavailable(error))
            {
                _ = _queue.Resolve(sequence, false);
            }

            return true;
        }

        if (_queue.IsEmpty)
        {
            return false;
        }

        _ = _queue.AddKey(surface, key, 0);
        return true;
    }

    /// <summary>Gives the windows the keys whose turn it is: answered keys that the engine did not use, and keys whose answer is overdue.</summary>
    internal void ReleaseKeys()
    {
        if (Interlocked.Exchange(ref _syncNeeded, 0) != 0)
        {
            Sync();
        }

        var now = Environment.TickCount64;
        while (_queue.TryTakeKey(now, out var surface, out var key))
        {
            _target.Deliver(surface, in key);
        }
    }

    /// <summary>Takes the next notification of a surface: a change of the open state, or a preedit, commit or deletion whose turn it is.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="input">The notification.</param>
    /// <returns>Whether a notification was taken.</returns>
    internal bool TryDequeue(uint surface, out NativeTextInputEvent input)
    {
        if (surface == Active(_focus) && TryTakeOpenChange(out var open))
        {
            input = NativeTextInputEvent.ModeChanged(open ? 1 : 0, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged);
            return true;
        }

        if (_queue.TryTakeText(surface, out input))
        {
            return true;
        }

        if (_queue.TimeUntilRelease(Environment.TickCount64) == 0)
        {
            // A key that can go holds back the notifications behind it until the window took it in the next pass; a key that waits for its answer
            // wakes the window when the answer arrives.
            _wake();
        }

        return false;
    }

    /// <summary>Gets the time until a key that waits for its answer is overdue.</summary>
    /// <returns>The time in milliseconds, or -1 when no key waits.</returns>
    internal int TimeUntilRelease() => _queue.TimeUntilRelease(Environment.TickCount64);

    /// <inheritdoc />
    void IIBusContextSink.OnPreedit(string text, int caret, ImePreeditRun[]? runs, bool visible)
    {
        lock (_gate)
        {
            _preeditText = text;
            _preeditCaret = caret;
            _preeditRuns = runs;
            _preeditVisible = visible;
            ReportPreedit();
        }

        _wake();
    }

    /// <inheritdoc />
    void IIBusContextSink.OnPreeditVisible(bool visible)
    {
        lock (_gate)
        {
            if (_preeditVisible == visible)
            {
                return;
            }

            _preeditVisible = visible;
            ReportPreedit();
        }

        _wake();
    }

    /// <inheritdoc />
    void IIBusContextSink.OnCommit(string text)
    {
        lock (_gate)
        {
            _composing = false;
            _preeditText = string.Empty;
            _preeditRuns = null;
            _queue.AddText(Volatile.Read(ref _contextSurface), NativeTextInputEvent.Commit(text));
        }

        _wake();
    }

    /// <inheritdoc />
    void IIBusContextSink.OnDeleteSurroundingText(int offset, uint count)
    {
        if (offset > 0 || count == 0)
        {
            // A range that does not touch the cursor cannot be expressed as a deletion around the caret.
            return;
        }

        lock (_gate)
        {
            var before = Math.Min((uint)-(long)offset, count);
            var after = count - before;
            var unitsBefore = IBusText.CodeUnits(_surroundingText, _surroundingCursor, before, backward: true);
            var unitsAfter = IBusText.CodeUnits(_surroundingText, _surroundingCursor, after, backward: false);
            _queue.AddText(Volatile.Read(ref _contextSurface), NativeTextInputEvent.Delete(unitsBefore, unitsAfter));
        }

        _wake();
    }

    /// <inheritdoc />
    void IIBusContextSink.OnForwardKey(uint keySym, uint keyCode, uint state)
    {
        var pressed = (state & IBusInputContext.ReleaseMask) == 0;
        var modifiers = ((state & ShiftBit) != 0 ? KeyMap.ShiftFlag : 0) | ((state & ControlBit) != 0 ? KeyMap.ControlFlag : 0) |
            ((state & AltBit) != 0 ? KeyMap.AltFlag : 0) | ((state & SuperBit) != 0 ? KeyMap.SuperFlag : 0);
        var key = new WaylandKeyEvent(
            keyCode,
            pressed,
            modifiers,
            pressed ? XkbKeyboard.KeySymText(keySym) : 0,
            pressed ? DeadKeys.SpacingAccent(keySym) : '\0',
            keySym,
            state & ModifierBits);
        _ = _queue.AddKey(Volatile.Read(ref _contextSurface), key, 0);
        _wake();
    }

    /// <inheritdoc />
    void IIBusContextSink.OnEngine(string name)
    {
        var open = name.Length != 0 && !name.StartsWith(KeyboardLayoutPrefix, StringComparison.Ordinal);
        if (Interlocked.Exchange(ref _engineOpen, open ? 1 : 0) == (open ? 1 : 0))
        {
            return;
        }

        _wake();
    }

    /// <summary>Hands the answer of IBus for a key to the queue; on the receive loop.</summary>
    /// <param name="call">The call.</param>
    /// <param name="handled">Whether the engine used the key.</param>
    internal void OnKeyAnswer(IBusKeyCall call, bool handled)
    {
        _ = _queue.Resolve(call.Sequence, handled);
        ReturnCall(call);
        _wake();
    }

    /// <summary>Maps the kind of text of a control to the purpose of IBus, which has the values of GTK.</summary>
    /// <param name="purpose">The kind of text.</param>
    /// <returns>The purpose.</returns>
    private static uint Purpose(TextInputPurpose purpose) => purpose switch
    {
        TextInputPurpose.Alpha => AlphaPurpose,
        TextInputPurpose.Digits => DigitsPurpose,
        TextInputPurpose.Number => NumberPurpose,
        TextInputPurpose.Phone => PhonePurpose,
        TextInputPurpose.Url => UrlPurpose,
        TextInputPurpose.Email => EmailPurpose,
        TextInputPurpose.Name => NamePurpose,
        TextInputPurpose.Password => PasswordPurpose,
        TextInputPurpose.Pin => PinPurpose,
        _ => FreeFormPurpose,
    };

    /// <summary>Maps the content hints of zwp_text_input_v3 to the hints of IBus.</summary>
    /// <param name="hints">The hints.</param>
    /// <returns>The IBus hints.</returns>
    private static uint Hints(uint hints) =>
        ((hints & CompletionContentHint) != 0 ? WordCompletionHint : 0) |
        ((hints & SpellCheckContentHint) != 0 ? SpellCheckHint : 0) |
        ((hints & AutoCapitalizationContentHint) != 0 ? UppercaseSentencesHint : 0) |
        ((hints & LowercaseContentHint) != 0 ? LowercaseHint : 0) |
        ((hints & UppercaseContentHint) != 0 ? UppercaseCharsHint : 0) |
        ((hints & TitlecaseContentHint) != 0 ? UppercaseWordsHint : 0) |
        ((hints & SensitiveDataContentHint) != 0 ? PrivateHint : 0);

    /// <summary>Tells whether an exception means that the bus is gone.</summary>
    /// <param name="error">The exception.</param>
    /// <returns>Whether the bus cannot be used.</returns>
    private static bool IsUnavailable(Exception error) =>
        error is DBusConnectionException or DBusErrorReplyException or IOException or SocketException or InvalidOperationException or ObjectDisposedException or OperationCanceledException;

    /// <summary>Queues the preedit notification for the current preedit state; under <see cref="_gate"/>.</summary>
    private void ReportPreedit()
    {
        var surface = Volatile.Read(ref _contextSurface);
        if (_preeditVisible && _preeditText.Length != 0)
        {
            _composing = true;
            _queue.AddText(surface, NativeTextInputEvent.Preedit(_preeditText, _preeditCaret, _preeditRuns));
        }
        else if (_composing)
        {
            // An empty or hidden preedit without a commit cancels the composition.
            _composing = false;
            _queue.AddText(surface, NativeTextInputEvent.Preedit(string.Empty));
        }
    }

    /// <summary>Connects to IBus and creates the context.</summary>
    /// <returns>The connection attempt.</returns>
    private async Task ConnectAsync()
    {
        try
        {
            var bus = await _connect(_stop.Token).ConfigureAwait(false);
            var context = await IBusInputContext.CreateAsync(bus, _clientName, this, _stop.Token).ConfigureAwait(false);
            if (Interlocked.CompareExchange(ref _context, context, null) is not null || _stop.IsCancellationRequested)
            {
                context.Dispose();
                return;
            }

            Volatile.Write(ref _syncNeeded, 1);
            _wake();
        }
        catch (Exception error) when (IsUnavailable(error) || error is DBusConnectFailedException or ArgumentException)
        {
            // Without a daemon the windows keep their keys.
        }
        finally
        {
            _ = _started.TrySetResult();
        }
    }

    /// <summary>Takes a change of the open state of the focused window.</summary>
    /// <param name="open">Whether the input method is open.</param>
    /// <returns>Whether the state changed since it was reported.</returns>
    private bool TryTakeOpenChange(out bool open)
    {
        open = _contextSurface != 0 && Volatile.Read(ref _engineOpen) != 0;
        if (open == _reportedOpen)
        {
            return false;
        }

        _reportedOpen = open;
        return true;
    }

    /// <summary>Gives the context the focus of the surface that has the keyboard focus and takes composition, and sends its state.</summary>
    private void Sync()
    {
        if (Volatile.Read(ref _context) is not { } context)
        {
            return;
        }

        var focus = Active(_focus);
        var wanted = focus != 0 && _surfaces.TryGetValue(focus, out var state) && state.Enabled ? focus : 0;
        if (wanted == _contextSurface)
        {
            if (wanted != 0)
            {
                SendState(context, _surfaces[wanted], contentOnly: true);
            }

            return;
        }

        if (_contextSurface != 0)
        {
            context.FocusOut();
            lock (_gate)
            {
                _composing = false;
                _preeditText = string.Empty;
                _preeditRuns = null;
                _preeditVisible = false;
            }
        }

        Volatile.Write(ref _contextSurface, wanted);
        if (wanted == 0)
        {
            return;
        }

        var target = _surfaces[wanted];
        target.ContentSent = false;
        SendState(context, target, contentOnly: false);
        context.FocusIn();
        _wake();
    }

    /// <summary>Sends the content type, the caret and the surrounding text of a surface.</summary>
    /// <param name="context">The context.</param>
    /// <param name="state">The state of the surface.</param>
    /// <param name="contentOnly">Whether only a changed content type is sent.</param>
    private void SendState(IBusInputContext context, SurfaceState state, bool contentOnly)
    {
        if (!state.ContentSent)
        {
            context.SetContentType(state.Purpose, state.Hints);
            state.ContentSent = true;
        }

        if (contentOnly)
        {
            return;
        }

        if (state.Rectangle is var (x, y, width, height))
        {
            context.SetCursorLocation(x, y, width, height);
        }

        SendSurroundingText(state);
    }

    /// <summary>Sends the surrounding text of the surface that the context serves and keeps it for the deletions.</summary>
    /// <param name="state">The state of the surface.</param>
    private void SendSurroundingText(SurfaceState state)
    {
        lock (_gate)
        {
            _surroundingText = state.Text;
            _surroundingCursor = state.Cursor;
        }

        if (Volatile.Read(ref _context) is { } context)
        {
            context.SetSurroundingText(state.Text, IBusText.ScalarCount(state.Text, state.Cursor), IBusText.ScalarCount(state.Text, state.Anchor));
        }
    }

    /// <summary>Resolves the surface that stands in for a surface that has keyboard focus.</summary>
    /// <param name="surface">The surface, or zero.</param>
    /// <returns>The subsurface that the surface redirects to, or the surface itself.</returns>
    private uint Active(uint surface) => surface != 0 && _redirects.TryGetValue(surface, out var target) ? target : surface;

    /// <summary>Gets or creates the state of a surface.</summary>
    /// <param name="surface">The surface.</param>
    /// <returns>The state.</returns>
    private SurfaceState State(uint surface)
    {
        ref var state = ref CollectionsMarshal.GetValueRefOrAddDefault(_surfaces, surface, out _);
        return state ??= new();
    }

    /// <summary>Takes a call object from the pool or creates one.</summary>
    /// <param name="sequence">The sequence number of the key.</param>
    /// <returns>The call object.</returns>
    private IBusKeyCall RentCall(ulong sequence)
    {
        IBusKeyCall? call = null;
        lock (_calls)
        {
            if (_callCount != 0)
            {
                _callCount--;
                call = _calls[_callCount];
                _calls[_callCount] = null;
            }
        }

        call ??= new(this);
        call.Sequence = sequence;
        return call;
    }

    /// <summary>Returns an answered call object to the pool.</summary>
    /// <param name="call">The call object.</param>
    private void ReturnCall(IBusKeyCall call)
    {
        lock (_calls)
        {
            if (_callCount < _calls.Length)
            {
                _calls[_callCount] = call;
                _callCount++;
            }
        }
    }

    /// <summary>The state that a surface asked for.</summary>
    private sealed class SurfaceState
    {
        /// <summary>Gets or sets a value indicating whether the focused control takes composition.</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets the IBus purpose.</summary>
        public uint Purpose { get; set; }

        /// <summary>Gets or sets the IBus hints.</summary>
        public uint Hints { get; set; }

        /// <summary>Gets or sets a value indicating whether the content type was sent since it changed.</summary>
        public bool ContentSent { get; set; }

        /// <summary>Gets or sets the caret rectangle, or null before one was reported.</summary>
        public (int X, int Y, int Width, int Height)? Rectangle { get; set; }

        /// <summary>Gets or sets the text around the caret.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the caret in <see cref="Text"/>.</summary>
        public int Cursor { get; set; }

        /// <summary>Gets or sets the other end of the selection in <see cref="Text"/>.</summary>
        public int Anchor { get; set; }
    }
}
