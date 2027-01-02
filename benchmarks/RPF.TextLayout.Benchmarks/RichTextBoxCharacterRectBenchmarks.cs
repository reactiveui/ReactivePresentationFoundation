// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures caret rectangle queries in editable text and paginated text with an embedded visual.</summary>
public class RichTextBoxCharacterRectBenchmarks
{
    /// <summary>The number of offsets in one steady-state query batch.</summary>
    private const int Queries = 32;

    /// <summary>The first rectangle queried after changing the run.</summary>
    private const int EditedOffset = 30;

    /// <summary>The page width used to fit multiple columns.</summary>
    private const double PageWidth = 480;

    /// <summary>The height of the page and the editor viewport.</summary>
    private const double ViewHeight = 280;

    /// <summary>The preferred width of each column.</summary>
    private const double ColumnWidth = 200;

    /// <summary>The editor viewport width.</summary>
    private const double EditorWidth = 240;

    /// <summary>The width of the embedded block visual.</summary>
    private const double BlockWidth = 32;

    /// <summary>The height of the embedded block visual.</summary>
    private const double BlockHeight = 20;

    /// <summary>The width of the figure that text wraps around.</summary>
    private const double FigureWidth = 64;

    /// <summary>The text measurement service active before setup.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The editable document's host.</summary>
    private RichTextBox _editor = null!;

    /// <summary>The page that owns the column's embedded visual.</summary>
    private DocumentPage _page = null!;

    /// <summary>The first column of the paginated document.</summary>
    private RichTextBox _column = null!;

    /// <summary>The editable run.</summary>
    private Run _run = null!;

    /// <summary>Alternates the text to make each edit effective.</summary>
    private bool _edited;

    /// <summary>Gets or sets the number of paragraphs.</summary>
    [Params(4, 64)]
    public int Paragraphs { get; set; }

    /// <summary>Arranges the editor and first page before measuring queries.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new RichTextBoxListEditingBenchmarks.CharacterMeasurer();
        var document = new FlowDocument { PageWidth = PageWidth, PageHeight = ViewHeight, ColumnWidth = ColumnWidth, PagePadding = default };
        document.Blocks.Add(new BlockUIContainer(new Border { Width = BlockWidth, Height = BlockHeight }));
        var figure = new Figure(new Paragraph(new Run("Figure text")))
        {
            Width = new(FigureWidth),
            HorizontalAnchor = FigureHorizontalAnchor.ColumnRight,
            VerticalAnchor = FigureVerticalAnchor.ParagraphTop,
        };
        document.Blocks.Add(new Paragraph(figure));
        for (var index = 0; index < Paragraphs; index++)
        {
            document.Blocks.Add(new Paragraph(new Run("Caret positions in a paragraph that wraps across a column.")));
        }

        _page = ((IDocumentPaginatorSource)document).DocumentPaginator.GetPage(0);
        var root = (UIElement)_page.Visual;
        root.Measure(_page.Size);
        root.Arrange(new(_page.Size));
        _column = FindEditor(root) ?? throw new InvalidOperationException("No editor was found on the first page.");

        // A paginated block measures its real visual through a stand-in. Invalidate the stand-in once
        // to exercise repeated queries while its own measure is dirty and the real visual is stable.
        ((BlockUIContainer)_column.Document.Blocks.FirstBlock!).Child!.InvalidateMeasure();
        _ = _column.GetCharacterRect(0);

        _run = new("Caret positions in an editable paragraph.");
        var editable = new FlowDocument(new Paragraph(_run));
        for (var index = 1; index < Paragraphs; index++)
        {
            editable.Blocks.Add(new Paragraph(new Run("Caret positions in a paragraph that wraps across a column.")));
        }

        _editor = new(editable);
        var viewport = new Size(EditorWidth, ViewHeight);
        _editor.Measure(viewport);
        _editor.Arrange(new(viewport));
        _ = _editor.GetCharacterRect(0);
    }

    /// <summary>Releases the page and restores the text measurement service.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _page.Dispose();
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>Queries consecutive offsets on a paginated column.</summary>
    /// <returns>The sum of the returned vertical coordinates.</returns>
    [Benchmark(OperationsPerInvoke = Queries)]
    public double Paginated() => ReadRectangles(_column);

    /// <summary>Queries consecutive offsets in the editor.</summary>
    /// <returns>The sum of the returned vertical coordinates.</returns>
    [Benchmark(OperationsPerInvoke = Queries)]
    public double Unchanged() => ReadRectangles(_editor);

    /// <summary>Changes text and queries the first rectangle after the edit.</summary>
    /// <returns>The rectangle after the edit.</returns>
    [Benchmark]
    public Rect AfterEdit()
    {
        _edited = !_edited;
        _run.Text = _edited ? "A caret position after a text edit." : "Caret positions in an editable paragraph.";
        return _editor.GetCharacterRect(EditedOffset);
    }

    /// <summary>Reads a batch of caret rectangles and consumes their coordinates.</summary>
    /// <param name="editor">The owner of the rectangles.</param>
    /// <returns>The sum of the vertical coordinates.</returns>
    private static double ReadRectangles(RichTextBox editor)
    {
        var result = 0.0;
        for (var offset = 0; offset < Queries; offset++)
        {
            result += editor.GetCharacterRect(offset).Y;
        }

        return result;
    }

    /// <summary>Finds a column host in the page visual tree.</summary>
    /// <param name="element">The root of the search.</param>
    /// <returns>The first column host, if present.</returns>
    private static RichTextBox? FindEditor(DependencyObject element)
    {
        if (element is RichTextBox editor)
        {
            return editor;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
        {
            if (FindEditor(VisualTreeHelper.GetChild(element, index)) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
