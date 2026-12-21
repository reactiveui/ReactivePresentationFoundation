// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies framework composition positions and completion requests.</summary>
[NotInParallel]
public sealed class FrameworkTextCompositionTests
{
    /// <summary>A provider may replace a surrogate pair with one character and then restart at a collapsed range.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RestartAfterCommitUsesTheNewReplacementRange()
    {
        const string replaced = "\U0001F642";
        var run = new Run(replaced);
        _ = new FlowDocument(new Paragraph(run));
        var composition = Create();
        var start = run.ContentStart;
        var end = run.ContentEnd;
        SetPositions(composition, "SetResultPositions", start, end, "a");
        await Assert.That(composition.ResultLength).IsEqualTo(replaced.Length);
        await Assert.That(composition.ResultOffset).IsEqualTo(start.DocumentStart.GetOffsetToPosition(start));

        SetPositions(composition, "SetCompositionPositions", end, end, "b");
        await Assert.That(composition.ResultLength).IsEqualTo(-1);
        await Assert.That(composition.ResultOffset).IsEqualTo(-1);
        await Assert.That(composition.CompositionLength).IsEqualTo(0);
        await Assert.That(composition.CompositionOffset).IsEqualTo(end.DocumentStart.GetOffsetToPosition(end));
        await Assert.That(composition.Text).IsEmpty();
        await Assert.That(composition.CompositionText).IsEqualTo("b");
    }

    /// <summary>Positions switch from composing to committed text and retain cached integer values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositionsTrackDocumentWhileOffsetsRemainCached()
    {
        const int endOffset = 3;
        const int expectedLength = 2;
        const string insertedText = "extra";
        var run = new Run("abcd");
        _ = new FlowDocument(new Paragraph(run));
        var composition = Create();
        var start = run.ContentStart.GetPositionAtOffset(1)!;
        var end = run.ContentStart.GetPositionAtOffset(endOffset)!;
        SetPositions(composition, "SetCompositionPositions", start, end, "bc");
        await Assert.That(composition.CompositionOffset).IsEqualTo(start.DocumentStart.GetOffsetToPosition(start));
        await Assert.That(composition.CompositionLength).IsEqualTo(expectedLength);
        await Assert.That(composition.ResultOffset).IsEqualTo(-1);
        await Assert.That(composition.ResultLength).IsEqualTo(-1);
        await Assert.That(composition.CompositionText).IsEqualTo("bc");
        await Assert.That(composition.Text).IsEqualTo(string.Empty);
        await Assert.That(composition.CompositionStart!.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(composition.CompositionEnd!.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        var cachedOffset = composition.CompositionOffset;
        run.ContentStart.InsertTextInRun(insertedText);
        await Assert.That(composition.CompositionOffset).IsEqualTo(cachedOffset);
        await Assert.That(composition.CompositionStart.DocumentStart.GetOffsetToPosition(composition.CompositionStart)).IsEqualTo(cachedOffset + insertedText.Length);
        SetPositions(composition, "SetResultPositions", start, end, "bc");
        await Assert.That(composition.CompositionOffset).IsEqualTo(-1);
        await Assert.That(composition.CompositionLength).IsEqualTo(-1);
        await Assert.That(composition.CompositionStart).IsNull();
        await Assert.That(composition.CompositionEnd).IsNull();
        await Assert.That(composition.ResultLength).IsEqualTo(expectedLength);
        await Assert.That(composition.Text).IsEqualTo("bc");
        await Assert.That(composition.CompositionText).IsEqualTo(string.Empty);
        await Assert.That(composition.ResultStart!.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(composition.ResultEnd!.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
    }

    /// <summary>Completion requests defer delivery to the composition provider.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompleteDefersTextInput()
    {
        var composition = Create();
        await Assert.That(composition.ResultOffset).IsEqualTo(-1);
        await Assert.That(composition.CompositionOffset).IsEqualTo(-1);
        await Assert.That(composition.ResultStart).IsNull();
        await Assert.That(composition.ResultEnd).IsNull();
        await Assert.That(typeof(FrameworkTextComposition).GetConstructors().Length).IsEqualTo(0);
        composition.Complete();
        composition.Complete();
        var pending = typeof(FrameworkTextComposition).GetProperty("PendingComplete", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await Assert.That((bool)pending.GetValue(composition)!).IsTrue();
    }

    /// <summary>Creates a rich text composition through its nonpublic constructor.</summary>
    /// <returns>The new composition.</returns>
    private static FrameworkRichTextComposition Create() =>
        (FrameworkRichTextComposition)Activator.CreateInstance(
            typeof(FrameworkRichTextComposition),
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [InputManager.Current, new Border(), new object()],
            null)!;

    /// <summary>Sets the composition or result positions through the named nonpublic method.</summary>
    /// <param name="composition">The composition to update.</param>
    /// <param name="method">The name of the position-setting method.</param>
    /// <param name="start">The start position.</param>
    /// <param name="end">The end position.</param>
    /// <param name="text">The corresponding text.</param>
    private static void SetPositions(FrameworkTextComposition composition, string method, TextPointer start, TextPointer end, string text) =>
        typeof(FrameworkTextComposition).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(composition, [start, end, text]);
}
