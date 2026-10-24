// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using FontRun = RPF.Presentation.Tests.TextBlockFontEarlyFailureEditTests.FontRun;

namespace RPF.Presentation.Tests;

/// <summary>Checks physical extraction during whole-text replacement of retained split children.</summary>
public sealed class TextBlockPhysicalRunDetachTests
{
    /// <summary>The inherited font used to interrupt the initial split.</summary>
    private const double InheritedFont = 40;

    /// <summary>The interior selection end.</summary>
    private const int SelectionEnd = 3;

    /// <summary>The font after extraction from the inherited paragraph.</summary>
    private const double DetachedFont = 12;

    /// <summary>Commits the typed parent value before publishing physical child extraction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingChildDetachLeavesAcceptedParentAndPhysicalPrefix()
    {
        var fixture = await CreateRetainedChild();
        var failure = new InvalidOperationException("detach font");
        List<string> observed = [];
        FontRun.Record.Value = (run, args) =>
        {
            if (!ReferenceEquals(run, fixture.Child) || args.Property != TextElement.FontSizeProperty)
            {
                return;
            }

            observed.Add($"{fixture.Source.Text}/{new TextRange(fixture.Document.ContentStart, fixture.Document.ContentEnd).Text}/{run.Parent is null}");
            throw failure;
        };
        try
        {
            var actual = await Assert.That(() => fixture.Source.Text = "XYZ").Throws<InvalidOperationException>();
            await Assert.That(actual).IsSameReferenceAs(failure);
        }
        finally
        {
            FontRun.Record.Value = null;
        }

        await Assert.That(string.Join("|", observed)).IsEqualTo("XYZ/a\r\n/True");
        await Assert.That(fixture.Source.Text).IsEqualTo("XYZ");
        await Assert.That(fixture.Child.Parent).IsNull();
        await Assert.That(fixture.Child.FontSize).IsEqualTo(DetachedFont);
        await Assert.That(new TextRange(fixture.Document.ContentStart, fixture.Document.ContentEnd).Text).IsEqualTo("a\r\n");
        fixture.Source.Text = "recovered";
        await Assert.That(new TextRange(fixture.Document.ContentStart, fixture.Document.ContentEnd).Text).IsEqualTo("recovered\r\n");
    }

    /// <summary>Retires nested ownership when an actual parent replacement completes.</summary>
    /// <param name="operation">The ordinary assignment route.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task WholeParentReplacementRetiresNestedPhysicalOwnership(int operation)
    {
        var fixture = await CreateRetainedChild();
        Action[] operations =
        [
            () => fixture.Source.Text = "XYZ",
            () => fixture.Source.SetValue(Run.TextProperty, "XYZ"),
            () => fixture.Source.SetCurrentValue(Run.TextProperty, "XYZ"),
            () => fixture.Source.ClearValue(Run.TextProperty),
            () => fixture.Source.Text = string.Empty,
        ];
        operations[operation]();

        await Assert.That(fixture.Child.Parent).IsNull();
        await Assert.That(fixture.Child.FontSize).IsEqualTo(DetachedFont);
        await Assert.That(fixture.Child.Text).IsEqualTo(string.Empty);
        await Assert.That(new TextRange(fixture.Document.ContentStart, fixture.Document.ContentEnd).Text)
            .IsEqualTo(operation < SelectionEnd ? "XYZ\r\n" : "\r\n");
    }

    /// <summary>Interrupts initialization before the child receives a cached Text value.</summary>
    /// <returns>The retained physical objects.</returns>
    internal static async Task<Fixture> CreateRetainedChild()
    {
        var source = new FontRun { Text = "abcd" };
        var document = new FlowDocument(new Paragraph(source) { FontSize = InheritedFont });
        FontRun? child = null;
        FontRun.Record.Value = (run, args) =>
        {
            if (ReferenceEquals(run, source) || args.Property != TextElement.FontSizeProperty)
            {
                return;
            }

            child = run;
            throw new InvalidOperationException("first clone font");
        };
        try
        {
            _ = await Assert.That(() => new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(SelectionEnd)!))
                .Throws<InvalidOperationException>();
        }
        finally
        {
            FontRun.Record.Value = null;
        }

        return new(source, child!, document);
    }

    /// <summary>Retains the physical owners after interrupted initialization.</summary>
    /// <param name="Source">The original physical prefix owner.</param>
    /// <param name="Child">The retained trailing physical owner.</param>
    /// <param name="Document">The original physical document.</param>
    internal sealed record Fixture(FontRun Source, FontRun Child, FlowDocument Document);
}
