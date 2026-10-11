// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies live anchors and legal caret boundaries.</summary>
public sealed class TextPointerAnchorTests
{
    /// <summary>Verifies replacing all run text collapses interior anchors according to gravity.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task WholeRunTextReplacementCollapsesInteriorAnchorsAccordingToGravity()
    {
        const int interiorOffset = 2;
        Run run = new("abcde");
        FlowDocument document = new(new Paragraph(run));
        var backward = run.ContentStart.GetPositionAtOffset(interiorOffset, LogicalDirection.Backward)!;
        var forward = run.ContentStart.GetPositionAtOffset(interiorOffset, LogicalDirection.Forward)!;

        run.Text = "XYZ";

        await Assert.That(run.Text).IsEqualTo("XYZ");
        await Assert.That(backward.CompareTo(run.ContentStart)).IsEqualTo(0);
        await Assert.That(forward.CompareTo(run.ContentEnd)).IsEqualTo(0);
        await Assert.That(backward.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(forward.LogicalDirection).IsEqualTo(LogicalDirection.Forward);
        await Assert.That(forward.IsInSameDocument(document.ContentEnd)).IsTrue();
    }

    /// <summary>Verifies assigning null run text coerces it to an empty string.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NullRunTextIsCoercedToEmpty()
    {
        Run run = new("abc");
        FlowDocument document = new(new Paragraph(run));

        run.Text = null!;

        await Assert.That(run.Text).IsEqualTo(string.Empty);
        await Assert.That(run.ContentStart.CompareTo(run.ContentEnd)).IsEqualTo(0);
        await Assert.That(run.ContentStart.IsInSameDocument(document.ContentStart)).IsTrue();
    }

    /// <summary>Verifies inserted text separates opposite gravities at the same boundary.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TextInsertionRespectsGravity()
    {
        const int insertionOffset = 1;
        Run run = new("ab");
        FlowDocument document = new(new Paragraph(run));
        var backward = run.ContentStart.GetPositionAtOffset(insertionOffset, LogicalDirection.Backward)!;
        var forward = backward.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        backward.InsertTextInRun("XY");
        await Assert.That(run.ContentStart.GetOffsetToPosition(backward)).IsEqualTo("a".Length);
        await Assert.That(run.ContentStart.GetOffsetToPosition(forward)).IsEqualTo("aXY".Length);
        await Assert.That(backward.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("XYb");
        await Assert.That(forward.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("b");
        await Assert.That(forward.IsInSameDocument(document.ContentEnd)).IsTrue();
    }

    /// <summary>Verifies surviving run anchors shift when a preceding run grows.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PrecedingRunInsertionShiftsSurvivingAnchor()
    {
        const int firstCharacter = 1;
        Run first = new("a");
        Run second = new("bc");
        Paragraph paragraph = new(first);
        paragraph.Inlines.Add(second);
        FlowDocument document = new(paragraph);
        var pointer = second.ContentStart.GetPositionAtOffset(firstCharacter)!;
        var distance = document.ContentStart.GetOffsetToPosition(pointer);
        first.Text = "aXYZ";
        await Assert.That(document.ContentStart.GetOffsetToPosition(pointer)).IsEqualTo(distance + "XYZ".Length);
        await Assert.That(pointer.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("c");
        await Assert.That(pointer.Parent).IsEqualTo(second);
    }

    /// <summary>Verifies removed run anchors collapse at the surviving gap.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemovedRunAnchorsCollapseAtGap()
    {
        const int firstCharacter = 1;
        Run removed = new("abc");
        Run survivor = new("d");
        Paragraph paragraph = new(removed);
        paragraph.Inlines.Add(survivor);
        FlowDocument document = new(paragraph);
        var backward = removed.ContentStart.GetPositionAtOffset(firstCharacter, LogicalDirection.Backward)!;
        var forward = backward.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        _ = paragraph.Inlines.Remove(removed);
        await Assert.That(backward.CompareTo(survivor.ElementStart)).IsEqualTo(0);
        await Assert.That(forward.CompareTo(survivor.ElementStart)).IsEqualTo(0);
        await Assert.That(backward.IsInSameDocument(document.ContentStart)).IsTrue();
    }

    /// <summary>Verifies raw symbol offsets can split UTF-16 pairs while caret positions cannot.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task InsertionNormalizationSkipsSurrogateAndCrLfInteriors()
    {
        const int surrogateInterior = 2;
        const int newlineInterior = 5;
        Run run = new("a😀b\r\nc");
        FlowDocument document = new(new Paragraph(run));
        var surrogate = run.ContentStart.GetPositionAtOffset(surrogateInterior, LogicalDirection.Backward)!;
        var newline = run.ContentStart.GetPositionAtOffset(newlineInterior, LogicalDirection.Backward)!;
        await Assert.That(run.ContentStart.GetOffsetToPosition(surrogate)).IsEqualTo(surrogateInterior);
        await Assert.That(surrogate.IsAtInsertionPosition).IsFalse();
        await Assert.That(newline.IsAtInsertionPosition).IsFalse();
        var previous = surrogate.GetInsertionPosition(LogicalDirection.Backward);
        var next = surrogate.GetInsertionPosition(LogicalDirection.Forward);
        await Assert.That(run.ContentStart.GetOffsetToPosition(previous)).IsEqualTo("a".Length);
        await Assert.That(run.ContentStart.GetOffsetToPosition(next)).IsEqualTo("a😀".Length);
        await Assert.That(next.LogicalDirection).IsEqualTo(LogicalDirection.Backward);
        await Assert.That(previous.GetNextInsertionPosition(LogicalDirection.Forward)!.CompareTo(next)).IsEqualTo(0);
        await Assert.That(newline.GetInsertionPosition(LogicalDirection.Forward).GetTextInRun(LogicalDirection.Forward)).IsEqualTo("c");
        await Assert.That(document.ContentEnd.GetNextInsertionPosition(LogicalDirection.Forward)).IsNull();
    }
}
