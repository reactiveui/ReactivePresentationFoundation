// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF's committed physical range and sequential logical-parent publication.</summary>
public sealed partial class TextBlockRangeConstructorTests
{
    /// <summary>Retains the full physical range while stopping logical-parent publication at the first fault.</summary>
    /// <param name="firstThrows">Whether the first child rejects its inherited weight publication.</param>
    /// <param name="secondThrows">Whether the second child rejects its inherited weight publication.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task RangeWrappingPublishesLogicalParentsSequentiallyAfterCommittingPhysicalRange(
        [Matrix(false, true)] bool firstThrows,
        [Matrix(false, true)] bool secondThrows)
    {
        var first = new CallbackRun { Text = "ab", WatchWeight = true };
        var second = new CallbackRun { Text = "cd", WatchWeight = true };
        var paragraph = new Paragraph(first);
        paragraph.Inlines.Add(second);
        var document = new FlowDocument(paragraph);
        var left = first.ContentStart.GetPositionAtOffset(1)!;
        var right = second.ContentStart.GetPositionAtOffset(1)!;
        var firstFailure = new InvalidOperationException("first");
        var secondFailure = new InvalidOperationException("second");
        List<string> observations = [];
        first.Callback = () => ObserveAtomicPublication(observations, nameof(first), document, (first, second), (left, right), firstThrows ? firstFailure : null);
        second.Callback = () => ObserveAtomicPublication(observations, nameof(second), document, (first, second), (left, right), secondThrows ? secondFailure : null);
        if (firstThrows || secondThrows)
        {
            var actual = await Assert.That(() => new Bold(first.ElementStart, second.ElementEnd)).Throws<InvalidOperationException>();
            await Assert.That(actual).IsSameReferenceAs(firstThrows ? firstFailure : secondFailure);
        }
        else
        {
            _ = new Bold(first.ElementStart, second.ElementEnd);
        }

        first.Callback = null;
        second.Callback = null;
        await Assert.That(observations.Count).IsEqualTo(firstThrows ? 1 : MiddleOffset);
        await Assert.That(observations[0]).IsEqualTo("first:D[P[Bold[R(ab),R(cd)]]]:parents=Bold/Paragraph:L=b:R=d");
        if (!firstThrows)
        {
            await Assert.That(observations[1]).IsEqualTo("second:D[P[Bold[R(ab),R(cd)]]]:parents=Bold/Bold:L=b:R=d");
        }

        var wrapper = (Bold)paragraph.Inlines[0];
        await Assert.That(wrapper.Inlines.Count).IsEqualTo(MiddleOffset);
        await Assert.That(wrapper.Inlines[0]).IsSameReferenceAs(first);
        await Assert.That(wrapper.Inlines[1]).IsSameReferenceAs(second);
        await Assert.That(first.Parent).IsSameReferenceAs(wrapper);
        await Assert.That(second.Parent).IsSameReferenceAs(firstThrows ? paragraph : (DependencyObject)wrapper);
        await Assert.That(first.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(second.FontWeight).IsEqualTo(firstThrows ? FontWeights.Normal : FontWeights.Bold);
        right.InsertTextInRun("!");
        await Assert.That(Tree(document)).IsEqualTo("D[P[Bold[R(ab),R(c!d)]]]");
        await Assert.That(left.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("b");
    }

    /// <summary>Captures the physically committed range and current logical-parent publication frontier.</summary>
    /// <param name="observations">The ordered callback trace.</param>
    /// <param name="name">The callback identity.</param>
    /// <param name="document">The connected document.</param>
    /// <param name="runs">The two existing children.</param>
    /// <param name="anchors">The two retained character anchors.</param>
    /// <param name="failure">The optional callback failure.</param>
    private static void ObserveAtomicPublication(
        List<string> observations,
        string name,
        FlowDocument document,
        (Run First, Run Second) runs,
        (TextPointer Left, TextPointer Right) anchors,
        Exception? failure)
    {
        var parents = $"parents={runs.First.Parent!.GetType().Name}/{runs.Second.Parent!.GetType().Name}";
        var text = $"L={anchors.Left.GetTextInRun(LogicalDirection.Forward)}:R={anchors.Right.GetTextInRun(LogicalDirection.Forward)}";
        observations.Add($"{name}:{Tree(document)}:{parents}:{text}");
        if (failure is null)
        {
            return;
        }

        throw failure;
    }
}
