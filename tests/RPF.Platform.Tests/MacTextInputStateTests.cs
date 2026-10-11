// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Verifies that the calls of the <c>NSTextInputClient</c> of a macOS window turn into input method notifications and answers, without AppKit.</summary>
public sealed class MacTextInputStateTests
{
    /// <summary>The marked text of the checks.</summary>
    private const string Marked = "にほん";

    /// <summary>The length of the marked text.</summary>
    private const int MarkedLength = 3;

    /// <summary>The text around the caret of the checks.</summary>
    private const string Surrounding = "abcdef";

    /// <summary>The caret of the checks.</summary>
    private const int Cursor = 3;

    /// <summary>The number of clauses of the marked text, and the length of its selection.</summary>
    private const int TwoClauses = 2;

    /// <summary>The <c>NSUnderlineStyleThick</c> value.</summary>
    private const int ThickUnderline = 2;

    /// <summary>The number of notifications of the ignored replacement ranges: two commits, a preedit and a commit.</summary>
    private const int IgnoredEvents = 4;

    /// <summary>Marking text queues a preedit with the selection as caret and the clauses, and the state answers the marked and selected ranges.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkedTextQueuesAPreeditAndAnswersRanges()
    {
        var unmarkedIndex = new MacTextInputState().CharacterIndexAt();
        var state = new MacTextInputState();
        state.SetSurroundingText(Surrounding, Cursor, Cursor);
        state.SetMarkedText(Marked, 1, TwoClauses, MacTextInputState.NotFound, 0, [new(0, 1, ImePreeditStyle.Input), new(1, TwoClauses, ImePreeditStyle.TargetConverted)]);
        _ = state.TryDequeue(out var input);

        await Assert.That(input.Kind).IsEqualTo(NativeTextInputEventKind.Preedit);
        await Assert.That(input.Text).IsEqualTo(Marked);
        await Assert.That(input.Caret).IsEqualTo(1);
        await Assert.That(input.Runs!.Count).IsEqualTo(TwoClauses);
        await Assert.That(state.HasMarkedText).IsTrue();
        await Assert.That(state.MarkedRange).IsEqualTo((Cursor, MarkedLength));
        await Assert.That(state.SelectedRange).IsEqualTo((Cursor + 1, TwoClauses));
        await Assert.That(state.Activity).IsEqualTo(1);
        await Assert.That(state.CharacterIndexAt()).IsEqualTo((long)Cursor);
        await Assert.That(unmarkedIndex).IsEqualTo(MacTextInputState.NotFound);
    }

    /// <summary>Inserting text while text is marked queues a commit and ends the marking.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertTextCommitsAndEndsTheMarking()
    {
        var state = new MacTextInputState();
        state.SetMarkedText(Marked, MarkedLength, 0, MacTextInputState.NotFound, 0, null);
        state.InsertText("日本", MacTextInputState.NotFound, 0);
        _ = state.TryDequeue(out _);
        _ = state.TryDequeue(out var commit);

        await Assert.That(commit.Kind).IsEqualTo(NativeTextInputEventKind.Commit);
        await Assert.That(commit.Text).IsEqualTo("日本");
        await Assert.That(state.HasMarkedText).IsFalse();
        await Assert.That(state.MarkedRange.Location).IsEqualTo(MacTextInputState.NotFound);
    }

    /// <summary>Unmarking accepts the marked text as final text, and unmarking without marked text does nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnmarkTextCommitsTheMarkedText()
    {
        var state = new MacTextInputState();
        state.UnmarkText();
        var nothing = state.TryDequeue(out _);
        state.SetMarkedText(Marked, MarkedLength, 0, MacTextInputState.NotFound, 0, null);
        _ = state.TryDequeue(out _);
        state.UnmarkText();
        _ = state.TryDequeue(out var commit);

        await Assert.That(nothing).IsFalse();
        await Assert.That(commit.Kind).IsEqualTo(NativeTextInputEventKind.Commit);
        await Assert.That(commit.Text).IsEqualTo(Marked);
        await Assert.That(state.HasMarkedText).IsFalse();
    }

    /// <summary>Marking or inserting an empty string ends the marked text with an empty preedit, and does nothing without marked text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyTextEndsTheMarkedText()
    {
        var state = new MacTextInputState();
        state.SetMarkedText(string.Empty, 0, 0, MacTextInputState.NotFound, 0, null);
        var nothing = state.TryDequeue(out _);
        state.SetMarkedText(Marked, MarkedLength, 0, MacTextInputState.NotFound, 0, null);
        _ = state.TryDequeue(out _);
        state.InsertText(string.Empty, MacTextInputState.NotFound, 0);
        _ = state.TryDequeue(out var cancel);

        await Assert.That(nothing).IsFalse();
        await Assert.That(cancel.Kind).IsEqualTo(NativeTextInputEventKind.Preedit);
        await Assert.That(cancel.Text).IsEmpty();
        await Assert.That(state.HasMarkedText).IsFalse();
    }

    /// <summary>A replacement range that covers the caret becomes a deletion around the caret before the commit, as the accent menu of a held key needs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementRangeBecomesADeletion()
    {
        var state = new MacTextInputState();
        state.SetSurroundingText(Surrounding, Cursor, Cursor);
        state.InsertText("é", Cursor - 1, 1 + 1);
        _ = state.TryDequeue(out var delete);
        _ = state.TryDequeue(out var commit);

        await Assert.That(delete.Kind).IsEqualTo(NativeTextInputEventKind.DeleteSurroundingText);
        await Assert.That(delete.DeleteBefore).IsEqualTo(1);
        await Assert.That(delete.DeleteAfter).IsEqualTo(1);
        await Assert.That(commit.Text).IsEqualTo("é");
    }

    /// <summary>Selecting an input source that is not ASCII capable reports the input method as open, and an ASCII capable one as closed, without touching the other modes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputSourceSelectionReportsTheOpenStatus()
    {
        var state = new MacTextInputState();
        state.QueueInputSourceSelected(false);
        state.QueueInputSourceSelected(true);
        _ = state.TryDequeue(out var open);
        _ = state.TryDequeue(out var closed);

        await Assert.That(open.Kind).IsEqualTo(NativeTextInputEventKind.ModeChanged);
        await Assert.That(open.Open).IsEqualTo(1);
        await Assert.That(open.Conversion).IsEqualTo(NativeTextInputMode.Unchanged);
        await Assert.That(open.Sentence).IsEqualTo(NativeTextInputMode.Unchanged);
        await Assert.That(closed.Open).IsEqualTo(0);
    }

    /// <summary>A replacement range that does not touch the caret, lies outside the text or comes while text is marked queues no deletion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnusableReplacementRangesAreIgnored()
    {
        var state = new MacTextInputState();
        state.SetSurroundingText(Surrounding, Cursor, Cursor);
        state.InsertText("x", 0, 1);
        state.InsertText("y", Cursor, Surrounding.Length);
        state.SetMarkedText("z", 1, 0, 1, 1, null);
        state.InsertText("w", 1, 1);
        var kinds = new List<NativeTextInputEventKind>();
        while (state.TryDequeue(out var input))
        {
            kinds.Add(input.Kind);
        }

        await Assert.That(kinds.Contains(NativeTextInputEventKind.DeleteSurroundingText)).IsFalse();
        await Assert.That(kinds.Count).IsEqualTo(IgnoredEvents);
    }

    /// <summary>Discarding the marked text queues nothing, so a later unmark has nothing to commit, and disabling the input method or a password purpose discards it too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DiscardAndDisableDropTheMarkedTextSilently()
    {
        var state = new MacTextInputState();
        state.SetEnabled(true, TextInputPurpose.Normal);
        state.SetMarkedText(Marked, MarkedLength, 0, MacTextInputState.NotFound, 0, null);
        _ = state.TryDequeue(out _);
        state.Discard();
        state.UnmarkText();
        var afterDiscard = state.TryDequeue(out _);
        state.SetMarkedText(Marked, MarkedLength, 0, MacTextInputState.NotFound, 0, null);
        _ = state.TryDequeue(out _);
        state.SetEnabled(true, TextInputPurpose.Password);

        await Assert.That(afterDiscard).IsFalse();
        await Assert.That(state.IsEnabled).IsFalse();
        await Assert.That(state.HasMarkedText).IsFalse();
        await Assert.That(state.TryDequeue(out _)).IsFalse();
    }

    /// <summary>The thick underline marks the clause being converted and every other underline is text being input.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnderlineStylesMapToClauseStyles()
    {
        await Assert.That(MacTextInputState.StyleOf(0)).IsEqualTo(ImePreeditStyle.Input);
        await Assert.That(MacTextInputState.StyleOf(1)).IsEqualTo(ImePreeditStyle.Input);
        await Assert.That(MacTextInputState.StyleOf(ThickUnderline)).IsEqualTo(ImePreeditStyle.TargetConverted);
        await Assert.That(MacTextInputState.StyleOf(0x0102)).IsEqualTo(ImePreeditStyle.TargetConverted);
    }

    /// <summary>The outcome of a key event follows what the input method called: marking is a composition, inserting without marking is text, commands are keys and silence is not handled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyOutcomeFollowsTheClientCalls()
    {
        var state = new MacTextInputState();
        var activity = state.Activity;
        var commands = state.Commands;
        var silent = state.Classify(activity, commands, hadMarkedText: false);
        state.NoteCommand();
        var command = state.Classify(activity, commands, hadMarkedText: false);
        state.InsertText("a", MacTextInputState.NotFound, 0);
        var inserted = state.Classify(activity, commands, hadMarkedText: false);
        var activityAfterInsert = state.Activity;
        state.SetMarkedText("b", 1, 0, MacTextInputState.NotFound, 0, null);
        var composing = state.Classify(activityAfterInsert, commands, hadMarkedText: false);
        state.InsertText("b", MacTextInputState.NotFound, 0);
        var finished = state.Classify(activityAfterInsert + 1, commands, hadMarkedText: true);

        await Assert.That(silent).IsEqualTo(MacKeyOutcome.NotHandled);
        await Assert.That(command).IsEqualTo(MacKeyOutcome.Command);
        await Assert.That(inserted).IsEqualTo(MacKeyOutcome.Inserted);
        await Assert.That(composing).IsEqualTo(MacKeyOutcome.Composing);
        await Assert.That(finished).IsEqualTo(MacKeyOutcome.Composing);
    }

    /// <summary>The substring of a range is clipped to the surrounding text and a range outside it has no text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubstringIsClippedToTheSurroundingText()
    {
        var state = new MacTextInputState();
        state.SetSurroundingText(Surrounding, Cursor, Cursor);
        var inside = state.Substring(1, Cursor, out var insideStart, out var insideLength);
        var clipped = state.Substring(Cursor, Surrounding.Length, out var clippedStart, out var clippedLength);
        var outside = state.Substring(Surrounding.Length + 1, 1, out var outsideStart, out _);

        await Assert.That(inside).IsEqualTo("bcd");
        await Assert.That(insideStart).IsEqualTo(1L);
        await Assert.That(insideLength).IsEqualTo((long)Cursor);
        await Assert.That(clipped).IsEqualTo("def");
        await Assert.That(clippedStart).IsEqualTo((long)Cursor);
        await Assert.That(clippedLength).IsEqualTo((long)Cursor);
        await Assert.That(outside).IsNull();
        await Assert.That(outsideStart).IsEqualTo(MacTextInputState.NotFound);
    }
}
