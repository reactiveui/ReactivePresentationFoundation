// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies observable physical Run scopes during split-text callbacks.</summary>
public sealed partial class TextBlockRangeConstructorTests
{
    /// <summary>Retains the native nested scope, symbols and text if initial shell publication fails.</summary>
    /// <param name="failureText">The clone text that triggers an exception, or an empty success selector.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments("bcd")]
    [Arguments("d")]
    public async Task RangeConstructorsPublishNativeTransientRunScopes(string failureText)
    {
        WatchedRun source = new() { Text = "abcd" };
        Paragraph paragraph = new(source);
        FlowDocument document = new(paragraph);
        List<string> observations = [];
        List<TextPointer> retained = [];
        List<WatchedRun> failed = [];
        InvalidOperationException expectedFailure = new("split-text-failure");
        WatchedRun.Record.Value = (run, args) =>
        {
            observations.Add($"{args.OldValue}>{args.NewValue}/{run.Parent?.GetType().Name}/{source.Text}/{Tree(document)}");
            if (run.Parent is not Run parent)
            {
                return;
            }

            observations.Add(ObserveTransientScope(run, parent, paragraph, document));
            retained.Add(run.ContentStart);
            if (run.Text != failureText)
            {
                return;
            }

            failed.Add(run);
            throw expectedFailure;
        };
        try
        {
            await AssertTransientConstructorResult(source, failureText, expectedFailure);
        }
        finally
        {
            WatchedRun.Record.Value = null;
        }

        await AssertTransientObservations(observations, failureText);

        // Native .NET 10 and 11 move the successful backward start outside the wrapped run.
        // An aborted split retains its original nested text scope instead.
        var retainedText = failureText switch
        {
            "bcd" => "bcd",
            "d" => "bc",
            _ => string.Empty,
        };
        await Assert.That(retained[0].GetTextInRun(LogicalDirection.Forward)).IsEqualTo(retainedText);
        if (failed.Count != 0)
        {
            var child = failed[0];
            var parent = (Run)child.Parent!;
            var previousText = parent.Text;
            child.ContentStart.InsertTextInRun("!");
            await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo(failureText == "bcd" ? "a!bcd\r\n" : "abc!d\r\n");
            await Assert.That(parent.Text).IsEqualTo(previousText);
            await Assert.That(child.Parent).IsSameReferenceAs(parent);
        }
    }

    /// <summary>Projects and measures physical child text retained by a failed split in a TextBlock.</summary>
    /// <param name="failureText">The clone text that triggers the split failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("bcd")]
    [Arguments("d")]
    [NotInParallel]
    public async Task RangeConstructorsRetainFailedSplitTextBlockProjection(string failureText)
    {
        WatchedRun source = new() { Text = "abcd" };
        Paragraph paragraph = new(source);
        _ = new FlowDocument(paragraph);
        List<Run> children = [];
        InvalidOperationException expectedFailure = new("split-text-failure");
        WatchedRun.Record.Value = (run, _) =>
        {
            if (run.Text != failureText || run.Parent is not Run)
            {
                return;
            }

            children.Add(run);
            throw expectedFailure;
        };
        try
        {
            await AssertTransientConstructorResult(source, failureText, expectedFailure);
        }
        finally
        {
            WatchedRun.Record.Value = null;
        }

        var inlines = new Inline[paragraph.Inlines.Count];
        paragraph.Inlines.CopyTo(inlines, 0);
        paragraph.Inlines.Clear();
        TextBlock block = new();
        block.Inlines.AddRange(inlines);
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new BrowserTestTextMeasurer();
            block.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            children[0].Text = $"!{children[0].Text}";
            block.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        }
        finally
        {
            LayoutTestServices.RestoreMeasurer(previousMeasurer);
        }

        await Assert.That(block.Text).IsEqualTo(failureText == "bcd" ? "a!bcd" : "abc!d");
        await Assert.That(block.DesiredSize.Width).IsGreaterThan(0);
    }

    /// <summary>Checks success or an exact callback exception without changing callback context.</summary>
    /// <param name="source">The original text.</param>
    /// <param name="failureText">The selected failing clone text.</param>
    /// <param name="expectedFailure">The retained callback failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertTransientConstructorResult(Run source, string failureText, Exception expectedFailure)
    {
        var start = source.ContentStart.GetPositionAtOffset(1)!;
        var end = source.ContentStart.GetPositionAtOffset(InteriorEnd)!;
        if (failureText.Length == 0)
        {
            _ = new Bold(start, end);
            return;
        }

        var failure = await Assert.That(() => new Bold(start, end)).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(expectedFailure);
    }

    /// <summary>Records physical symbol scopes while the public parent Run retains its cached Text.</summary>
    /// <param name="run">The initializing shell.</param>
    /// <param name="parent">Its physical Run parent.</param>
    /// <param name="paragraph">The connected paragraph.</param>
    /// <param name="document">The connected document.</param>
    /// <returns>The native observable scope summary.</returns>
    private static string ObserveTransientScope(Run run, Run parent, Paragraph paragraph, FlowDocument document) =>
        $"scope/{ReferenceEquals(run.ContentStart.Parent, run)}/{ReferenceEquals(run.ContentStart.Paragraph, paragraph)}/" +
        $"{parent.ContentStart.GetOffsetToPosition(run.ContentStart)}/{parent.ContentStart.GetOffsetToPosition(parent.ContentEnd)}/" +
        $"{run.ContentStart.GetOffsetToPosition(run.ContentEnd)}/{new TextRange(run.ContentStart, run.ContentEnd).Text}/" +
        $"{new TextRange(parent.ContentStart, parent.ContentEnd).Text}/{parent.ContentStart.GetTextInRun(LogicalDirection.Forward)}/" +
        $"{parent.ContentEnd.GetTextInRun(LogicalDirection.Backward)}/{document.ContentStart.GetOffsetToPosition(document.ContentEnd)}";

    /// <summary>Checks the exact native callback sequence and physical widths.</summary>
    /// <param name="observations">The captured sequence.</param>
    /// <param name="failureText">The selected failing clone text.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertTransientObservations(List<string> observations, string failureText)
    {
        List<string> expected =
        [
            ">bcd/WatchedRun/abcd/D[P[R(abcd)]]",
            "scope/True/True/2/6/3/bcd/abcd/a//10",
        ];
        if (failureText != "bcd")
        {
            expected.Add("abcd>a/Paragraph/a/D[P[R(a),R(bcd)]]");
            expected.Add(">d/WatchedRun/a/D[P[R(a),R(bcd)]]");
            expected.Add("scope/True/True/3/5/1/d/bcd/bc//12");
        }

        if (failureText.Length == 0)
        {
            expected.Add("bcd>bc/Paragraph/a/D[P[R(a),R(bc),R(d)]]");
        }

        await Assert.That(string.Join("\n", observations)).IsEqualTo(string.Join("\n", expected));
    }

    /// <summary>Publishes text metadata callbacks independently in each test's execution context.</summary>
    private sealed class WatchedRun : Run
    {
        /// <summary>The callback scoped to the current asynchronous execution context.</summary>
        internal static readonly AsyncLocal<Action<WatchedRun, DependencyPropertyChangedEventArgs>?> Record = new();

        /// <summary>Initializes static members of the <see cref="WatchedRun"/> class.</summary>
        static WatchedRun() => TextProperty.OverrideMetadata(typeof(WatchedRun), new FrameworkPropertyMetadata(string.Empty, static (owner, args) => Record.Value?.Invoke((WatchedRun)owner, args)));
    }
}
