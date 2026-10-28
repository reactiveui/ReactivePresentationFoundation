// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies initialization during native-style editing splits.</summary>
public sealed class TextPointerSplitInitializationTests
{
    /// <summary>The position dividing the original text.</summary>
    private const int SplitOffset = 2;

    /// <summary>The trailing shell index after an ordinary split.</summary>
    private const int TrailingIndex = 2;

    /// <summary>The final sibling count when initialization inserts another sibling.</summary>
    private const int ReentrantCount = 4;

    /// <summary>The trailing shell index with one preceding sibling.</summary>
    private const int ReentrantTrailingIndex = 3;

    /// <summary>The split shell initializes inside the source run before text publication.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SplitRunInitializesAsEmptyNestedShell()
    {
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var observation = new Observation();
        ObservedRun.Current.Value = observation;
        try
        {
            _ = run.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertLineBreak();
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        var trailing = (ObservedRun)paragraph.Inlines[TrailingIndex];
        await Assert.That(observation.Child).IsSameReferenceAs(trailing);
        await Assert.That(observation.Parent).IsSameReferenceAs(run);
        await Assert.That(observation.Text).IsEqualTo(string.Empty);
        await Assert.That(observation.ParentText).IsEqualTo("abcd");
        await Assert.That(trailing.IsInitialized).IsTrue();
        await Assert.That(trailing.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(trailing.Text).IsEqualTo("cd");
    }

    /// <summary>A failed initialization leaves the original run connected and its text intact.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SplitRunInitializationFailureRetainsNestedShell()
    {
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var failure = new InvalidOperationException("split initialization");
        var observation = new Observation { Failure = failure };
        var anchors = CaptureRunPositions(run);
        Exception? actual = null;
        ObservedRun.Current.Value = observation;
        try
        {
            _ = run.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertLineBreak();
        }
        catch (Exception exception)
        {
            actual = exception;
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        await Assert.That(actual).IsSameReferenceAs(failure);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines[0]).IsSameReferenceAs(run);
        await Assert.That(run.Text).IsEqualTo("abcd");
        await Assert.That(observation.Child!.Parent).IsSameReferenceAs(run);
        await Assert.That(observation.Child.IsInitialized).IsTrue();
        await Assert.That(observation.Child.Text).IsEqualTo(string.Empty);
        await VerifyFailedSplitAnchors(run, observation.Child, anchors);
    }

    /// <summary>A reentrant shell text assignment does not replace the original suffix.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SplitRunInitializationTextReentryPreservesSuffix()
    {
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var observation = new Observation { ReplaceText = true };
        ObservedRun.Current.Value = observation;
        try
        {
            _ = run.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertLineBreak();
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        var trailing = (ObservedRun)paragraph.Inlines[TrailingIndex];
        await Assert.That(observation.Parent).IsSameReferenceAs(run);
        await Assert.That(run.Text).IsEqualTo("ab");
        await Assert.That(trailing.Text).IsEqualTo("cd");
        await Assert.That(trailing.Parent).IsSameReferenceAs(paragraph);
    }

    /// <summary>An initialization failure retains a reentrant effective value without losing the physical suffix.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SplitRunInitializationTextFailureRetainsEffectiveValue()
    {
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var failure = new InvalidOperationException("split initialization");
        var observation = new Observation { ReplaceText = true, Failure = failure };
        var anchors = CaptureRunPositions(run);
        Exception? actual = null;
        ObservedRun.Current.Value = observation;
        try
        {
            _ = run.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertLineBreak();
        }
        catch (Exception exception)
        {
            actual = exception;
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        await Assert.That(actual).IsSameReferenceAs(failure);
        await Assert.That(run.Text).IsEqualTo("abcd");
        await Assert.That(observation.Child!.Text).IsEqualTo("XYZ");
        await Assert.That(observation.Child.Parent).IsSameReferenceAs(run);
        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo("abcd");
        await VerifyFailedSplitAnchors(run, observation.Child, anchors);
    }

    /// <summary>Replacing the original during initialization detaches the shell before its text publication.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SplitRunInitializationOriginalReplacementRetainsReplacement()
    {
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var observation = new Observation { OnInitialize = static child => ((Run)child.Parent!).Text = "replacement" };
        Exception? actual = null;
        ObservedRun.Current.Value = observation;
        try
        {
            _ = run.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertLineBreak();
        }
        catch (Exception exception)
        {
            actual = exception;
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        await Assert.That(actual).IsTypeOf<ArgumentException>();
        await Assert.That(run.Text).IsEqualTo("replacement");
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(observation.Child!.Parent).IsNull();
        await Assert.That(observation.Child.Text).IsEqualTo("cd");
    }

    /// <summary>A new preceding sibling does not invalidate the split's insertion boundary.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SplitRunInitializationSiblingReentryRetainsBoundary()
    {
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var preceding = new Run("before");
        var observation = new Observation { OnInitialize = _ => paragraph.Inlines.InsertBefore(run, preceding) };
        ObservedRun.Current.Value = observation;
        try
        {
            _ = run.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertLineBreak();
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        await Assert.That(paragraph.Inlines.Count).IsEqualTo(ReentrantCount);
        await Assert.That(paragraph.Inlines[0]).IsSameReferenceAs(preceding);
        await Assert.That(paragraph.Inlines[1]).IsSameReferenceAs(run);
        await Assert.That(paragraph.Inlines[ReentrantTrailingIndex]).IsSameReferenceAs(observation.Child);
        await Assert.That(run.Text).IsEqualTo("ab");
        await Assert.That(observation.Child!.Text).IsEqualTo("cd");
    }

    /// <summary>Removing the original during initialization still completes the detached text halves.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SplitRunInitializationRemovalRetainsDetachedHalves()
    {
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var observation = new Observation { OnInitialize = _ => paragraph.Inlines.Remove(run) };
        Exception? actual = null;
        ObservedRun.Current.Value = observation;
        try
        {
            _ = run.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertLineBreak();
        }
        catch (Exception exception)
        {
            actual = exception;
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        await Assert.That(actual).IsTypeOf<ArgumentException>();
        await Assert.That(run.Text).IsEqualTo("ab");
        await Assert.That(run.Parent).IsNull();
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(0);
        await Assert.That(observation.Child!.Parent).IsNull();
        await Assert.That(observation.Child.Text).IsEqualTo("cd");
    }

    /// <summary>A recursive split transfers the pending outer shell without dropping its physical suffix.</summary>
    /// <param name="fromNestedStart">Whether the nested shell supplies the recursive position.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SplitRunInitializationRecursiveSplitRetainsSuffix(bool fromNestedStart)
    {
        const int resultingCount = 3;
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var point = run.ContentStart.GetPositionAtOffset(SplitOffset)!;
        var backward = run.ContentStart.GetPositionAtOffset(ReentrantTrailingIndex, LogicalDirection.Backward)!;
        var anchors = CaptureRunPositions(run);
        var observation = new Observation
        {
            OnInitialize = child =>
            {
                ObservedRun.Current.Value = null;
                _ = (fromNestedStart ? child.ContentStart : point).InsertLineBreak();
            },
        };
        Exception? actual = null;
        ObservedRun.Current.Value = observation;
        try
        {
            _ = point.InsertLineBreak();
        }
        catch (Exception exception)
        {
            actual = exception;
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        await Assert.That(actual).IsTypeOf<ArgumentException>();
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(resultingCount);
        await Assert.That(run.Text).IsEqualTo("ab");
        await Assert.That(observation.Child!.Text).IsEqualTo("cd");
        await Assert.That(observation.Child.Parent).IsSameReferenceAs(paragraph.Inlines[TrailingIndex]);
        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo("ab\r\ncd");
        await Assert.That(backward.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("d");
        var child = observation.Child!;
        var nextCharacter = child.ContentStart.GetPositionAtOffset(1)!;
        TextPointer[] expected =
        [
            paragraph.ContentStart, run.ContentStart,
            run.ContentStart.GetPositionAtOffset(1)!, run.ContentStart.GetPositionAtOffset(1)!,
            run.ContentEnd, child.ContentStart, nextCharacter, nextCharacter,
            child.ContentEnd, ((Run)child.Parent!).ElementEnd,
        ];
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(expected[index].GetOffsetToPosition(anchors[index])).IsEqualTo(0);
        }
    }

    /// <summary>Physical insertion during initialization preserves the empty effective value until publication.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SplitRunInitializationPhysicalInsertDefersEffectiveText()
    {
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var end = run.ContentEnd.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var observation = new Observation { OnInitialize = static child => child.ContentStart.InsertTextInRun("XYZ") };
        ObservedRun.Current.Value = observation;
        try
        {
            _ = run.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertLineBreak();
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        await Assert.That(observation.AfterActionText).IsEqualTo(string.Empty);
        await Assert.That(observation.Child!.Text).IsEqualTo("XYZcd");
        await Assert.That(run.Text).IsEqualTo("ab");
        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo("ab\r\nXYZcd");
        await Assert.That(observation.Child.ElementEnd.GetOffsetToPosition(end)).IsEqualTo(0);
    }

    /// <summary>Deleting the prefix retains suffix anchors and materializes native empty-prefix cache history.</summary>
    /// <param name="deleted">The removed prefix character count.</param>
    /// <param name="readAfter">Whether to observe the pending whole-run value after deletion.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(SplitOffset, false)]
    [Arguments(SplitOffset, true)]
    public async Task SplitRunInitializationPrefixDeletionRetainsSuffix(int deleted, bool readAfter)
    {
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var suffix = run.ContentStart.GetPositionAtOffset(ReentrantTrailingIndex)!;
        var backward = suffix.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var end = run.ContentEnd.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var anchors = CaptureRunPositions(run);
        string? observed = null;
        var observation = new Observation
        {
            OnInitialize = child =>
            {
                _ = run.ContentStart.DeleteTextInRun(deleted);
                anchors.Add(run.ContentStart.GetPositionAtOffset(0, LogicalDirection.Backward)!);
                anchors.Add(run.ContentStart.GetPositionAtOffset(0, LogicalDirection.Forward)!);
                observed = readAfter ? run.Text : null;
            },
        };
        ObservedRun.Current.Value = observation;
        try
        {
            _ = run.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertLineBreak();
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        var prefix = deleted == 1 ? "b" : string.Empty;
        var expected = prefix.Length == 0 && readAfter ? "cd" : prefix;
        await Assert.That(run.Text).IsEqualTo(expected);
        await Assert.That(observation.Child!.Text).IsEqualTo("cd");
        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo($"{prefix}\r\ncd");
        await Assert.That(suffix.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("d");
        await Assert.That(backward.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("d");
        await Assert.That(observation.Child.ElementEnd.GetOffsetToPosition(end)).IsEqualTo(0);
        await Assert.That(observed).IsEqualTo(readAfter ? $"{prefix}cd" : null);
        await VerifyDeletedPrefixAnchors(paragraph, run, observation.Child, anchors);
    }

    /// <summary>Prefix insertion preserves the retained suffix and its terminal forward edge.</summary>
    /// <param name="atStart">Whether insertion precedes the original prefix.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SplitRunInitializationPrefixInsertionRetainsSuffix(bool atStart)
    {
        var run = new ObservedRun("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var split = run.ContentStart.GetPositionAtOffset(SplitOffset)!;
        var suffix = run.ContentStart.GetPositionAtOffset(ReentrantTrailingIndex)!;
        var end = run.ContentEnd.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var observation = new Observation { OnInitialize = _ => (atStart ? run.ContentStart : split).InsertTextInRun("Q") };
        ObservedRun.Current.Value = observation;
        try
        {
            _ = split.InsertLineBreak();
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }

        await Assert.That(run.Text).IsEqualTo(atStart ? "Qab" : "abQ");
        await Assert.That(observation.Child!.Text).IsEqualTo("cd");
        await Assert.That(suffix.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("d");
        await Assert.That(observation.Child.ElementEnd.GetOffsetToPosition(end)).IsEqualTo(0);
    }

    /// <summary>Captures each original character boundary with both pointer gravities.</summary>
    /// <param name="run">The text before editing.</param>
    /// <returns>The backward and forward positions at every boundary.</returns>
    private static List<TextPointer> CaptureRunPositions(Run run)
    {
        List<TextPointer> positions = [];
        for (var offset = 0; offset <= run.Text.Length; offset++)
        {
            positions.Add(run.ContentStart.GetPositionAtOffset(offset, LogicalDirection.Backward)!);
            positions.Add(run.ContentStart.GetPositionAtOffset(offset, LogicalDirection.Forward)!);
        }

        return positions;
    }

    /// <summary>Checks each preexisting and callback-created pointer against native erased-prefix boundaries.</summary>
    /// <param name="paragraph">The containing paragraph.</param>
    /// <param name="run">The surviving prefix.</param>
    /// <param name="child">The trailing shell.</param>
    /// <param name="anchors">The original boundary pairs followed by the callback-created start pair.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyDeletedPrefixAnchors(Paragraph paragraph, Run run, Run child, List<TextPointer> anchors)
    {
        var empty = run.ContentStart.CompareTo(run.ContentEnd) == 0;
        var forward = empty ? child.ElementStart : run.ContentStart;
        var prefixEnd = empty ? paragraph.ContentStart : run.ContentEnd;
        var nextCharacter = child.ContentStart.GetPositionAtOffset(1)!;
        TextPointer[] expected =
        [
            paragraph.ContentStart, forward, paragraph.ContentStart, forward,
            prefixEnd, child.ContentStart, nextCharacter, nextCharacter,
            child.ContentEnd, child.ElementEnd, paragraph.ContentStart, forward,
        ];
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(expected[index].GetOffsetToPosition(anchors[index])).IsEqualTo(0);
        }
    }

    /// <summary>Checks retained nested-shell positions when initialization aborts before ownership is lifted.</summary>
    /// <param name="run">The original run retaining its nested suffix.</param>
    /// <param name="child">The initialized shell that remains nested.</param>
    /// <param name="anchors">The preexisting backward and forward boundary pairs.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFailedSplitAnchors(Run run, Run child, List<TextPointer> anchors)
    {
        var prefixCharacter = run.ContentStart.GetPositionAtOffset(1)!;
        var suffixCharacter = child.ContentStart.GetPositionAtOffset(1)!;
        TextPointer[] expected =
        [
            run.ContentStart, run.ContentStart, prefixCharacter, prefixCharacter,
            child.ElementStart, child.ContentStart, suffixCharacter, suffixCharacter,
            child.ContentEnd, child.ElementEnd,
        ];
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(expected[index].GetOffsetToPosition(anchors[index])).IsEqualTo(0);
        }
    }

    /// <summary>Exposes generated-shell initialization to the test.</summary>
    public sealed class ObservedRun : Run
    {
        /// <summary>Initializes a new instance of the <see cref="ObservedRun"/> class.</summary>
        public ObservedRun()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ObservedRun"/> class.</summary>
        /// <param name="text">The original content.</param>
        internal ObservedRun(string text)
            : base(text)
        {
        }

        /// <summary>Gets the current initialization observation.</summary>
        internal static AsyncLocal<Observation?> Current { get; } = new();

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e)
        {
            if (Current.Value is { } observation)
            {
                observation.Child = this;
                observation.Parent = Parent;
                observation.Text = Text;
                observation.ParentText = (Parent as Run)?.Text;
                observation.OnInitialize?.Invoke(this);
                observation.AfterActionText = Text;
                if (observation.ReplaceText)
                {
                    Text = "XYZ";
                }

                if (observation.Failure is { } failure)
                {
                    throw failure;
                }
            }

            base.OnInitialized(e);
        }
    }

    /// <summary>Records the callback and optional reentrant behavior.</summary>
    internal sealed class Observation
    {
        /// <summary>Gets or sets the generated shell.</summary>
        public ObservedRun? Child { get; set; }

        /// <summary>Gets or sets its observed parent.</summary>
        public object? Parent { get; set; }

        /// <summary>Gets or sets its observed effective text.</summary>
        public string? Text { get; set; }

        /// <summary>Gets or sets its parent's observed effective text.</summary>
        public string? ParentText { get; set; }

        /// <summary>Gets or sets the requested callback failure.</summary>
        public Exception? Failure { get; set; }

        /// <summary>Gets or sets a value indicating whether to replace the effective text.</summary>
        public bool ReplaceText { get; set; }

        /// <summary>Gets or sets the optional reentrant edit.</summary>
        public Action<ObservedRun>? OnInitialize { get; set; }

        /// <summary>Gets or sets the effective text after the physical callback edit.</summary>
        public string? AfterActionText { get; set; }
    }
}
