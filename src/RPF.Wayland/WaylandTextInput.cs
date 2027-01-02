// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>
/// Keeps the text input state of the windows of a seat, sends it to the compositor and applies the compositor's pending preedit, commit and
/// deletion notifications when it sends done, in the order that the zwp_text_input_v3 protocol prescribes.
/// </summary>
internal sealed class WaylandTextInput
{
    /// <summary>The content purpose for free text.</summary>
    internal const uint NormalPurpose = 0;

    /// <summary>The content purpose for letters.</summary>
    internal const uint AlphaPurpose = 1;

    /// <summary>The content purpose for digits.</summary>
    internal const uint DigitsPurpose = 2;

    /// <summary>The content purpose for numbers.</summary>
    internal const uint NumberPurpose = 3;

    /// <summary>The content purpose for telephone numbers.</summary>
    internal const uint PhonePurpose = 4;

    /// <summary>The content purpose for web addresses.</summary>
    internal const uint UrlPurpose = 5;

    /// <summary>The content purpose for email addresses.</summary>
    internal const uint EmailPurpose = 6;

    /// <summary>The content purpose for names of people.</summary>
    internal const uint NamePurpose = 7;

    /// <summary>The content purpose for passwords.</summary>
    internal const uint PasswordPurpose = 8;

    /// <summary>The content purpose for personal identification numbers.</summary>
    internal const uint PinPurpose = 9;

    /// <summary>The content purpose for dates.</summary>
    internal const uint DatePurpose = 10;

    /// <summary>The content purpose for times.</summary>
    internal const uint TimePurpose = 11;

    /// <summary>The content purpose for dates with times.</summary>
    internal const uint DateTimePurpose = 12;

    /// <summary>The content hint that asks the input method to hide the text.</summary>
    internal const uint HiddenTextHint = 0x40;

    /// <summary>The content hint that marks the text as sensitive.</summary>
    internal const uint SensitiveDataHint = 0x80;

    /// <summary>The largest surrounding text that the protocol allows, in UTF-8 bytes.</summary>
    internal const int MaxSurroundingBytes = 4000;

    /// <summary>The number of UTF-16 code units of a surrogate pair.</summary>
    private const int SurrogatePairLength = 2;

    /// <summary>The divisor that splits the byte budget of a trimmed surrounding text between the two sides of the selection.</summary>
    private const int BudgetSides = 2;

    /// <summary>The text change cause for a change that the input method did not make.</summary>
    private const uint OtherChangeCause = 1;

    /// <summary>The protocol object.</summary>
    private readonly ZwpTextInputV3 _device;

    /// <summary>The state that each surface asked for.</summary>
    private readonly Dictionary<uint, SurfaceState> _surfaces = [];

    /// <summary>The notifications that wait for each surface.</summary>
    private readonly Dictionary<uint, Queue<WaylandTextInputEvent>> _events = [];

    /// <summary>The surface whose state stands in for a surface that has text input focus, by the surface that has it: a hosted child that holds the keyboard focus of its window.</summary>
    private readonly Dictionary<uint, uint> _redirects = [];

    /// <summary>The surface that has text input focus, or zero.</summary>
    private uint _entered;

    /// <summary>The pending preedit text, or null when no preedit_string arrived since the last done.</summary>
    private string? _pendingPreedit;

    /// <summary>The pending cursor begin in UTF-8 bytes.</summary>
    private int _pendingCursorBegin;

    /// <summary>The pending commit text, or null when no commit_string arrived since the last done.</summary>
    private string? _pendingCommit;

    /// <summary>The pending deletion before the cursor in UTF-8 bytes.</summary>
    private uint _pendingDeleteBefore;

    /// <summary>The pending deletion after the cursor in UTF-8 bytes.</summary>
    private uint _pendingDeleteAfter;

    /// <summary>Whether a preedit text is currently shown.</summary>
    private bool _hasPreedit;

    /// <summary>Initializes a new instance of the <see cref="WaylandTextInput"/> class and wires the events of the protocol object.</summary>
    /// <param name="device">The protocol object.</param>
    internal WaylandTextInput(ZwpTextInputV3 device)
    {
        ArgumentNullException.ThrowIfNull(device);
        _device = device;
        device.Entered = OnEntered;
        device.Left = OnLeft;
        device.PreeditReceived = OnPreedit;
        device.CommitReceived = text => _pendingCommit = text;
        device.DeleteReceived = (before, after) => (_pendingDeleteBefore, _pendingDeleteAfter) = (before, after);
        device.Done = OnDone;
    }

    /// <summary>Gets the surface that has text input focus, or zero.</summary>
    internal uint EnteredSurface => _entered;

    /// <summary>Gets the surface whose state is sent and whose notifications are queued: the surface that has text input focus, or the surface it is redirected to.</summary>
    internal uint ActiveSurface => Active(_entered);

    /// <summary>Converts a UTF-8 byte offset in a text to a UTF-16 index.</summary>
    /// <param name="text">The text.</param>
    /// <param name="byteOffset">The offset in UTF-8 bytes, which is rounded down to a character boundary.</param>
    /// <returns>The index in UTF-16 code units, or -1 for a negative offset.</returns>
    internal static int Utf16IndexOf(string text, int byteOffset)
    {
        if (byteOffset < 0)
        {
            return -1;
        }

        var bytes = 0;
        var index = 0;
        while (index < text.Length)
        {
            var length = char.IsHighSurrogate(text[index]) && index + 1 < text.Length ? SurrogatePairLength : 1;
            var width = Encoding.UTF8.GetByteCount(text.AsSpan(index, length));
            if (bytes + width > byteOffset)
            {
                break;
            }

            bytes += width;
            index += length;
        }

        return index;
    }

    /// <summary>Converts a UTF-16 index in a text to a UTF-8 byte offset.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index in UTF-16 code units.</param>
    /// <returns>The offset in UTF-8 bytes.</returns>
    internal static int Utf8OffsetOf(string text, int index) => Encoding.UTF8.GetByteCount(text.AsSpan(0, Math.Clamp(index, 0, text.Length)));

    /// <summary>Counts the UTF-16 code units that fit in a number of UTF-8 bytes from a position, walking backward or forward and never splitting a character.</summary>
    /// <param name="text">The text.</param>
    /// <param name="from">The start index in UTF-16 code units.</param>
    /// <param name="bytes">The number of UTF-8 bytes.</param>
    /// <param name="backward">Whether to walk toward the start of the text.</param>
    /// <returns>The number of UTF-16 code units.</returns>
    internal static int CodeUnitsFor(string text, int from, uint bytes, bool backward)
    {
        var position = Math.Clamp(from, 0, text.Length);
        var consumed = 0U;
        var units = 0;
        while (backward ? position > units : position + units < text.Length)
        {
            var length = StepLength(text, position, units, backward);
            var start = backward ? position - units - length : position + units;
            var width = (uint)Encoding.UTF8.GetByteCount(text.AsSpan(start, length));
            if (consumed + width > bytes)
            {
                break;
            }

            consumed += width;
            units += length;
        }

        return units;
    }

    /// <summary>
    /// Makes the state and the notifications of another surface stand in for a surface while it has text input focus. Wayland gives keyboard focus to the toplevel only, so a
    /// subsurface that holds the focus of its toplevel is the target of the toplevel.
    /// </summary>
    /// <param name="surface">The surface that has text input focus from the compositor.</param>
    /// <param name="target">The surface that stands in for it, or zero to end the redirect.</param>
    internal void Redirect(uint surface, uint target)
    {
        var before = Active(_entered);
        if (target == 0 || target == surface)
        {
            _ = _redirects.Remove(surface);
        }
        else
        {
            _redirects[surface] = target;
        }

        var after = Active(_entered);
        if (after == before)
        {
            return;
        }

        if (_surfaces.TryGetValue(before, out var previous))
        {
            DisableIfEnabled(previous);
            previous.Open = false;
        }

        ClearPending();
        _hasPreedit = false;
        if (_surfaces.TryGetValue(after, out var state))
        {
            state.SentEnabled = false;
            Apply(state, true);
        }
    }

    /// <summary>Takes the change of the input method state of a surface that happened since the last call.</summary>
    /// <param name="surface">The surface id.</param>
    /// <param name="open">Whether an input method is attached to the surface: true once the compositor answered the enabled state, false once it was withdrawn or focus was lost.</param>
    /// <returns>Whether the state changed.</returns>
    internal bool TryTakeStateChange(uint surface, out bool open)
    {
        if (!_surfaces.TryGetValue(surface, out var state) || state.Open == state.ReportedOpen)
        {
            open = false;
            return false;
        }

        state.ReportedOpen = state.Open;
        open = state.Open;
        return true;
    }

    /// <summary>Enables or disables text input for a surface and sends its content type when the surface has text input focus.</summary>
    /// <param name="surface">The surface id.</param>
    /// <param name="enabled">Whether the focused control accepts composition.</param>
    /// <param name="purpose">The content purpose.</param>
    internal void SetEnabled(uint surface, bool enabled, uint purpose)
    {
        var state = State(surface);
        state.Enabled = enabled;
        state.Purpose = purpose;
        if (!enabled)
        {
            state.Open = false;
        }

        if (surface != Active(_entered))
        {
            return;
        }

        Apply(state, true);
    }

    /// <summary>Sets the content hints of a surface and sends the content type when the surface has text input focus.</summary>
    /// <param name="surface">The surface id.</param>
    /// <param name="hints">The content hints, in the values of the protocol.</param>
    internal void SetContentHints(uint surface, uint hints)
    {
        var state = State(surface);
        if (state.Hints == hints)
        {
            return;
        }

        state.Hints = hints;
        ApplyIfFocused(surface, state, true);
    }

    /// <summary>Sets the cursor rectangle of a surface in surface coordinates.</summary>
    /// <param name="surface">The surface id.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal void SetCursorRectangle(uint surface, int x, int y, int width, int height)
    {
        var state = State(surface);
        state.Rectangle = (x, y, width, height);
        ApplyIfFocused(surface, state, false);
    }

    /// <summary>Sets the text around the cursor of a surface.</summary>
    /// <param name="surface">The surface id.</param>
    /// <param name="text">The text around the cursor.</param>
    /// <param name="cursor">The cursor index in UTF-16 code units.</param>
    /// <param name="anchor">The selection anchor index in UTF-16 code units.</param>
    internal void SetSurroundingText(uint surface, string text, int cursor, int anchor)
    {
        ArgumentNullException.ThrowIfNull(text);
        var state = State(surface);
        (state.Text, state.Cursor, state.Anchor) = Trim(text, cursor, anchor);
        ApplyIfFocused(surface, state, false);
    }

    /// <summary>Makes the input method forget its state for a surface by disabling and enabling text input again.</summary>
    /// <param name="surface">The surface id.</param>
    internal void Reset(uint surface)
    {
        _pendingPreedit = null;
        _pendingCommit = null;
        _hasPreedit = false;
        if (surface != Active(_entered) || !_surfaces.TryGetValue(surface, out var state) || !state.Enabled)
        {
            return;
        }

        _device.Disable();
        _device.Commit();
        state.SentEnabled = false;
        state.Open = false;
        Apply(state, true);
    }

    /// <summary>Takes the next notification of a surface.</summary>
    /// <param name="surface">The surface id.</param>
    /// <param name="input">The notification.</param>
    /// <returns>Whether a notification was waiting.</returns>
    internal bool TryDequeue(uint surface, out WaylandTextInputEvent input)
    {
        input = default;
        return _events.TryGetValue(surface, out var queue) && queue.TryDequeue(out input);
    }

    /// <summary>Forgets a closed surface.</summary>
    /// <param name="surface">The surface id.</param>
    internal void Forget(uint surface)
    {
        _ = _surfaces.Remove(surface);
        _ = _events.Remove(surface);
        _ = _redirects.Remove(surface);
        foreach (var pair in _redirects)
        {
            if (pair.Value == surface)
            {
                _ = _redirects.Remove(pair.Key);
                break;
            }
        }

        _entered = _entered == surface ? 0 : _entered;
    }

    /// <summary>Starts text input on a surface that already had keyboard focus when the text input object was created.</summary>
    /// <param name="surface">The surface id.</param>
    internal void Focus(uint surface) => OnEntered(surface);

    /// <summary>Destroys the protocol object.</summary>
    internal void Retire() => _device.Destroy();

    /// <summary>Returns the length of the character that the walk consumes next, which is two code units for a surrogate pair.</summary>
    /// <param name="text">The text.</param>
    /// <param name="position">The start of the walk.</param>
    /// <param name="units">The code units consumed so far.</param>
    /// <param name="backward">Whether the walk goes toward the start of the text.</param>
    /// <returns>One or two.</returns>
    private static int StepLength(string text, int position, int units, bool backward)
    {
        if (backward)
        {
            var last = position - units - 1;
            return last > 0 && char.IsLowSurrogate(text[last]) && char.IsHighSurrogate(text[last - 1]) ? SurrogatePairLength : 1;
        }

        var next = position + units;
        return next + 1 < text.Length && char.IsHighSurrogate(text[next]) && char.IsLowSurrogate(text[next + 1]) ? SurrogatePairLength : 1;
    }

    /// <summary>Cuts a surrounding text to the protocol limit around the selection, or around the cursor when the selection itself is too long.</summary>
    /// <param name="text">The text.</param>
    /// <param name="cursor">The cursor index.</param>
    /// <param name="anchor">The anchor index.</param>
    /// <returns>The text that fits, with the cursor and anchor indices in it.</returns>
    private static (string Text, int Cursor, int Anchor) Trim(string text, int cursor, int anchor)
    {
        cursor = Math.Clamp(cursor, 0, text.Length);
        anchor = Math.Clamp(anchor, 0, text.Length);
        if (Encoding.UTF8.GetByteCount(text) <= MaxSurroundingBytes)
        {
            return (text, cursor, anchor);
        }

        var low = Math.Min(cursor, anchor);
        var high = Math.Max(cursor, anchor);
        var selected = Encoding.UTF8.GetByteCount(text.AsSpan(low, high - low));
        if (selected > MaxSurroundingBytes)
        {
            // A longer message ends the connection, so keep the cursor and only the near part of the selection.
            (low, high, selected) = (cursor, cursor, 0);
        }

        var budget = (uint)(MaxSurroundingBytes - selected);
        var before = CodeUnitsFor(text, low, budget / BudgetSides, true);
        var after = CodeUnitsFor(text, high, budget - (uint)Encoding.UTF8.GetByteCount(text.AsSpan(low - before, before)), false);
        var start = low - before;
        var end = high + after;
        return (text[start..end], cursor - start, Math.Clamp(anchor, start, end) - start);
    }

    /// <summary>Resolves the surface whose state stands in for a surface that has text input focus.</summary>
    /// <param name="entered">The surface that has text input focus, or zero.</param>
    /// <returns>The redirect target of the surface, or the surface itself.</returns>
    private uint Active(uint entered) => entered != 0 && _redirects.TryGetValue(entered, out var target) ? target : entered;

    /// <summary>Gets or creates the state of a surface.</summary>
    /// <param name="surface">The surface id.</param>
    /// <returns>The state.</returns>
    private SurfaceState State(uint surface)
    {
        ref var state = ref CollectionsMarshal.GetValueRefOrAddDefault(_surfaces, surface, out _);
        return state ??= new();
    }

    /// <summary>Sends the state of a surface when it has text input focus and wants text input.</summary>
    /// <param name="surface">The surface id.</param>
    /// <param name="state">The state of the surface.</param>
    /// <param name="contentType">Whether to send the content type too.</param>
    private void ApplyIfFocused(uint surface, SurfaceState state, bool contentType)
    {
        if (surface != Active(_entered) || !state.Enabled)
        {
            return;
        }

        Apply(state, contentType);
    }

    /// <summary>Sends the state of the focused surface to the compositor and commits it.</summary>
    /// <param name="state">The state to send.</param>
    /// <param name="contentType">Whether to send the content type too.</param>
    private void Apply(SurfaceState state, bool contentType)
    {
        if (!state.Enabled)
        {
            DisableIfEnabled(state);
            return;
        }

        if (!state.SentEnabled)
        {
            _device.Enable();
            state.SentEnabled = true;
            contentType = true;
        }

        _device.SetSurroundingText(state.Text, Utf8OffsetOf(state.Text, state.Cursor), Utf8OffsetOf(state.Text, state.Anchor));
        _device.SetTextChangeCause(OtherChangeCause);
        if (contentType)
        {
            var password = state.Purpose is PasswordPurpose or PinPurpose;
            _device.SetContentType(state.Hints | (password ? HiddenTextHint | SensitiveDataHint : 0), state.Purpose);
        }

        if (state.Rectangle is var (x, y, width, height))
        {
            _device.SetCursorRectangle(x, y, width, height);
        }

        _device.Commit();
    }

    /// <summary>Disables text input when it was enabled.</summary>
    /// <param name="state">The state of the focused surface.</param>
    private void DisableIfEnabled(SurfaceState state)
    {
        if (!state.SentEnabled)
        {
            return;
        }

        _device.Disable();
        _device.Commit();
        state.SentEnabled = false;
        state.Open = false;
    }

    /// <summary>Starts text input on a surface that got text input focus, which sends its remembered state.</summary>
    /// <param name="surface">The surface id.</param>
    private void OnEntered(uint surface)
    {
        _entered = surface;
        ClearPending();
        _hasPreedit = false;
        if (!_surfaces.TryGetValue(Active(surface), out var state))
        {
            return;
        }

        state.SentEnabled = false;
        state.Open = false;
        Apply(state, true);
    }

    /// <summary>Forgets the pending state of a surface that lost text input focus; the compositor already disabled text input for it.</summary>
    /// <param name="surface">The surface id.</param>
    private void OnLeft(uint surface)
    {
        if (_surfaces.TryGetValue(Active(surface), out var state))
        {
            state.SentEnabled = false;
            state.Open = false;
        }

        if (_entered == surface)
        {
            _entered = 0;
        }

        ClearPending();
        _hasPreedit = false;
    }

    /// <summary>Stores a pending preedit text.</summary>
    /// <param name="text">The preedit text.</param>
    /// <param name="begin">The cursor begin in UTF-8 bytes.</param>
    /// <param name="end">The cursor end in UTF-8 bytes.</param>
    private void OnPreedit(string text, int begin, int end)
    {
        _pendingPreedit = text;
        _pendingCursorBegin = begin;
        _ = end;
    }

    /// <summary>Applies the pending state in the order of the protocol: delete surrounding text, insert the commit text, then set the new preedit text.</summary>
    /// <param name="serial">The serial that the compositor knows; it differs from the commit count when the state that the application sent is newer.</param>
    private void OnDone(uint serial)
    {
        _ = serial;
        if (_entered == 0)
        {
            ClearPending();
            return;
        }

        var active = Active(_entered);
        var queue = Queue(active);
        var state = State(active);
        state.Open |= state.SentEnabled;
        if (_pendingDeleteBefore != 0 || _pendingDeleteAfter != 0)
        {
            var before = CodeUnitsFor(state.Text, state.Cursor, _pendingDeleteBefore, true);
            var after = CodeUnitsFor(state.Text, state.Cursor, _pendingDeleteAfter, false);
            queue.Enqueue(new(WaylandTextInputEventKind.DeleteSurroundingText, string.Empty, -1, before, after));
        }

        var committed = !string.IsNullOrEmpty(_pendingCommit);
        if (committed)
        {
            queue.Enqueue(new(WaylandTextInputEventKind.Commit, _pendingCommit!, -1, 0, 0));
        }

        EnqueuePreedit(queue, committed);
        ClearPending();
    }

    /// <summary>Queues the new preedit text, or the removal of the shown one.</summary>
    /// <param name="queue">The queue of the focused surface.</param>
    /// <param name="committed">Whether text was committed in the same batch, which ends the shown preedit text by itself.</param>
    private void EnqueuePreedit(Queue<WaylandTextInputEvent> queue, bool committed)
    {
        var preedit = _pendingPreedit ?? string.Empty;
        if (preedit.Length > 0)
        {
            queue.Enqueue(new(WaylandTextInputEventKind.Preedit, preedit, Utf16IndexOf(preedit, _pendingCursorBegin), 0, 0));
            _hasPreedit = true;
            return;
        }

        if (_hasPreedit && !committed)
        {
            queue.Enqueue(new(WaylandTextInputEventKind.Preedit, string.Empty, -1, 0, 0));
        }

        _hasPreedit = false;
    }

    /// <summary>Gets or creates the notification queue of a surface.</summary>
    /// <param name="surface">The surface id.</param>
    /// <returns>The queue.</returns>
    private Queue<WaylandTextInputEvent> Queue(uint surface)
    {
        ref var queue = ref CollectionsMarshal.GetValueRefOrAddDefault(_events, surface, out _);
        return queue ??= new();
    }

    /// <summary>Drops the pending state.</summary>
    private void ClearPending()
    {
        _pendingPreedit = null;
        _pendingCommit = null;
        _pendingCursorBegin = 0;
        _pendingDeleteBefore = 0;
        _pendingDeleteAfter = 0;
    }

    /// <summary>Holds what a surface asked the input method to know.</summary>
    private sealed class SurfaceState
    {
        /// <summary>Gets or sets whether the surface wants text input.</summary>
        internal bool Enabled { get; set; }

        /// <summary>Gets or sets whether the compositor was told to enable text input.</summary>
        internal bool SentEnabled { get; set; }

        /// <summary>Gets or sets whether an input method answered the enabled state with a done event and has not been left or disabled since.</summary>
        internal bool Open { get; set; }

        /// <summary>Gets or sets the open state that the owner of the surface last took.</summary>
        internal bool ReportedOpen { get; set; }

        /// <summary>Gets or sets the content purpose.</summary>
        internal uint Purpose { get; set; }

        /// <summary>Gets or sets the content hints.</summary>
        internal uint Hints { get; set; }

        /// <summary>Gets or sets the cursor rectangle in surface coordinates, or null.</summary>
        internal (int X, int Y, int Width, int Height)? Rectangle { get; set; }

        /// <summary>Gets or sets the text around the cursor.</summary>
        internal string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the cursor index in the text, in UTF-16 code units.</summary>
        internal int Cursor { get; set; }

        /// <summary>Gets or sets the anchor index in the text, in UTF-16 code units.</summary>
        internal int Anchor { get; set; }
    }
}
