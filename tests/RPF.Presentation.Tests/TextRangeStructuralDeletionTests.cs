// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks native structural effects of assigning an empty string to a text range.</summary>
public sealed class TextRangeStructuralDeletionTests
{
    /// <summary>Deleting a paragraph containing empty runs preserves its original structure.</summary>
    /// <param name="runCount">The number of empty runs in the paragraph.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    public async Task EmptyParagraphReplacementPreservesRunsAndNativeEndpoint(int runCount)
    {
        var result = await OnSta(() => CaptureEmptyParagraphDeletion(runCount));
        await Assert.That(result.documentText).IsEqualTo("\r\n");
        await Assert.That(result.rangeText).IsEqualTo(string.Empty);
        await Assert.That(result.changes).IsEqualTo(0);
        await Assert.That(result.runsPreserved).IsTrue();
        const int ExpectedOffset = 2;
        await Assert.That(result.offset).IsEqualTo(ExpectedOffset);
        await Assert.That(result.endpointInFirstRun).IsTrue();
        await Assert.That(result.collapsedBackward).IsTrue();
    }

    /// <summary>Deletion preserves the native owners, surviving inline identities and collapsed endpoint.</summary>
    /// <param name="selection">The selected range within the nested paragraph.</param>
    /// <param name="expectedDocument">The resulting document text.</param>
    /// <param name="expectedOffset">The resulting endpoint offset from the document start.</param>
    /// <param name="expectedChanges">The number of change events.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("full", "prior\r\n\r\nafter\r\nother\r\n", 13, 1)]
    [Arguments("collapsed-forward", "prior\r\nabCDEFgh\r\nafter\r\nother\r\n", 20, 0)]
    [Arguments("collapsed-backward", "prior\r\nabCDEFgh\r\nafter\r\nother\r\n", 20, 0)]
    public async Task EmptyReplacementMatchesNativeStructure(string selection, string expectedDocument, int expectedOffset, int expectedChanges)
    {
        var result = await OnSta(() => CaptureDeletion(selection));
        await Assert.That(result.documentText).IsEqualTo(expectedDocument);
        await Assert.That(result.rangeText).IsEqualTo(string.Empty);
        await Assert.That(result.offset).IsEqualTo(expectedOffset);
        await Assert.That(result.changes).IsEqualTo(expectedChanges);
        await Assert.That(result.collapsedEndpoint).IsTrue();
        await Assert.That(result.ownerFailures).IsEqualTo(string.Empty);
        await Assert.That(result.inlineStructure).IsTrue();
        await Assert.That(result.endpointOwner).IsTrue();
    }

    /// <summary>Captures a full selection of a paragraph containing empty runs.</summary>
    /// <param name="runCount">The number of empty runs to create.</param>
    /// <returns>The resulting text, structure, events, and endpoint state.</returns>
    private static (string documentText, string rangeText, int changes, bool runsPreserved, int offset, bool endpointInFirstRun, bool collapsedBackward)
        CaptureEmptyParagraphDeletion(int runCount)
    {
        var first = new Run(string.Empty);
        var second = new Run(string.Empty);
        var paragraph = new Paragraph(first);
        if (runCount > 1)
        {
            paragraph.Inlines.Add(second);
        }

        var document = new FlowDocument(paragraph);
        var range = new TextRange(paragraph.ContentStart, paragraph.ContentEnd);
        int changes = 0;
        range.Changed += (_, _) => changes++;
        range.Text = string.Empty;
        bool runsPreserved = AllTrue(
        [
            ReferenceEquals(document.Blocks.FirstBlock, paragraph), ReferenceEquals(paragraph.Parent, document),
            ReferenceEquals(paragraph.Inlines.FirstInline, first), ReferenceEquals(first.Parent, paragraph),
            first.Text.Length == 0, runCount == 1 ? ReferenceEquals(paragraph.Inlines.LastInline, first) : AllTrue(
            [
                ReferenceEquals(first.NextInline, second), ReferenceEquals(paragraph.Inlines.LastInline, second),
                ReferenceEquals(second.Parent, paragraph), second.Text.Length == 0,
            ]),
        ]);
        bool endpointInFirstRun = ReferenceEquals(range.Start.Parent, first) && ReferenceEquals(range.End.Parent, first);
        bool collapsedBackward = range.Start.CompareTo(range.End) == 0
            && range.Start.LogicalDirection == LogicalDirection.Backward
            && range.End.LogicalDirection == LogicalDirection.Backward;
        return (new TextRange(document.ContentStart, document.ContentEnd).Text, range.Text, changes, runsPreserved,
            document.ContentStart.GetOffsetToPosition(range.Start), endpointInFirstRun, collapsedBackward);
    }

    /// <summary>Runs one deletion and captures its observable tree and pointer state.</summary>
    /// <param name="selection">The selected range within the paragraph.</param>
    /// <returns>The observed text and structural checks.</returns>
    private static (string documentText, string rangeText, int offset, int changes, bool collapsedEndpoint, string ownerFailures, bool inlineStructure, bool endpointOwner)
        CaptureDeletion(string selection)
    {
        var first = new Run("ab") { Foreground = Brushes.Red };
        var middle = new Run("CDEF") { FontWeight = FontWeights.Bold };
        var span = new Span(middle) { FontStyle = FontStyles.Italic };
        var last = new Run("gh") { Foreground = Brushes.Blue };
        var target = new Paragraph(first);
        target.Inlines.Add(span);
        target.Inlines.Add(last);
        var prior = new Paragraph(new Run("prior"));
        var after = new Paragraph(new Run("after"));
        var inner = new Section(prior);
        inner.Blocks.Add(target);
        inner.Blocks.Add(after);
        var other = new Section(new Paragraph(new Run("other")));
        var outer = new Section(inner);
        outer.Blocks.Add(other);
        var document = new FlowDocument(outer);
        const int CollapsedOffset = 2;
        var start = selection switch
        {
            "full" => target.ContentStart,
            "collapsed-backward" => middle.ContentStart.GetPositionAtOffset(CollapsedOffset, LogicalDirection.Backward)!,
            _ => middle.ContentStart.GetPositionAtOffset(CollapsedOffset, LogicalDirection.Forward)!,
        };
        var end = selection == "full" ? target.ContentEnd : start;
        var range = new TextRange(start, end);
        int changes = 0;
        range.Changed += (_, _) => changes++;
        range.Text = string.Empty;
        string ownerFailures = CheckOwners(document, outer, inner, prior, target, after, other);
        bool inlineStructure = CheckInlineStructure(selection, target, first, span, middle, last);
        var endpointRun = selection == "full" ? last : middle;
        bool endpointOwner = ReferenceEquals(range.Start.Parent, endpointRun) && ReferenceEquals(range.End.Parent, endpointRun);
        var expectedDirection = selection == "collapsed-forward" ? LogicalDirection.Forward : LogicalDirection.Backward;
        bool collapsedEndpoint = range.Start.CompareTo(range.End) == 0
            && range.Start.LogicalDirection == expectedDirection
            && range.End.LogicalDirection == expectedDirection;
        string documentText = new TextRange(document.ContentStart, document.ContentEnd).Text;
        return (documentText, range.Text, document.ContentStart.GetOffsetToPosition(range.Start), changes, collapsedEndpoint, ownerFailures, inlineStructure, endpointOwner);
    }

    /// <summary>Checks the nested block owners and unaffected siblings.</summary>
    /// <param name="document">The document.</param>
    /// <param name="outer">The outer section.</param>
    /// <param name="inner">The inner section.</param>
    /// <param name="prior">The preceding paragraph.</param>
    /// <param name="target">The edited paragraph.</param>
    /// <param name="after">The following paragraph.</param>
    /// <param name="other">The other section.</param>
    /// <returns>The names of block relationships that differ from native WPF.</returns>
    private static string CheckOwners(FlowDocument document, Section outer, Section inner, Paragraph prior, Paragraph target, Paragraph after, Section other) =>
        FailedChecks(
        [
            ("document first block is outer", ReferenceEquals(document.Blocks.FirstBlock, outer)),
            ("outer parent is document", ReferenceEquals(outer.Parent, document)),
            ("outer first block is inner", ReferenceEquals(outer.Blocks.FirstBlock, inner)),
            ("inner parent is outer", ReferenceEquals(inner.Parent, outer)),
            ("inner first block is prior", ReferenceEquals(inner.Blocks.FirstBlock, prior)),
            ("prior next block is target", ReferenceEquals(prior.NextBlock, target)),
            ("target parent is inner", ReferenceEquals(target.Parent, inner)),
            ("target next block is after", ReferenceEquals(target.NextBlock, after)),
            ("after parent is inner", ReferenceEquals(after.Parent, inner)),
            ("inner next block is other", ReferenceEquals(inner.NextBlock, other)),
            ("other parent is outer", ReferenceEquals(other.Parent, outer)),
            ("prior text is unchanged", new TextRange(prior.ContentStart, prior.ContentEnd).Text == "prior"),
            ("after text is unchanged", new TextRange(after.ContentStart, after.ContentEnd).Text == "after"),
            ("other text is unchanged", other.Blocks.FirstBlock is Paragraph otherParagraph
                && new TextRange(otherParagraph.ContentStart, otherParagraph.ContentEnd).Text == "other"),
        ]);

    /// <summary>Describes each failed block relationship.</summary>
    /// <param name="checks">Names and results of the relationships.</param>
    /// <returns>A comma-separated list of failed relationships.</returns>
    private static string FailedChecks(ReadOnlySpan<(string name, bool passes)> checks)
    {
        var failures = new List<string>();
        foreach (var check in checks)
        {
            if (!check.passes)
            {
                failures.Add(check.name);
            }
        }

        return string.Join(", ", failures);
    }

    /// <summary>Checks surviving inline identities, ownership, text, and formatting.</summary>
    /// <param name="selection">The selected range.</param>
    /// <param name="target">The original paragraph.</param>
    /// <param name="first">The original leading run.</param>
    /// <param name="span">The original span.</param>
    /// <param name="middle">The original nested run.</param>
    /// <param name="last">The original trailing run.</param>
    /// <returns>Whether the structure matches native WPF.</returns>
    private static bool CheckInlineStructure(string selection, Paragraph target, Run first, Span span, Run middle, Run last)
    {
        bool edges = AllTrue(
        [
            ReferenceEquals(target.Inlines.FirstInline, first), ReferenceEquals(first.Parent, target),
            ReferenceEquals(target.Inlines.LastInline, last), ReferenceEquals(last.Parent, target),
            ReferenceEquals(first.Foreground, Brushes.Red), ReferenceEquals(last.Foreground, Brushes.Blue),
        ]);
        return selection == "full"
            ? AllTrue(
            [
                ReferenceEquals(target.Inlines.FirstInline, last), ReferenceEquals(target.Inlines.LastInline, last),
                ReferenceEquals(last.Parent, target), last.Text.Length == 0, ReferenceEquals(last.Foreground, Brushes.Blue),
                first.Parent is null, span.Parent is null, ReferenceEquals(middle.Parent, span),
            ])
            : AllTrue(
            [
                edges, first.Text == "ab", last.Text == "gh", ReferenceEquals(first.NextInline, span),
                ReferenceEquals(span.Parent, target), ReferenceEquals(span.NextInline, last),
                ReferenceEquals(span.Inlines.FirstInline, middle), ReferenceEquals(middle.Parent, span), middle.Text == "CDEF",
            ]);
    }

    /// <summary>Checks all structural observations.</summary>
    /// <param name="values">The observations to check.</param>
    /// <returns>Whether every observation holds.</returns>
    private static bool AllTrue(ReadOnlySpan<bool> values)
    {
        foreach (bool value in values)
        {
            if (!value)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Executes document operations on an STA thread when available.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The scenario to execute.</param>
    /// <returns>A task representing the scenario.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }
}
