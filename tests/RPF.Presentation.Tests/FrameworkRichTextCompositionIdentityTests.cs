// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that rich composition positions retain their identity until replaced.</summary>
[NotInParallel]
public sealed class FrameworkRichTextCompositionIdentityTests
{
    /// <summary>The method that records a composition range.</summary>
    private const string CaptureMethod = "SetCompositionPositions";

    /// <summary>A collapsed composition retains opposite gravity when text is inserted at the tracked position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertionAtCollapsedRangeSeparatesTheFrozenEndpoints()
    {
        var run = new Run("ab");
        _ = new FlowDocument(new Paragraph(run));
        var position = run.ContentStart.GetPositionAtOffset(1)!;
        var composition = (FrameworkRichTextComposition)Activator.CreateInstance(
            typeof(FrameworkRichTextComposition),
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [InputManager.Current, new Border(), new object()],
            null)!;
        var capture = typeof(FrameworkTextComposition).GetMethod(CaptureMethod, BindingFlags.Instance | BindingFlags.NonPublic)!;
        _ = capture.Invoke(composition, [position, position, string.Empty]);
        var start = composition.CompositionStart!;
        var end = composition.CompositionEnd!;
        position.InsertTextInRun("x");
        await Assert.That(start.GetOffsetToPosition(end)).IsEqualTo(1);
        await Assert.That(composition.CompositionStart).IsSameReferenceAs(start);
        await Assert.That(composition.CompositionEnd).IsSameReferenceAs(end);
        await Assert.That(composition.CompositionLength).IsEqualTo(0);
    }

    /// <summary>Repeated position reads return the frozen position used by the composition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositionsKeepIdentityUntilReplaced()
    {
        var run = new Run("text");
        _ = new FlowDocument(new Paragraph(run));
        var start = run.ContentStart.GetPositionAtOffset(1)!;
        var end = run.ContentEnd;
        var composition = (FrameworkRichTextComposition)Activator.CreateInstance(
            typeof(FrameworkRichTextComposition),
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [InputManager.Current, new Border(), new object()],
            null)!;
        var type = typeof(FrameworkTextComposition);
        _ = type.GetMethod(CaptureMethod, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(composition, [start, end, "ext"]);
        var compositionStart = composition.CompositionStart;
        var compositionEnd = composition.CompositionEnd;
        await Assert.That(compositionStart).IsNotNull();
        await Assert.That(compositionEnd).IsNotNull();
        await Assert.That(ReferenceEquals(compositionStart, composition.CompositionStart)).IsTrue();
        await Assert.That(ReferenceEquals(compositionEnd, composition.CompositionEnd)).IsTrue();
        _ = type.GetMethod("SetResultPositions", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(composition, [start, end, "ext"]);
        var resultStart = composition.ResultStart;
        var resultEnd = composition.ResultEnd;
        await Assert.That(resultStart).IsNotNull();
        await Assert.That(resultEnd).IsNotNull();
        await Assert.That(ReferenceEquals(resultStart, composition.ResultStart)).IsTrue();
        await Assert.That(ReferenceEquals(resultEnd, composition.ResultEnd)).IsTrue();
        await Assert.That(composition.CompositionStart).IsNull();
        await Assert.That(composition.CompositionEnd).IsNull();
    }

    /// <summary>Frozen positions are reused when their gravity matches and replaced otherwise.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositionsReuseFrozenInputsWithMatchingGravity()
    {
        var run = new Run("text");
        _ = new FlowDocument(new Paragraph(run));
        var backwardStart = run.ContentStart.GetPositionAtOffset(1, LogicalDirection.Backward)!;
        var forwardStart = run.ContentStart.GetPositionAtOffset(1, LogicalDirection.Forward)!;
        var forwardEnd = run.ContentEnd.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var backwardEnd = run.ContentEnd.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var composition = (FrameworkRichTextComposition)Activator.CreateInstance(
            typeof(FrameworkRichTextComposition),
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [InputManager.Current, new Border(), new object()],
            null)!;
        var type = typeof(FrameworkTextComposition);
        var setComposition = type.GetMethod(CaptureMethod, BindingFlags.Instance | BindingFlags.NonPublic)!;
        var setResult = type.GetMethod("SetResultPositions", BindingFlags.Instance | BindingFlags.NonPublic)!;

        _ = setComposition.Invoke(composition, [backwardStart, forwardEnd, "ext"]);
        await Assert.That(ReferenceEquals(backwardStart, composition.CompositionStart)).IsTrue();
        await Assert.That(ReferenceEquals(forwardEnd, composition.CompositionEnd)).IsTrue();
        _ = setComposition.Invoke(composition, [forwardStart, backwardEnd, "ext"]);
        await Assert.That(ReferenceEquals(forwardStart, composition.CompositionStart)).IsFalse();
        await Assert.That(ReferenceEquals(backwardEnd, composition.CompositionEnd)).IsFalse();
        await Assert.That(ReferenceEquals(backwardStart, composition.CompositionStart)).IsFalse();
        await Assert.That(ReferenceEquals(forwardEnd, composition.CompositionEnd)).IsFalse();
        await Assert.That(composition.CompositionStart!.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(composition.CompositionEnd!.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(composition.CompositionStart.CompareTo(backwardStart)).IsEqualTo(0);
        await Assert.That(composition.CompositionEnd.CompareTo(forwardEnd)).IsEqualTo(0);
        _ = setResult.Invoke(composition, [backwardStart, forwardEnd, "ext"]);
        await Assert.That(ReferenceEquals(backwardStart, composition.ResultStart)).IsTrue();
        await Assert.That(ReferenceEquals(forwardEnd, composition.ResultEnd)).IsTrue();
        _ = setResult.Invoke(composition, [forwardStart, backwardEnd, "ext"]);
        await Assert.That(ReferenceEquals(forwardStart, composition.ResultStart)).IsFalse();
        await Assert.That(ReferenceEquals(backwardEnd, composition.ResultEnd)).IsFalse();
        await Assert.That(ReferenceEquals(backwardStart, composition.ResultStart)).IsFalse();
        await Assert.That(ReferenceEquals(forwardEnd, composition.ResultEnd)).IsFalse();
        await Assert.That(composition.ResultStart!.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(composition.ResultEnd!.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(composition.ResultStart.CompareTo(backwardStart)).IsEqualTo(0);
        await Assert.That(composition.ResultEnd.CompareTo(forwardEnd)).IsEqualTo(0);
    }
}
