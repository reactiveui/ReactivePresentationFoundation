// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks callback-visible graph commitment and surviving positions against native WPF.</summary>
public sealed partial class TextBlockRangeConstructorTests
{
    /// <summary>Retains connected split text even when publication interrupts the outer constructor.</summary>
    /// <param name="kind">The formatting constructor.</param>
    /// <param name="throwing">Whether the original run callback throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task RangeSplitCallbacksObserveConnectedSurvivingText(
        [Matrix("Span", "Bold", "Italic", "Underline", "Hyperlink")] string kind,
        [Matrix(false, true)] bool throwing)
    {
        var run = new CallbackRun { Text = "abcd" };
        var document = new FlowDocument(new Paragraph(run));
        var start = run.ContentStart.GetPositionAtOffset(1)!;
        var end = run.ContentStart.GetPositionAtOffset(InteriorEnd)!;
        var failure = new InvalidOperationException("run");
        List<string> observations = [];
        run.Callback = () =>
        {
            observations.Add($"{Tree(document)}:A={start.GetTextInRun(LogicalDirection.Forward)}:B={end.GetTextInRun(LogicalDirection.Forward)}");
            if (!throwing)
            {
                return;
            }

            throw failure;
        };
        if (throwing)
        {
            var actual = await Assert.That(() => Make(kind, start, end)).Throws<InvalidOperationException>();
            await Assert.That(actual).IsSameReferenceAs(failure);
        }
        else
        {
            _ = Make(kind, start, end);
        }

        run.Callback = null;
        await Assert.That(observations.Count).IsEqualTo(1);
        await Assert.That(observations[0]).IsEqualTo("D[P[R(a),R(bcd)]]:A=:B=d");
        await Assert.That(Tree(document)).IsEqualTo(throwing ? "D[P[R(a),R(bcd)]]" : $"D[P[R(a),{kind}[R(bc)],R(d)]]");
        await Assert.That(start.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(string.Empty);
        await Assert.That(end.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(throwing ? "d" : string.Empty);
        end.InsertTextInRun("!");
        await Assert.That(Tree(document)).IsEqualTo(throwing ? "D[P[R(a),R(bc!d)]]" : $"D[P[R(a),{kind}[R(bc!)],R(d)]]");
        await VerifyOwnership(document);
    }

    /// <summary>Publishes inherited formatting only after all siblings and parents are committed.</summary>
    /// <param name="throwing">Whether the inherited weight callback throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RangeWrappingPublishesInheritedWeightWithConnectedGraph(bool throwing)
    {
        var run = new CallbackRun { Text = "abcd", WatchWeight = true };
        var document = new FlowDocument(new Paragraph(run));
        await Assert.That(run.FontWeight).IsEqualTo(FontWeights.Normal);
        var start = run.ElementStart;
        var end = run.ElementEnd;
        var failure = new InvalidOperationException("weight");
        List<string> observations = [];
        run.Callback = () =>
        {
            observations.Add($"{Tree(document)}:parent={run.Parent!.GetType().Name}:weight={run.FontWeight}");
            if (!throwing)
            {
                return;
            }

            throw failure;
        };
        if (throwing)
        {
            var actual = await Assert.That(() => new Bold(start, end)).Throws<InvalidOperationException>();
            await Assert.That(actual).IsSameReferenceAs(failure);
        }
        else
        {
            _ = new Bold(start, end);
        }

        run.Callback = null;
        await Assert.That(observations.Count).IsEqualTo(1);
        await Assert.That(observations[0]).IsEqualTo("D[P[Bold[R(abcd)]]]:parent=Bold:weight=Bold");
        await Assert.That(Tree(document)).IsEqualTo("D[P[Bold[R(abcd)]]]");
        await Assert.That(run.FontWeight).IsEqualTo(FontWeights.Bold);
        await VerifyOwnership(document);
    }

    /// <summary>Observes native text and inherited-formatting property notifications.</summary>
    private sealed class CallbackRun : Run
    {
        /// <summary>Gets or sets the armed callback.</summary>
        internal Action? Callback { get; set; }

        /// <summary>Gets or sets a value indicating whether inherited weight is observed instead of text.</summary>
        internal bool WatchWeight { get; set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != (WatchWeight ? FontWeightProperty : TextProperty))
            {
                return;
            }

            Callback?.Invoke();
        }
    }
}
