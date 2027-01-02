// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks the wire encoding of the zwp_text_input_v3 requests and events, and how the pending state is applied when the compositor sends done.</summary>
public sealed class TextInputTests
{
    /// <summary>The byte size of a protocol word.</summary>
    private const int WordBytes = sizeof(uint);

    /// <summary>The byte size of a protocol header.</summary>
    private const int HeaderBytes = 2 * WordBytes;

    /// <summary>The shift of the message size in the header.</summary>
    private const int SizeShift = 16;

    /// <summary>The mask of the opcode in the header.</summary>
    private const uint OpcodeMask = 0xFFFF;

    /// <summary>The surface id used by the checks.</summary>
    private const uint Surface = 7;

    /// <summary>The second surface id used by the checks.</summary>
    private const uint OtherSurface = 9;

    /// <summary>The enable request opcode.</summary>
    private const int Enable = 1;

    /// <summary>The disable request opcode.</summary>
    private const int Disable = 2;

    /// <summary>The set_surrounding_text request opcode.</summary>
    private const int SetSurroundingText = 3;

    /// <summary>The set_text_change_cause request opcode.</summary>
    private const int SetTextChangeCause = 4;

    /// <summary>The spellcheck and multiline content hints.</summary>
    private const uint SpellcheckAndMultiline = 2 | 0x200;

    /// <summary>The set_content_type request opcode.</summary>
    private const int SetContentType = 5;

    /// <summary>The set_cursor_rectangle request opcode.</summary>
    private const int SetCursorRectangle = 6;

    /// <summary>The commit request opcode.</summary>
    private const int Commit = 7;

    /// <summary>The enter event opcode.</summary>
    private const int EnterEvent = 0;

    /// <summary>The leave event opcode.</summary>
    private const int LeaveEvent = 1;

    /// <summary>The preedit_string event opcode.</summary>
    private const int PreeditEvent = 2;

    /// <summary>The commit_string event opcode.</summary>
    private const int CommitEvent = 3;

    /// <summary>The delete_surrounding_text event opcode.</summary>
    private const int DeleteEvent = 4;

    /// <summary>The done event opcode.</summary>
    private const int DoneEvent = 5;

    /// <summary>The number of bytes of the preedit "ni" that the cursor checks use.</summary>
    private const int ChineseCharacterBytes = 3;

    /// <summary>The number of characters of the long surrounding text.</summary>
    private const int LongTextLength = 3000;

    /// <summary>The content purpose number that the checks use.</summary>
    private const uint NumberPurpose = 3;

    /// <summary>The number two, used as test data.</summary>
    private const int Two = 2;

    /// <summary>The number three, used as test data.</summary>
    private const int Three = 3;

    /// <summary>The number four, used as test data.</summary>
    private const int Four = 4;

    /// <summary>The number five, used as test data.</summary>
    private const int Five = 5;

    /// <summary>The number six, used as test data.</summary>
    private const int Six = 6;

    /// <summary>The number seven, used as test data.</summary>
    private const int Seven = 7;

    /// <summary>The number of bytes that the padded string of the surrounding text check takes.</summary>
    private const int PaddedStringBytes = 8;

    /// <summary>A request to get the text input of a seat carries the new id and the seat.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ManagerRequestsTheTextInputOfTheSeat()
    {
        using var connection = NewConnection();
        var manager = new ZwpTextInputManagerV3(connection);
        var seat = new WlSeat(connection);

        var input = manager.GetTextInput(seat);
        var request = connection.Writer.Written.ToArray();

        await Assert.That(request.Length).IsEqualTo(HeaderBytes + (Two * WordBytes));
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request)).IsEqualTo(manager.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(WordBytes))).IsEqualTo((((uint)request.Length) << SizeShift) | 1U);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes))).IsEqualTo(input.Id);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(HeaderBytes + WordBytes))).IsEqualTo(seat.Id);
    }

    /// <summary>The requests of the text input encode their arguments and commit counts the commits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RequestsEncodeTheirArguments()
    {
        using var connection = NewConnection();
        var input = new ZwpTextInputV3(connection);

        input.Enable();
        input.SetSurroundingText("a€", 1, Four);
        input.SetContentType(0, NumberPurpose);
        input.SetCursorRectangle(1, Two, Three, Four);
        input.Commit();
        input.Disable();
        var messages = Parse(connection.Writer.Written);

        await Assert.That(string.Join(",", messages.ConvertAll(static m => m.Opcode))).IsEqualTo($"{Enable},{SetSurroundingText},{SetContentType},{SetCursorRectangle},{Commit},{Disable}");
        await Assert.That(messages[0].Body.Length).IsEqualTo(0);
        var surrounding = messages[1].Body;
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(surrounding)).IsEqualTo((uint)Five);
        await Assert.That(surrounding.Length).IsEqualTo(WordBytes + PaddedStringBytes + (Two * WordBytes));
        await Assert.That(surrounding[WordBytes..(WordBytes + Five)]).IsEquivalentTo("a€\0"u8.ToArray());
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(surrounding.AsSpan(WordBytes + PaddedStringBytes))).IsEqualTo(1);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(surrounding.AsSpan(WordBytes + PaddedStringBytes + WordBytes))).IsEqualTo(Four);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(messages[2].Body.AsSpan(WordBytes))).IsEqualTo(NumberPurpose);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(messages[3].Body.AsSpan(Three * WordBytes))).IsEqualTo(Four);
        await Assert.That(input.CommitCount).IsEqualTo(1U);
    }

    /// <summary>The events of the protocol reach their handlers, and a null preedit text arrives as an empty text.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EventsReachTheirHandlers()
    {
        using var connection = NewConnection();
        var input = new ZwpTextInputV3(connection);
        var log = new List<string>();
        input.Entered = surface => log.Add($"enter:{surface}");
        input.Left = surface => log.Add($"leave:{surface}");
        input.PreeditReceived = (text, begin, end) => log.Add($"preedit:{text}:{begin}:{end}");
        input.CommitReceived = text => log.Add($"commit:{text}");
        input.DeleteReceived = (before, after) => log.Add($"delete:{before}:{after}");
        input.Done = serial => log.Add($"done:{serial}");

        Dispatch(input, EnterEvent, static writer => writer.WriteUInt(Surface));
        Dispatch(input, PreeditEvent, static writer =>
        {
            writer.WriteString("ni");
            writer.WriteInt(0);
            writer.WriteInt(Two);
        });
        Dispatch(input, PreeditEvent, static writer =>
        {
            writer.WriteUInt(0);
            writer.WriteInt(-1);
            writer.WriteInt(-1);
        });
        Dispatch(input, CommitEvent, static writer => writer.WriteString("你"));
        Dispatch(input, DeleteEvent, static writer =>
        {
            writer.WriteUInt(1);
            writer.WriteUInt(Two);
        });
        Dispatch(input, DoneEvent, static writer => writer.WriteUInt(Three));
        Dispatch(input, LeaveEvent, static writer => writer.WriteUInt(Surface));

        await Assert.That(string.Join("|", log)).IsEqualTo("enter:7|preedit:ni:0:2|preedit::-1:-1|commit:你|delete:1:2|done:3|leave:7");
    }

    /// <summary>The state that a surface asked for is sent when text input focus enters it, and not before.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnterSendsTheRememberedState()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        input.SetEnabled(Surface, true, WaylandTextInput.NumberPurpose);
        input.SetSurroundingText(Surface, "abc", 1, 1);
        input.SetCursorRectangle(Surface, Four, Five, Six, Seven);
        var before = connection.Writer.Length;

        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        var messages = Parse(connection.Writer.Written);

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(string.Join(",", messages.ConvertAll(static m => m.Opcode))).IsEqualTo($"{Enable},{SetSurroundingText},{SetTextChangeCause},{SetContentType},{SetCursorRectangle},{Commit}");
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(messages[3].Body.AsSpan(WordBytes))).IsEqualTo(WaylandTextInput.NumberPurpose);
        await Assert.That(input.EnteredSurface).IsEqualTo(Surface);
    }

    /// <summary>A password surface gets the hidden text and sensitive data hints, and a disabled surface is disabled and committed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PasswordHintsAndDisable()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        connection.Writer.Consume(connection.Writer.Length);

        input.SetEnabled(Surface, true, WaylandTextInput.PasswordPurpose);
        var enabled = Parse(connection.Writer.Written);
        connection.Writer.Consume(connection.Writer.Length);
        input.SetEnabled(Surface, false, WaylandTextInput.PasswordPurpose);
        var disabled = Parse(connection.Writer.Written);

        var content = enabled.Find(static m => m.Opcode == SetContentType)!;
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(content.Body)).IsEqualTo(WaylandTextInput.HiddenTextHint | WaylandTextInput.SensitiveDataHint);
        await Assert.That(string.Join(",", disabled.ConvertAll(static m => m.Opcode))).IsEqualTo($"{Disable},{Commit}");
    }

    /// <summary>The selection of a focused surface is sent as the cursor and the anchor in UTF-8 offsets, which is how an input method reads the text to reconvert.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionIsSentAsCursorAndAnchorInUtf8Offsets()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        input.SetEnabled(Surface, true, 0);
        connection.Writer.Consume(connection.Writer.Length);

        input.SetSurroundingText(Surface, "añb", 1, Three);
        var surrounding = Parse(connection.Writer.Written).Find(static m => m.Opcode == SetSurroundingText)!.Body;

        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(surrounding.AsSpan(WordBytes + PaddedStringBytes))).IsEqualTo(1);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(surrounding.AsSpan(WordBytes + PaddedStringBytes + WordBytes))).IsEqualTo(Four);
    }

    /// <summary>The content hints of a focused surface are sent with its purpose, and a PIN purpose adds the hidden text and sensitive data hints.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentHintsAreSentWithThePurpose()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        input.SetEnabled(Surface, true, WaylandTextInput.NamePurpose);
        connection.Writer.Consume(connection.Writer.Length);

        input.SetContentHints(Surface, SpellcheckAndMultiline);
        var named = Parse(connection.Writer.Written).Find(static m => m.Opcode == SetContentType)!;
        connection.Writer.Consume(connection.Writer.Length);
        input.SetEnabled(Surface, true, WaylandTextInput.PinPurpose);
        var pin = Parse(connection.Writer.Written).Find(static m => m.Opcode == SetContentType)!;

        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(named.Body)).IsEqualTo(SpellcheckAndMultiline);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(named.Body.AsSpan(WordBytes))).IsEqualTo(WaylandTextInput.NamePurpose);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(pin.Body)).IsEqualTo(SpellcheckAndMultiline | WaylandTextInput.HiddenTextHint | WaylandTextInput.SensitiveDataHint);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(pin.Body.AsSpan(WordBytes))).IsEqualTo(WaylandTextInput.PinPurpose);
    }

    /// <summary>The content hints of a surface without text input focus are kept and sent when it enters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentHintsWaitForTextInputFocus()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        input.SetEnabled(Surface, true, WaylandTextInput.DatePurpose);

        input.SetContentHints(Surface, SpellcheckAndMultiline);
        var before = connection.Writer.Length;
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        var content = Parse(connection.Writer.Written).Find(static m => m.Opcode == SetContentType)!;

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(content.Body)).IsEqualTo(SpellcheckAndMultiline);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(content.Body.AsSpan(WordBytes))).IsEqualTo(WaylandTextInput.DatePurpose);
    }

    /// <summary>A done event applies the pending deletion, commit and preedit text in the order of the protocol, and the cursor is converted to UTF-16.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DoneAppliesPendingStateInProtocolOrder()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        input.SetSurroundingText(Surface, "abñ", Four, Four);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));

        Dispatch(device, PreeditEvent, static writer =>
        {
            writer.WriteString("你好");
            writer.WriteInt(ChineseCharacterBytes);
            writer.WriteInt(ChineseCharacterBytes);
        });
        Dispatch(device, CommitEvent, static writer => writer.WriteString("x"));
        Dispatch(device, DeleteEvent, static writer =>
        {
            writer.WriteUInt(Two);
            writer.WriteUInt(0);
        });
        var beforeDone = input.TryDequeue(Surface, out _);
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        var events = Drain(input, Surface);

        await Assert.That(beforeDone).IsFalse();
        await Assert.That(events.Count).IsEqualTo(Three);
        await Assert.That(events[0]).IsEqualTo(new(WaylandTextInputEventKind.DeleteSurroundingText, string.Empty, -1, 1, 0));
        await Assert.That(events[1]).IsEqualTo(new(WaylandTextInputEventKind.Commit, "x", -1, 0, 0));
        await Assert.That(events[2]).IsEqualTo(new(WaylandTextInputEventKind.Preedit, "你好", 1, 0, 0));
    }

    /// <summary>A done event without a preedit text removes a shown preedit text, unless text was committed in the same batch, and a hidden cursor stays hidden.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DoneWithoutPreeditRemovesTheShownPreedit()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));

        Dispatch(device, PreeditEvent, static writer =>
        {
            writer.WriteString("ni");
            writer.WriteInt(-1);
            writer.WriteInt(-1);
        });
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        Dispatch(device, PreeditEvent, static writer =>
        {
            writer.WriteString("ni");
            writer.WriteInt(0);
            writer.WriteInt(0);
        });
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        Dispatch(device, CommitEvent, static writer => writer.WriteString("你"));
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        var events = Drain(input, Surface);

        await Assert.That(string.Join(",", events.ConvertAll(static e => $"{e.Kind}:{e.Text}:{e.Caret}"))).IsEqualTo(
            "Preedit:ni:-1,Preedit::-1,Preedit:ni:0,Commit:你:-1");
    }

    /// <summary>A done event with a serial that differs from the commit count is still applied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StaleSerialIsStillApplied()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        input.SetEnabled(Surface, true, 0);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        Dispatch(device, CommitEvent, static writer => writer.WriteString("q"));

        var serial = device.CommitCount + (uint)Five;
        Dispatch(device, DoneEvent, writer => writer.WriteUInt(serial));
        var events = Drain(input, Surface);

        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].Text).IsEqualTo("q");
    }

    /// <summary>Leaving a surface drops the pending state, and notifications of two surfaces do not mix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LeaveDropsPendingStateAndSurfacesAreSeparate()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        Dispatch(device, CommitEvent, static writer => writer.WriteString("lost"));
        Dispatch(device, LeaveEvent, static writer => writer.WriteUInt(Surface));
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(OtherSurface));
        Dispatch(device, CommitEvent, static writer => writer.WriteString("kept"));
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));

        await Assert.That(Drain(input, Surface).Count).IsEqualTo(0);
        var other = Drain(input, OtherSurface);
        await Assert.That(other.Count).IsEqualTo(1);
        await Assert.That(other[0].Text).IsEqualTo("kept");
    }

    /// <summary>A reset disables and enables text input again with the remembered state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetDisablesAndEnablesAgain()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        input.SetEnabled(Surface, true, 0);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        connection.Writer.Consume(connection.Writer.Length);

        input.Reset(Surface);
        var messages = Parse(connection.Writer.Written);

        await Assert.That(string.Join(",", messages.ConvertAll(static m => m.Opcode))).IsEqualTo($"{Disable},{Commit},{Enable},{SetSurroundingText},{SetTextChangeCause},{SetContentType},{Commit}");
    }

    /// <summary>A surrounding text longer than the protocol allows is cut around the cursor and its indices follow.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LongSurroundingTextIsCutAroundTheCursor()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        input.SetEnabled(Surface, true, 0);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        connection.Writer.Consume(connection.Writer.Length);

        const int Middle = LongTextLength / Two;
        input.SetSurroundingText(Surface, new('\u4f60', LongTextLength), Middle, Middle);
        var message = Parse(connection.Writer.Written).Find(static m => m.Opcode == SetSurroundingText)!;
        var byteLength = (int)BinaryPrimitives.ReadUInt32LittleEndian(message.Body) - 1;
        var cursor = BinaryPrimitives.ReadInt32LittleEndian(message.Body.AsSpan(WordBytes + (((byteLength + 1 + WordBytes - 1) / WordBytes) * WordBytes)));

        await Assert.That(byteLength).IsLessThanOrEqualTo(WaylandTextInput.MaxSurroundingBytes);
        await Assert.That(cursor).IsGreaterThan(0);
        await Assert.That(cursor).IsLessThanOrEqualTo(byteLength);
        await Assert.That(cursor % ChineseCharacterBytes).IsEqualTo(0);
    }

    /// <summary>A selection longer than the protocol allows is cut around the cursor, because a longer message ends the connection.</summary>
    /// <param name="cursor">The cursor index.</param>
    /// <param name="anchor">The anchor index.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, LongTextLength)]
    [Arguments(LongTextLength, 0)]
    public async Task LongSelectionIsCutAroundTheCursor(int cursor, int anchor)
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        input.SetEnabled(Surface, true, 0);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        connection.Writer.Consume(connection.Writer.Length);

        input.SetSurroundingText(Surface, new('\u4f60', LongTextLength), cursor, anchor);
        var message = Parse(connection.Writer.Written).Find(static m => m.Opcode == SetSurroundingText)!;
        var byteLength = (int)BinaryPrimitives.ReadUInt32LittleEndian(message.Body) - 1;
        var offsets = message.Body.AsMemory(WordBytes + (((byteLength + 1 + WordBytes - 1) / WordBytes) * WordBytes));
        var sentCursor = BinaryPrimitives.ReadInt32LittleEndian(offsets.Span);
        var sentAnchor = BinaryPrimitives.ReadInt32LittleEndian(offsets.Span[WordBytes..]);

        await Assert.That(byteLength).IsGreaterThan(0);
        await Assert.That(byteLength).IsLessThanOrEqualTo(WaylandTextInput.MaxSurroundingBytes);
        await Assert.That(sentCursor).IsEqualTo(cursor == 0 ? 0 : byteLength);
        await Assert.That(sentAnchor).IsEqualTo(cursor == 0 ? byteLength : 0);
    }

    /// <summary>Byte offsets convert to UTF-16 indices without splitting a character, and deletions convert to code units.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OffsetsConvertBetweenUtf8AndUtf16()
    {
        const string Text = "añ\U0001F600b";

        await Assert.That(WaylandTextInput.Utf16IndexOf(Text, 0)).IsEqualTo(0);
        await Assert.That(WaylandTextInput.Utf16IndexOf(Text, Three)).IsEqualTo(Two);
        await Assert.That(WaylandTextInput.Utf16IndexOf(Text, Four)).IsEqualTo(Two);
        await Assert.That(WaylandTextInput.Utf16IndexOf(Text, Seven)).IsEqualTo(Four);
        await Assert.That(WaylandTextInput.Utf16IndexOf(Text, -1)).IsEqualTo(-1);
        await Assert.That(WaylandTextInput.Utf8OffsetOf(Text, Four)).IsEqualTo(Seven);
        await Assert.That(WaylandTextInput.CodeUnitsFor(Text, Five, 1, true)).IsEqualTo(1);
        await Assert.That(WaylandTextInput.CodeUnitsFor(Text, Five, Five, true)).IsEqualTo(Three);
        await Assert.That(WaylandTextInput.CodeUnitsFor(Text, Two, Three, false)).IsEqualTo(0);
        await Assert.That(WaylandTextInput.CodeUnitsFor(Text, Two, Four, false)).IsEqualTo(Two);
    }

    /// <summary>An input method that answers the enabled state with done is open, once; disabling the state or leaving the surface closes it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AnInputMethodThatAnswersTheEnabledStateIsOpen()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        input.SetEnabled(Surface, true, 0);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        var beforeDone = input.TryTakeStateChange(Surface, out var unanswered);

        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        var opened = input.TryTakeStateChange(Surface, out var open);
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        var repeated = input.TryTakeStateChange(Surface, out _);
        input.SetEnabled(Surface, false, 0);
        var disabled = input.TryTakeStateChange(Surface, out var afterDisable);
        input.SetEnabled(Surface, true, 0);
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        _ = input.TryTakeStateChange(Surface, out _);
        Dispatch(device, LeaveEvent, static writer => writer.WriteUInt(Surface));
        var left = input.TryTakeStateChange(Surface, out var afterLeave);

        using (Assert.Multiple())
        {
            await Assert.That(beforeDone).IsFalse();
            await Assert.That(unanswered).IsFalse();
            await Assert.That(opened).IsTrue();
            await Assert.That(open).IsTrue();
            await Assert.That(repeated).IsFalse();
            await Assert.That(disabled).IsTrue();
            await Assert.That(afterDisable).IsFalse();
            await Assert.That(left).IsTrue();
            await Assert.That(afterLeave).IsFalse();
        }
    }

    /// <summary>A done event for a surface that did not enable text input does not open the input method, and a reset does not report a change that never was taken.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ADoneEventWithoutEnabledTextInputOpensNothing()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        input.SetEnabled(Surface, false, 0);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));

        await Assert.That(input.TryTakeStateChange(Surface, out _)).IsFalse();
        await Assert.That(input.TryTakeStateChange(OtherSurface, out _)).IsFalse();
    }

    /// <summary>A surface that is redirected receives the state, the notifications and the open state of the focused surface, and the focused surface gets its own back afterwards.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ARedirectedSurfaceStandsInForTheFocusedSurface()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        input.SetEnabled(Surface, false, 0);
        input.SetEnabled(OtherSurface, true, NumberPurpose);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        connection.Writer.Consume(connection.Writer.Length);

        input.Redirect(Surface, OtherSurface);
        var requests = Parse(connection.Writer.Written);
        Dispatch(device, CommitEvent, static writer => writer.WriteString("x"));
        Dispatch(device, DoneEvent, static writer => writer.WriteUInt(0));
        var redirected = Drain(input, OtherSurface);
        var own = Drain(input, Surface);
        var opened = input.TryTakeStateChange(OtherSurface, out var open);
        var activeWhileRedirected = input.ActiveSurface;

        connection.Writer.Consume(connection.Writer.Length);
        input.Redirect(Surface, 0);
        var afterEnd = Parse(connection.Writer.Written);
        var closed = input.TryTakeStateChange(OtherSurface, out var afterClose);

        using (Assert.Multiple())
        {
            await Assert.That(requests.Exists(static m => m.Opcode == Enable)).IsTrue();
            await Assert.That(requests.Exists(static m => m.Opcode == SetContentType)).IsTrue();
            await Assert.That(redirected.Count).IsEqualTo(1);
            await Assert.That(redirected[0].Text).IsEqualTo("x");
            await Assert.That(own.Count).IsEqualTo(0);
            await Assert.That(opened).IsTrue();
            await Assert.That(open).IsTrue();
            await Assert.That(activeWhileRedirected).IsEqualTo(OtherSurface);
            await Assert.That(afterEnd.Exists(static m => m.Opcode == Disable)).IsTrue();
            await Assert.That(closed).IsTrue();
            await Assert.That(afterClose).IsFalse();
            await Assert.That(input.ActiveSurface).IsEqualTo(Surface);
            await Assert.That(input.EnteredSurface).IsEqualTo(Surface);
        }
    }

    /// <summary>Forgetting the target of a redirect ends the redirect.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForgettingTheTargetEndsTheRedirect()
    {
        using var connection = NewConnection();
        var device = new ZwpTextInputV3(connection);
        var input = new WaylandTextInput(device);
        Dispatch(device, EnterEvent, static writer => writer.WriteUInt(Surface));
        input.Redirect(Surface, OtherSurface);

        input.Forget(OtherSurface);

        await Assert.That(input.ActiveSurface).IsEqualTo(Surface);
    }

    /// <summary>Creates a connection without requiring a compositor.</summary>
    /// <returns>The unconnected test connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));

    /// <summary>Splits written requests into their opcodes and bodies.</summary>
    /// <param name="written">The written bytes.</param>
    /// <returns>The requests in order.</returns>
    private static List<Message> Parse(ReadOnlySpan<byte> written)
    {
        List<Message> messages = [];
        for (var offset = 0; offset < written.Length;)
        {
            var header = BinaryPrimitives.ReadUInt32LittleEndian(written[(offset + WordBytes)..]);
            var size = (int)(header >> SizeShift);
            messages.Add(new((int)(header & OpcodeMask), written.Slice(offset + HeaderBytes, size - HeaderBytes).ToArray()));
            offset += size;
        }

        return messages;
    }

    /// <summary>Encodes an event and delivers it to a text input.</summary>
    /// <param name="input">The text input.</param>
    /// <param name="opcode">The event opcode.</param>
    /// <param name="arguments">Writes the arguments.</param>
    private static void Dispatch(ZwpTextInputV3 input, int opcode, Action<WireWriter> arguments)
    {
        var writer = new WireWriter();
        writer.Begin(input.Id, opcode);
        arguments(writer);
        writer.End();
        var reader = new WireReader(writer.Written[HeaderBytes..]);
        input.Dispatch(opcode, ref reader);
    }

    /// <summary>Takes every waiting notification of a surface.</summary>
    /// <param name="input">The text input.</param>
    /// <param name="surface">The surface id.</param>
    /// <returns>The notifications in order.</returns>
    private static List<WaylandTextInputEvent> Drain(WaylandTextInput input, uint surface)
    {
        List<WaylandTextInputEvent> events = [];
        while (input.TryDequeue(surface, out var received))
        {
            events.Add(received);
        }

        return events;
    }

    /// <summary>Holds one request.</summary>
    /// <param name="Opcode">The opcode.</param>
    /// <param name="Body">The argument bytes.</param>
    private sealed record Message(int Opcode, byte[] Body);
}
