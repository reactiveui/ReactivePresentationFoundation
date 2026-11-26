// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Tests;

/// <summary>Verifies that the IMM32 composition messages of a window decode into the input method notifications of the host, with recorded message sequences.</summary>
public sealed class WindowsImeCompositionDecoderTests
{
    /// <summary>The flags of a message that carries a composition string with its attributes and cursor.</summary>
    private const uint Composing = Imm32.GcsCompStr | Imm32.GcsCompAttr | Imm32.GcsCursorPos;

    /// <summary>The number of notifications of a typed and converted word.</summary>
    private const int FourEvents = 4;

    /// <summary>The number of clauses of the attribute check.</summary>
    private const int FiveRuns = 5;

    /// <summary>The length of the converted two character clause.</summary>
    private const int TwoCharacters = 2;

    /// <summary>The cursor position behind a two character clause.</summary>
    private const int CursorBehindClause = 2;

    /// <summary>Typing and converting a Japanese word queues a preedit for each step, then the commit, and the end message adds nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task JapaneseTypingAndConversionDecodesInOrder()
    {
        var decoder = new ImeCompositionDecoder();
        var reader = new FakeReader();
        var started = decoder.Handle(Imm32.WmImeStartComposition, 0, reader);
        reader.Set("k", [Imm32.AttrInput], 1);
        var first = decoder.Handle(Imm32.WmImeComposition, (nint)Composing, reader);
        reader.Set("か", [Imm32.AttrInput], 1);
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)Composing, reader);
        reader.Set("漢字", [Imm32.AttrTargetConverted, Imm32.AttrTargetConverted], CursorBehindClause);
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)Composing, reader);
        reader.Result = "漢字";
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)Imm32.GcsResultStr, reader);
        var ended = decoder.Handle(Imm32.WmImeEndComposition, 0, reader);
        var events = Drain(decoder);

        await Assert.That(started).IsTrue();
        await Assert.That(first).IsTrue();
        await Assert.That(ended).IsTrue();
        await Assert.That(decoder.IsComposing).IsFalse();
        await Assert.That(events.Count).IsEqualTo(FourEvents);
        await Assert.That(events[0].Text).IsEqualTo("k");
        await Assert.That(events[0].Caret).IsEqualTo(1);
        await Assert.That(Describe(events[0].Runs![0])).IsEqualTo("0+1:Input");
        await Assert.That(events[1].Text).IsEqualTo("か");
        await Assert.That(events[2].Text).IsEqualTo("漢字");
        await Assert.That(events[2].Caret).IsEqualTo(-1);
        await Assert.That(Describe(events[2].Runs![0])).IsEqualTo("0+2:TargetConverted");
        await Assert.That(events[3].Kind).IsEqualTo(NativeTextInputEventKind.Commit);
        await Assert.That(events[3].Text).IsEqualTo("漢字");
    }

    /// <summary>A message that carries a result and the next composition string queues the commit before the preedit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResultComesBeforeTheNextCompositionString()
    {
        var decoder = new ImeCompositionDecoder();
        var reader = new FakeReader { Result = "今日" };
        reader.Set("は", [Imm32.AttrInput], 1);
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)(Composing | Imm32.GcsResultStr), reader);
        var events = Drain(decoder);

        await Assert.That(events.Count).IsEqualTo(TwoCharacters);
        await Assert.That(events[0].Kind).IsEqualTo(NativeTextInputEventKind.Commit);
        await Assert.That(events[0].Text).IsEqualTo("今日");
        await Assert.That(events[1].Kind).IsEqualTo(NativeTextInputEventKind.Preedit);
        await Assert.That(events[1].Text).IsEqualTo("は");
    }

    /// <summary>A message without flags cancels the composition with an empty preedit, and the end message does not repeat it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancelledCompositionQueuesOneEmptyPreedit()
    {
        var decoder = new ImeCompositionDecoder();
        var reader = new FakeReader();
        _ = decoder.Handle(Imm32.WmImeStartComposition, 0, reader);
        reader.Set("ni", [Imm32.AttrInput, Imm32.AttrInput], CursorBehindClause);
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)Composing, reader);
        _ = decoder.Handle(Imm32.WmImeComposition, 0, reader);
        _ = decoder.Handle(Imm32.WmImeEndComposition, 0, reader);
        var events = Drain(decoder);

        await Assert.That(events.Count).IsEqualTo(TwoCharacters);
        await Assert.That(events[1].Kind).IsEqualTo(NativeTextInputEventKind.Preedit);
        await Assert.That(events[1].Text).IsEmpty();
    }

    /// <summary>The end message of a composition that ended without a result queues an empty preedit, and one that ended with a result queues nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndMessageCancelsOnlyAnOutstandingPreedit()
    {
        var outstanding = new ImeCompositionDecoder();
        var reader = new FakeReader();
        reader.Set("a", [Imm32.AttrInput], 1);
        _ = outstanding.Handle(Imm32.WmImeComposition, (nint)Composing, reader);
        _ = outstanding.Handle(Imm32.WmImeEndComposition, 0, reader);
        var cancelled = Drain(outstanding);

        var committed = new ImeCompositionDecoder();
        reader.Result = "a";
        _ = committed.Handle(Imm32.WmImeComposition, (nint)Imm32.GcsResultStr, reader);
        _ = committed.Handle(Imm32.WmImeEndComposition, 0, reader);
        var kept = Drain(committed);

        await Assert.That(cancelled.Count).IsEqualTo(TwoCharacters);
        await Assert.That(cancelled[1].Text).IsEmpty();
        await Assert.That(kept.Count).IsEqualTo(1);
        await Assert.That(kept[0].Kind).IsEqualTo(NativeTextInputEventKind.Commit);
    }

    /// <summary>Clauses of one attribute become one run, in the styles of the attribute values, and the caret is dropped when it is not next to typed text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttributesBecomeClauseRuns()
    {
        var decoder = new ImeCompositionDecoder();
        var reader = new FakeReader();
        reader.Set(
            "abcdef",
            [Imm32.AttrConverted, Imm32.AttrConverted, Imm32.AttrTargetConverted, Imm32.AttrInputError, Imm32.AttrFixedConverted, Imm32.AttrTargetNotConverted],
            TwoCharacters);
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)Composing, reader);
        var runs = Drain(decoder)[0];

        await Assert.That(runs.Caret).IsEqualTo(-1);
        await Assert.That(runs.Runs!.Count).IsEqualTo(FiveRuns);
        await Assert.That(Describe(runs.Runs[0])).IsEqualTo("0+2:Converted");
        await Assert.That(Describe(runs.Runs[1])).IsEqualTo("2+1:TargetConverted");
        await Assert.That(Describe(runs.Runs[2])).IsEqualTo("3+1:InputError");
        await Assert.That(Describe(runs.Runs[3])).IsEqualTo("4+1:FixedConverted");
        await Assert.That(Describe(runs.Runs[4])).IsEqualTo("5+1:TargetNotConverted");
    }

    /// <summary>The cursor counts when the character before or after it is typed text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CursorCountsNextToTypedText()
    {
        var decoder = new ImeCompositionDecoder();
        var reader = new FakeReader();
        reader.Set("abc", [Imm32.AttrConverted, Imm32.AttrInput, Imm32.AttrConverted], 1);
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)Composing, reader);
        reader.Set("abc", [Imm32.AttrConverted, Imm32.AttrInput, Imm32.AttrConverted], TwoCharacters);
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)Composing, reader);
        var events = Drain(decoder);

        await Assert.That(events[0].Caret).IsEqualTo(1);
        await Assert.That(events[1].Caret).IsEqualTo(TwoCharacters);
    }

    /// <summary>A message that only reports the cursor does not end the composition, and a message that is no composition message is left to the default procedure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CursorOnlyMessageAndOtherMessagesQueueNothing()
    {
        var decoder = new ImeCompositionDecoder();
        var reader = new FakeReader();
        reader.Set("a", [Imm32.AttrInput], 1);
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)Composing, reader);
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)Imm32.GcsCursorPos, reader);
        var other = decoder.Handle(Imm32.WmImeSetContext, 0, reader);
        var events = Drain(decoder);

        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(other).IsFalse();
    }

    /// <summary>After the host cancelled the composition itself, the end message of the input method queues nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResetForgetsTheOutstandingPreedit()
    {
        var decoder = new ImeCompositionDecoder();
        var reader = new FakeReader();
        reader.Set("a", [Imm32.AttrInput], 1);
        _ = decoder.Handle(Imm32.WmImeComposition, (nint)Composing, reader);
        _ = Drain(decoder);
        decoder.Reset();
        _ = decoder.Handle(Imm32.WmImeComposition, 0, reader);
        _ = decoder.Handle(Imm32.WmImeEndComposition, 0, reader);

        await Assert.That(Drain(decoder).Count).IsEqualTo(0);
    }

    /// <summary>Describes a clause.</summary>
    /// <param name="run">The clause.</param>
    /// <returns>The start, the length and the style.</returns>
    private static string Describe(ImePreeditRun run) => $"{run.Start}+{run.Length}:{run.Style}";

    /// <summary>Takes all queued notifications.</summary>
    /// <param name="decoder">The decoder.</param>
    /// <returns>The notifications in order.</returns>
    private static List<NativeTextInputEvent> Drain(ImeCompositionDecoder decoder)
    {
        List<NativeTextInputEvent> events = [];
        while (decoder.TryDequeue(out var input))
        {
            events.Add(input);
        }

        return events;
    }

    /// <summary>Plays back the strings of an input context.</summary>
    private sealed class FakeReader : IImeContextReader
    {
        /// <summary>Stores the composition string.</summary>
        private string _composition = string.Empty;

        /// <summary>Stores the attributes.</summary>
        private byte[] _attributes = [];

        /// <summary>Stores the cursor.</summary>
        private int _cursor;

        /// <summary>Gets or sets the result string.</summary>
        public string Result { get; set; } = string.Empty;

        /// <summary>Sets the composition information that the next message reads.</summary>
        /// <param name="composition">The composition string.</param>
        /// <param name="attributes">The attribute of each code unit.</param>
        /// <param name="cursor">The cursor position.</param>
        public void Set(string composition, byte[] attributes, int cursor)
        {
            _composition = composition;
            _attributes = attributes;
            _cursor = cursor;
        }

        /// <inheritdoc />
        public string ReadString(uint index) => index == Imm32.GcsResultStr ? Result : _composition;

        /// <inheritdoc />
        public byte[] ReadAttributes() => _attributes;

        /// <inheritdoc />
        public int ReadCursor() => _cursor;
    }
}
