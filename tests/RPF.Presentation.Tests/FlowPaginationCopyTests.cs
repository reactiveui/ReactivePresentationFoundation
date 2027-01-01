// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Threading;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Checks dispatcher turns while copying nested block trees.</summary>
[NotInParallel]
public sealed class FlowPaginationCopyTests
{
    /// <summary>Turns to wait before checking that the copy is unfinished.</summary>
    private const int ObservationTurn = 6;

    /// <summary>Number of nested blocks.</summary>
    private const int ParagraphCount = 40;

    /// <summary>Number of lines per block.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores text measurement.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Nested copies yield before publishing a complete block and discard an obsolete revision.</summary>
    /// <param name="kind">The type containing nested content.</param>
    /// <param name="edit">Whether to replace the source during copying.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(nameof(Section), false)]
    [Arguments(nameof(Section), true)]
    [Arguments(nameof(List), false)]
    [Arguments(nameof(List), true)]
    [Arguments(nameof(Table), false)]
    [Arguments(nameof(Table), true)]
    [Arguments(nameof(Span), false)]
    [Arguments(nameof(Span), true)]
    [Arguments(nameof(Figure), false)]
    [Arguments(nameof(Figure), true)]
    [Arguments(nameof(Floater), false)]
    [Arguments(nameof(Floater), true)]
    public async Task NestedCopyYieldsAndPublishesTheCurrentRevision(string kind, bool edit)
    {
        var document = NestedDocument(kind);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        FlowInternals.SetSliceBudget(paginator, TimeSpan.Zero);
        var before = FlowInternals.CopiedBlockCount;
        var slices = FlowInternals.GetSliceCount(paginator);
        var frame = new DispatcherFrame();
        var completed = false;
        var observed = false;
        paginator.ComputePageCountCompleted += (_, _) =>
        {
            completed = true;
            frame.Continue = false;
        };
        paginator.ComputePageCountAsync(frame);
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(Observe, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);

        var reference = edit ? Document(LinesParagraph(1, 'z')) : NestedDocument(kind);
        var expected = Paginate(reference, HundredWide, FourLinePage);
        await Assert.That(observed).IsTrue();
        await Assert.That(completed).IsTrue();
        await Assert.That(paginator.PageCount).IsEqualTo(expected.PageCount);
        for (var index = 0; index < expected.PageCount; index++)
        {
            await Assert.That(PageText(paginator, index)).IsEqualTo(PageText(expected, index));
        }

        void Observe()
        {
            if (completed)
            {
                return;
            }

            if (FlowInternals.GetSliceCount(paginator) - slices < ObservationTurn)
            {
                _ = Dispatcher.CurrentDispatcher.BeginInvoke(Observe, DispatcherPriority.Background);
                return;
            }

            observed = FlowInternals.CopiedBlockCount - before == (kind == nameof(List) ? 1 : 0);
            if (edit && observed)
            {
                document.Blocks.Clear();
                document.Blocks.Add(LinesParagraph(1, 'z'));
            }
        }
    }

    /// <summary>Creates a document containing the requested kind of nested content.</summary>
    /// <param name="kind">The type of container.</param>
    /// <returns>The source document.</returns>
    private static FlowDocument NestedDocument(string kind) => kind switch
    {
        nameof(Table) => Document(NestedTable()),
        nameof(Span) => Document(NestedParagraph()),
        nameof(Figure) => Document(AnchoredParagraph(new Figure())),
        nameof(Floater) => Document(AnchoredParagraph(new Floater())),
        _ => BlockDocument(kind == nameof(List)),
    };

    /// <summary>Creates a table with a column, group, rows and cells.</summary>
    /// <returns>The table.</returns>
    private static Table NestedTable()
    {
        var table = new Table { CellSpacing = 0, Margin = default };
        table.Columns.Add(new() { Width = new(HundredWide, GridUnitType.Pixel) });
        var group = new TableRowGroup();
        for (var index = 0; index < ParagraphCount; index++)
        {
            var row = new TableRow();
            row.Cells.Add(new(NestedParagraph()));
            group.Rows.Add(row);
        }

        table.RowGroups.Add(group);
        return table;
    }

    /// <summary>Creates nested formatting with many runs.</summary>
    /// <returns>The paragraph.</returns>
    private static Paragraph NestedParagraph()
    {
        var bold = new Bold();
        for (var index = 0; index < ParagraphCount; index++)
        {
            bold.Inlines.Add(new Run("a"));
        }

        return new(new Italic(bold));
    }

    /// <summary>Places detached block content inside an anchor followed by ordinary text.</summary>
    /// <param name="anchor">The figure or floater.</param>
    /// <returns>The enclosing paragraph.</returns>
    private static Paragraph AnchoredParagraph(AnchoredBlock anchor)
    {
        anchor.Blocks.Add(NestedParagraph());
        var paragraph = new Paragraph(anchor);
        paragraph.Inlines.Add(new Run("after"));
        return paragraph;
    }

    /// <summary>Creates a section or list with many descendants.</summary>
    /// <param name="list">Whether to create a list.</param>
    /// <returns>The source document.</returns>
    private static FlowDocument BlockDocument(bool list)
    {
        var section = new Section();
        var items = new List { MarkerStyle = TextMarkerStyle.Decimal };
        for (var index = 0; index < ParagraphCount; index++)
        {
            var paragraph = LinesParagraph(ParagraphLines, (char)('a' + (index % CharactersPerHundred)));
            if (list)
            {
                items.ListItems.Add(new(paragraph));
            }
            else
            {
                section.Blocks.Add(paragraph);
            }
        }

        return list ? Document(LinesParagraph(1), items) : Document(section);
    }
}
