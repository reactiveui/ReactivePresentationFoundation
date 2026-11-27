// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the width of a table in a document that is measured without a width limit: the page width of the document, or 500 pixels as the flow document formatter of WPF does.</summary>
[NotInParallel]
public sealed class FlowTableUnboundedTests
{
    /// <summary>The width a document gets without a width limit when it sets no page width.</summary>
    private const double DefaultWidth = 500;

    /// <summary>The page width the document of the second test sets.</summary>
    private const double SetPageWidth = 300;

    /// <summary>The offset of the first character of the second cell of the first row.</summary>
    private const int SecondCell = PairLength;

    /// <summary>The share of the table that each of two automatic columns gets.</summary>
    private const double Half = 2;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Without a width limit the automatic columns of a table share 500 pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnboundedTablesAreFiveHundredPixelsWide()
    {
        var editor = Measure(Document(CreateTable()));

        await Assert.That(editor.GetCharacterRect(SecondCell).X).IsEqualTo(Inset + (DefaultWidth / Half));
    }

    /// <summary>Without a width limit the table is as wide as the page width the document sets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnboundedTablesUseThePageWidthOfTheDocument()
    {
        var document = Document(CreateTable());
        document.PageWidth = SetPageWidth;
        var editor = Measure(document);

        await Assert.That(editor.GetCharacterRect(SecondCell).X).IsEqualTo(Inset + (SetPageWidth / Half));
    }

    /// <summary>Creates a table of one row with two automatic columns.</summary>
    /// <returns>The table.</returns>
    private static Table CreateTable()
    {
        var table = new Table { CellSpacing = 0, Margin = default };
        table.Columns.Add(new());
        table.Columns.Add(new());
        var group = new TableRowGroup();
        var row = new TableRow();
        row.Cells.Add(new(TextParagraph("ab")));
        row.Cells.Add(new(TextParagraph("cd")));
        group.Rows.Add(row);
        table.RowGroups.Add(group);
        return table;
    }

    /// <summary>Creates an editor and lays it out without a width limit.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox Measure(FlowDocument document)
    {
        var editor = new RichTextBox(document);
        editor.Measure(new(double.PositiveInfinity, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        return editor;
    }
}
