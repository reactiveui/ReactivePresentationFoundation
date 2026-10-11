// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies live positions observe the committed two-run split during text publication.</summary>
public sealed class TextBlockRunSplitAnchorTests
{
    /// <summary>The boundary dividing the original text.</summary>
    private const int SplitOffset = 2;

    /// <summary>The position within the trailing surviving text.</summary>
    private const int RightOffset = 3;

    /// <summary>Retains both gravity boundaries and surviving text before publishing the truncated run.</summary>
    /// <param name="operation">The edit that requires a run split.</param>
    /// <param name="throwing">Whether the original run callback rejects publication.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(2, false)]
    [Arguments(2, true)]
    public async Task SplitPublishesConnectedTrailingRunBeforeOriginalTextCallback(int operation, bool throwing)
    {
        var run = new ObservedRun { Text = "abcd" };
        var paragraph = new Paragraph(run);
        var document = new FlowDocument(paragraph);
        TextPointer[] anchors = [run.ContentStart.GetPositionAtOffset(1)!, run.ContentStart.GetPositionAtOffset(RightOffset)!,
            run.ContentStart.GetPositionAtOffset(SplitOffset, LogicalDirection.Backward)!,
            run.ContentStart.GetPositionAtOffset(SplitOffset, LogicalDirection.Forward)!];
        var position = run.ContentStart.GetPositionAtOffset(SplitOffset)!;
        var failure = new InvalidOperationException("run text publication");
        List<Observation> observations = [];
        run.Callback = () =>
        {
            observations.Add(Observe(document, paragraph, run, anchors));
            if (!throwing)
            {
                return;
            }

            throw failure;
        };
        if (throwing)
        {
            var actual = await Assert.That(() => Edit(position, operation)).Throws<InvalidOperationException>();
            await Assert.That(actual).IsSameReferenceAs(failure);
        }
        else
        {
            Edit(position, operation);
        }

        run.Callback = null;
        await Assert.That(observations.Count).IsEqualTo(1);
        var observed = observations[0];
        await Assert.That(observed.Connected).IsTrue();
        await Assert.That(observed.LeftText).IsEqualTo("b");
        await Assert.That(observed.RightText).IsEqualTo("d");
        await Assert.That(observed.BackwardParent).IsSameReferenceAs(run);
        await Assert.That(observed.ForwardParent).IsSameReferenceAs(observed.Trailing);
        await Assert.That(anchors[1].Parent).IsSameReferenceAs(observed.Trailing);
        await Assert.That(document.Blocks.Count).IsEqualTo(operation == 1 && !throwing ? SplitOffset : 1);
        anchors[1].InsertTextInRun("!");
        await Assert.That(observed.Trailing!.Text).IsEqualTo("c!d");
        await Assert.That(run.Text).IsEqualTo("ab");
    }

    /// <summary>Captures synchronous positions before subsequent outer splits or insertions.</summary>
    /// <param name="document">The owning document.</param>
    /// <param name="paragraph">The original paragraph.</param>
    /// <param name="run">The original run.</param>
    /// <param name="anchors">The surviving text and gravity positions.</param>
    /// <returns>The callback-visible graph and anchor values.</returns>
    private static Observation Observe(FlowDocument document, Paragraph paragraph, Run run, TextPointer[] anchors)
    {
        var trailing = paragraph.Inlines.LastInline as Run;
        var connected = paragraph.Inlines.Count == SplitOffset && trailing is not null
            && !ReferenceEquals(trailing, run) && ReferenceEquals(trailing.Parent, paragraph)
            && run.Text == "ab" && trailing.Text == "cd" && document.Blocks.Count == 1;
        return new(connected, trailing, anchors[0].GetTextInRun(LogicalDirection.Forward), anchors[1].GetTextInRun(LogicalDirection.Forward), anchors[SplitOffset].Parent, anchors[RightOffset].Parent);
    }

    /// <summary>Performs the requested public edit.</summary>
    /// <param name="position">The original split position.</param>
    /// <param name="operation">The public edit selector.</param>
    private static void Edit(TextPointer position, int operation)
    {
        if (operation == 0)
        {
            _ = position.InsertLineBreak();
            return;
        }

        if (operation == 1)
        {
            _ = position.InsertParagraphBreak();
            return;
        }

        _ = new Run("X", position);
    }

    /// <summary>Exposes synchronous text-property publication after graph construction.</summary>
    private sealed class ObservedRun : Run
    {
        /// <summary>Gets or sets the armed text observer.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != TextProperty)
            {
                return;
            }

            Callback?.Invoke();
        }
    }

    /// <summary>The original text callback's committed graph and live positions.</summary>
    /// <param name="Connected">Whether both surviving runs are connected.</param>
    /// <param name="Trailing">The trailing run.</param>
    /// <param name="LeftText">Text after the left anchor.</param>
    /// <param name="RightText">Text after the right anchor.</param>
    /// <param name="BackwardParent">The backward-gravity parent.</param>
    /// <param name="ForwardParent">The forward-gravity parent.</param>
    private sealed record Observation(bool Connected, Run? Trailing, string LeftText, string RightText, object BackwardParent, object ForwardParent);
}
