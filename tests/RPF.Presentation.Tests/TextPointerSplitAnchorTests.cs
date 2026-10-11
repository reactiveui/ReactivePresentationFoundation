// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies character identity and gravity across supported run splits.</summary>
public sealed class TextPointerSplitAnchorTests
{
    /// <summary>Retains a pointer in the trailing run after inserting a line break.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineBreakRetainsTrailingCharacterAnchor()
    {
        Run run = new("abcd");
        FlowDocument document = new(new Paragraph(run));
        var split = run.ContentStart.GetPositionAtOffset("ab".Length)!;
        var trailing = run.ContentStart.GetPositionAtOffset("abc".Length)!;
        var backward = split.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var forward = split.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        _ = split.InsertLineBreak();
        await Assert.That(trailing.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("d");
        await Assert.That(backward.GetTextInRun(LogicalDirection.Backward)).IsEqualTo("ab");
        await Assert.That(forward.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("cd");
        await Assert.That(backward.CompareTo(forward)).IsLessThan(0);
        await Assert.That(trailing.IsInSameDocument(document.ContentEnd)).IsTrue();
    }

    /// <summary>Retains trailing text through nested span and paragraph splits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphBreakRetainsNestedTrailingAnchor()
    {
        Run run = new("abcd");
        FlowDocument document = new(new Paragraph(new Bold(run)));
        var split = run.ContentStart.GetPositionAtOffset("ab".Length)!;
        var trailing = run.ContentStart.GetPositionAtOffset("abc".Length)!;
        var start = split.InsertParagraphBreak();
        await Assert.That(document.Blocks.Count).IsEqualTo("ab".Length);
        await Assert.That(trailing.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("d");
        await Assert.That(trailing.Paragraph).IsEqualTo(start.Paragraph);
        await Assert.That(new TextRange(start, trailing).Text).IsEqualTo("c");
    }
}
