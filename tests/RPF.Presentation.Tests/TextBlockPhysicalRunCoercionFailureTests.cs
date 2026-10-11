// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using CoercedRun = RPF.Presentation.Tests.TextBlockPhysicalRunCoercionTests.CoercedRun;
using SplitRun = RPF.Presentation.Tests.TextBlockPhysicalRunSplitCoercionTests.ObservedRun;

namespace RPF.Presentation.Tests;

/// <summary>Checks actual character ownership when user coercion interrupts physical publication.</summary>
public sealed class TextBlockPhysicalRunCoercionFailureTests
{
    /// <summary>The insertion boundary.</summary>
    private const int InsertionOffset = 2;

    /// <summary>The selected end boundary.</summary>
    private const int SelectionEnd = 3;

    /// <summary>Retains completed pointer characters and exact gravity while preserving the prior accepted cache.</summary>
    /// <param name="cached">Whether the effective source was previously read.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PointerCoercionFailureRetainsActualPhysicalEdit(bool cached)
    {
        var source = new CoercedRun { Text = "abcd" };
        var document = new FlowDocument(new Paragraph(source));
        if (cached)
        {
            await Assert.That(source.Text).IsEqualTo("abcd");
        }

        var forward = source.ContentStart.GetPositionAtOffset(InsertionOffset, LogicalDirection.Forward)!;
        var backward = source.ContentStart.GetPositionAtOffset(InsertionOffset, LogicalDirection.Backward)!;
        var failure = new InvalidOperationException("pointer coercion");
        source.Coercion = _ => throw failure;

        var actual = await Assert.That(() => forward.InsertTextInRun("!")).Throws<InvalidOperationException>();

        source.Coercion = null;
        await Assert.That(actual).IsSameReferenceAs(failure);
        await Assert.That(source.Text).IsEqualTo(cached ? "abcd" : "ab!cd");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("ab!cd\r\n");
        await Assert.That(source.ContentStart.GetOffsetToPosition(forward)).IsEqualTo(SelectionEnd);
        await Assert.That(source.ContentStart.GetOffsetToPosition(backward)).IsEqualTo(InsertionOffset);
    }

    /// <summary>Retains the transferred physical child when initial user coercion rejects its property publication.</summary>
    /// <param name="cached">Whether the effective source was previously read.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitialSplitCoercionFailureRetainsPhysicalChild(bool cached)
    {
        var source = new SplitRun { Text = "abcd" };
        var document = new FlowDocument(new Paragraph(source));
        if (cached)
        {
            await Assert.That(source.Text).IsEqualTo("abcd");
        }

        SplitRun? child = null;
        var failure = new InvalidOperationException("split coercion");
        SplitRun.Coercion.Value = (run, _) =>
        {
            child = run;
            throw failure;
        };
        try
        {
            var actual = await Assert.That(() => new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(SelectionEnd)!))
                .Throws<InvalidOperationException>();
            await Assert.That(actual).IsSameReferenceAs(failure);
        }
        finally
        {
            SplitRun.Coercion.Value = null;
        }

        await Assert.That(child!.Parent).IsSameReferenceAs(source);
        await Assert.That(child.Text).IsEqualTo(string.Empty);
        await Assert.That(new TextRange(child.ContentStart, child.ContentEnd).Text).IsEqualTo("bcd");
        await Assert.That(source.ReadLocalValue(Run.TextProperty)).IsEqualTo("abcd");
        child.ContentStart.InsertTextInRun("!");
        await Assert.That(source.Text).IsEqualTo(cached ? "abcd" : "a!bcd");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("a!bcd\r\n");
    }
}
