// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows;

namespace RPF.Platform.Tests;

/// <summary>Verifies the rules of the mirror of the document that the Text Services Framework text store answers from, and the mapping of display attributes.</summary>
public sealed class WindowsImeTsfTextStoreModelTests
{
    /// <summary>The text of the document.</summary>
    private const string Surrounding = "abc";

    /// <summary>The caret behind the text.</summary>
    private const int End = 3;

    /// <summary>A clause length of two characters.</summary>
    private const int TwoCharacters = 2;

    /// <summary>The size of the buffer that reads text.</summary>
    private const int BufferSize = 8;

    /// <summary>Composing text queues a preedit with the caret behind the typed text, and ending the composition commits the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositionBecomesPreeditAndCommit()
    {
        var events = new List<NativeTextInputEvent>();
        var model = new TsfTextStoreModel(events.Add);
        _ = model.Synchronize(Surrounding, End, End);
        model.Acquire(TsfConstants.LockReadWrite);
        var started = model.StartComposition(End, End);
        var result = model.SetText(End, End, "k", out var newEnd, out _);
        model.Release();
        model.Acquire(TsfConstants.LockReadWrite);
        _ = model.SetText(End, End + 1, "か", out _, out _);
        model.EndComposition();
        model.Release();

        await Assert.That(started).IsTrue();
        await Assert.That(result).IsEqualTo(0);
        await Assert.That(newEnd).IsEqualTo(End + 1);
        await Assert.That(events.Count).IsEqualTo(TwoCharacters);
        await Assert.That(events[0].Kind).IsEqualTo(NativeTextInputEventKind.Preedit);
        await Assert.That(events[0].Text).IsEqualTo("k");
        await Assert.That(events[0].Caret).IsEqualTo(1);
        await Assert.That(events[1].Kind).IsEqualTo(NativeTextInputEventKind.Commit);
        await Assert.That(events[1].Text).IsEqualTo("か");
        await Assert.That(model.IsComposing).IsFalse();
    }

    /// <summary>A composition that ends with an empty range cancels the preedit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyCompositionEndsAsEmptyPreedit()
    {
        var events = new List<NativeTextInputEvent>();
        var model = new TsfTextStoreModel(events.Add);
        _ = model.Synchronize(Surrounding, End, End);
        model.Acquire(TsfConstants.LockReadWrite);
        _ = model.StartComposition(End, End);
        model.EndComposition();
        model.Release();

        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].Kind).IsEqualTo(NativeTextInputEventKind.Preedit);
        await Assert.That(events[0].Text).IsEqualTo(string.Empty);
    }

    /// <summary>The clauses that the reader gives travel with the preedit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreeditCarriesTheClausesOfTheReader()
    {
        var events = new List<NativeTextInputEvent>();
        var model = new TsfTextStoreModel(events.Add)
        {
            RunsReader = static (_, _) => [new(0, TwoCharacters, ImePreeditStyle.TargetConverted)],
        };
        _ = model.Synchronize(string.Empty, 0, 0);
        model.Acquire(TsfConstants.LockReadWrite);
        _ = model.StartComposition(0, 0);
        _ = model.SetText(0, 0, "漢字", out _, out _);
        model.Release();

        await Assert.That(events[0].Runs![0].Style).IsEqualTo(ImePreeditStyle.TargetConverted);
        await Assert.That(events[0].Runs![0].Length).IsEqualTo(TwoCharacters);
    }

    /// <summary>Text inserted at the selection outside a composition is committed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertAtSelectionCommitsText()
    {
        var events = new List<NativeTextInputEvent>();
        var model = new TsfTextStoreModel(events.Add);
        _ = model.Synchronize(Surrounding, End, End);
        model.Acquire(TsfConstants.LockReadWrite);
        var result = model.InsertTextAtSelection("x", false, out var start, out var end, out _);
        model.Release();

        await Assert.That(result).IsEqualTo(0);
        await Assert.That(start).IsEqualTo(End);
        await Assert.That(end).IsEqualTo(End + 1);
        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].Kind).IsEqualTo(NativeTextInputEventKind.Commit);
        await Assert.That(events[0].Text).IsEqualTo("x");
        await Assert.That(model.Text).IsEqualTo("abcx");
    }

    /// <summary>A replacement that ends at the caret becomes a deletion before the caret and a commit, as a reconversion result needs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementBeforeTheCaretBecomesDeletionAndCommit()
    {
        var events = new List<NativeTextInputEvent>();
        var model = new TsfTextStoreModel(events.Add);
        _ = model.Synchronize(Surrounding, End, End);
        model.Acquire(TsfConstants.LockReadWrite);
        _ = model.SetText(End - 1, End, "X", out _, out _);
        model.Release();

        await Assert.That(events.Count).IsEqualTo(TwoCharacters);
        await Assert.That(events[0].Kind).IsEqualTo(NativeTextInputEventKind.DeleteSurroundingText);
        await Assert.That(events[0].DeleteBefore).IsEqualTo(1);
        await Assert.That(events[0].DeleteAfter).IsEqualTo(0);
        await Assert.That(events[1].Text).IsEqualTo("X");
    }

    /// <summary>Reading and writing need the matching lock, and a read only document refuses writes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocksAndReadOnlyAreChecked()
    {
        var model = new TsfTextStoreModel(static _ => { });
        _ = model.Synchronize(Surrounding, End, End);
        Span<char> buffer = stackalloc char[BufferSize];
        var unlocked = model.GetText(0, End, buffer, out _, out _);
        model.Acquire(TsfConstants.LockRead);
        var readOnlyLock = model.SetText(0, 0, "x", out _, out _);
        var read = model.GetText(0, -1, buffer, out var copied, out var next);
        var outside = model.GetText(0, BufferSize, buffer, out _, out _);
        model.Release();
        model.IsReadOnly = true;
        model.Acquire(TsfConstants.LockReadWrite);
        var refused = model.SetText(0, 0, "x", out _, out _);
        model.Release();

        await Assert.That(unlocked).IsEqualTo(TsfConstants.NoLock);
        await Assert.That(readOnlyLock).IsEqualTo(TsfConstants.NoLock);
        await Assert.That(read).IsEqualTo(0);
        await Assert.That(copied).IsEqualTo(End);
        await Assert.That(next).IsEqualTo(End);
        await Assert.That(outside).IsEqualTo(TsfConstants.InvalidPosition);
        await Assert.That(refused).IsEqualTo(TsfConstants.ReadOnly);
        await Assert.That(model.DynamicStatus).IsEqualTo(TsfConstants.StatusReadOnly);
    }

    /// <summary>A report of the control changes the mirror, except while a composition is in progress.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SynchronizeIsIgnoredWhileComposing()
    {
        var model = new TsfTextStoreModel(static _ => { });
        var changed = model.Synchronize(Surrounding, 1, End);
        var same = model.Synchronize(Surrounding, 1, End);
        model.Acquire(TsfConstants.LockReadWrite);
        _ = model.StartComposition(0, 1);
        model.Release();
        var composing = model.Synchronize("zz", 0, 0);

        await Assert.That(changed).IsTrue();
        await Assert.That(same).IsFalse();
        await Assert.That(composing).IsFalse();
        await Assert.That(model.Text).IsEqualTo(Surrounding);
        await Assert.That(model.SelectionStart).IsEqualTo(1);
        await Assert.That(model.SelectionEnd).IsEqualTo(End);
    }

    /// <summary>The display attribute maps to the clause styles that the adorner draws: bold solid is the target, solid is the unconverted target, dots are input, none is fixed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayAttributesMapToClauseStyles()
    {
        var bold = new TsfDisplayAttribute { LineStyle = TsfConstants.LineSolid, BoldLine = 1 };
        var solid = new TsfDisplayAttribute { LineStyle = TsfConstants.LineSolid };
        var dot = new TsfDisplayAttribute { LineStyle = TsfConstants.LineDot };
        var squiggle = new TsfDisplayAttribute { LineStyle = TsfConstants.LineSquiggle };
        var none = new TsfDisplayAttribute { LineStyle = TsfConstants.LineNone };

        await Assert.That(bold.ToStyle()).IsEqualTo(ImePreeditStyle.TargetConverted);
        await Assert.That(solid.ToStyle()).IsEqualTo(ImePreeditStyle.TargetNotConverted);
        await Assert.That(dot.ToStyle()).IsEqualTo(ImePreeditStyle.Input);
        await Assert.That(squiggle.ToStyle()).IsEqualTo(ImePreeditStyle.Squiggle);
        await Assert.That(none.ToStyle()).IsEqualTo(ImePreeditStyle.FixedConverted);
    }

    /// <summary>Only Windows can resolve a system color index. Unspecified colors always follow the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayAttributesResolveSystemLineColorsOnWindows()
    {
        const int WindowText = 8;
        const uint Alpha = 0xFF000000;
        var attr = new TsfDisplayAttribute { LineStyle = TsfConstants.LineSolid, LineColor = WindowText };
        await Assert.That(attr.ToRun(0, 1).UnderlineArgb).IsNull();
        attr.LineColorType = 1;
        uint? expected = OperatingSystem.IsWindows() ? Alpha : null;
        await Assert.That(attr.ToRun(0, 1).UnderlineArgb & Alpha).IsEqualTo(expected);
    }

    /// <summary>Win32 colors, weight and dash patterns survive coalescing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayAttributesPreserveColorAndWeight()
    {
        const int ColorReference = 2;
        const int Red = 0xFF;
        const int Blue = 0xFF0000;
        const uint RedArgb = 0xFFFF0000;
        const uint BlueArgb = 0xFF0000FF;
        var attr = new TsfDisplayAttribute { LineStyle = TsfConstants.LineDash, LineColorType = ColorReference, LineColor = Red };
        List<ImePreeditRun> runs = [];
        TsfDisplayAttribute.AddRun(runs, attr.ToRun(0, 1));
        TsfDisplayAttribute.AddRun(runs, attr.ToRun(1, 1));
        attr.LineColor = Blue;
        TsfDisplayAttribute.AddRun(runs, attr.ToRun(TwoCharacters, 1));
        attr.BoldLine = 1;
        TsfDisplayAttribute.AddRun(runs, attr.ToRun(TwoCharacters + 1, 1));
        await Assert.That(runs.Count).IsEqualTo(TwoCharacters + 1);
        await Assert.That(runs[0].Style).IsEqualTo(ImePreeditStyle.Dashed);
        await Assert.That(runs[0].Length).IsEqualTo(TwoCharacters);
        await Assert.That(runs[0].UnderlineArgb).IsEqualTo(RedArgb);
        await Assert.That(runs[1].UnderlineArgb).IsEqualTo(BlueArgb);
        await Assert.That(runs[1].BoldUnderline).IsFalse();
        await Assert.That(runs[TwoCharacters].BoldUnderline).IsTrue();
    }

    /// <summary>Adjacent clauses with one style join, and empty clauses are dropped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdjacentClausesOfOneStyleJoin()
    {
        List<ImePreeditRun> runs = [];
        TsfDisplayAttribute.AddRun(runs, 0, 1, ImePreeditStyle.Input);
        TsfDisplayAttribute.AddRun(runs, 1, 1, ImePreeditStyle.Input);
        TsfDisplayAttribute.AddRun(runs, TwoCharacters, 0, ImePreeditStyle.TargetConverted);
        TsfDisplayAttribute.AddRun(runs, TwoCharacters, 1, ImePreeditStyle.TargetConverted);

        await Assert.That(runs.Count).IsEqualTo(TwoCharacters);
        await Assert.That(runs[0].Length).IsEqualTo(TwoCharacters);
        await Assert.That(runs[1].Start).IsEqualTo(TwoCharacters);
    }
}
