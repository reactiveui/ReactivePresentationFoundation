// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures layout after moving hosted elements between page views and after resizing them in an editor.</summary>
public class RichTextBoxHostedElementBenchmarks
{
    /// <summary>The number of editor updates timed in one invocation.</summary>
    private const int EditorUpdates = 32;

    /// <summary>The smaller width of a hosted element.</summary>
    private const double NarrowWidth = 24;

    /// <summary>The larger width of a hosted element.</summary>
    private const double WideWidth = 48;

    /// <summary>The height of a hosted element.</summary>
    private const double ElementHeight = 16;

    /// <summary>The constraint that fits the entire document in one column.</summary>
    private static readonly Size Viewport = new(320, 4096);

    /// <summary>The text measurer to restore when the workload finishes.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The first copy of the page.</summary>
    private DocumentPage _firstPage = null!;

    /// <summary>The second copy of the page.</summary>
    private DocumentPage _secondPage = null!;

    /// <summary>The view inside the first page.</summary>
    private UIElement _firstView = null!;

    /// <summary>The view inside the second page.</summary>
    private UIElement _secondView = null!;

    /// <summary>The visuals resized in the ordinary editor.</summary>
    private Border[] _editorElements = [];

    /// <summary>The editor that hosts the visuals directly.</summary>
    private RichTextBox _editor = null!;

    /// <summary>Whether the next update requests the visuals from the second view.</summary>
    private bool _useSecondView;

    /// <summary>Whether the editor currently uses the larger width.</summary>
    private bool _useWideElements;

    /// <summary>Gets or sets the number of hosted elements in a document.</summary>
    [Params(4, 64)]
    public int Elements { get; set; }

    /// <summary>Builds two views of the same page, with all elements initially hosted by the second view.</summary>
    [GlobalSetup(Target = nameof(SharedPageViews))]
    public void SetUpPages()
    {
        InstallMeasurer();
        var document = CreateDocument(out var elements);
        var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
        paginator.PageSize = Viewport;
        _firstPage = paginator.GetPage(0);
        _firstView = GetView(elements[0]);
        _secondPage = paginator.GetPage(0);
        _secondView = GetView(elements[0]);
        if (ReferenceEquals(_firstView, _secondView))
        {
            throw new InvalidOperationException("The two pages must have distinct views.");
        }

        foreach (var element in elements)
        {
            if (!ReferenceEquals(GetView(element), _secondView))
            {
                throw new InvalidOperationException("Every hosted element must fit in the same column.");
            }
        }
    }

    /// <summary>Builds and lays out the editable document.</summary>
    [GlobalSetup(Target = nameof(OrdinaryEditor))]
    public void SetUpEditor()
    {
        InstallMeasurer();
        _editor = new(CreateDocument(out _editorElements));
        _editor.Measure(Viewport);
        _editor.Arrange(new(Viewport));
        _editor.UpdateLayout();
        _ = GetView(_editorElements[0]);
    }

    /// <summary>Releases both page views.</summary>
    [GlobalCleanup(Target = nameof(SharedPageViews))]
    public void CleanUpPages()
    {
        _secondPage.Dispose();
        _firstPage.Dispose();
        RestoreMeasurer();
    }

    /// <summary>Restores the text measurer after the editor workload.</summary>
    [GlobalCleanup(Target = nameof(OrdinaryEditor))]
    public void RestoreMeasurer() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Alternates the page that requests the shared visuals and runs the layout queue.</summary>
    [Benchmark]
    public void SharedPageViews()
    {
        var view = _useSecondView ? _secondView : _firstView;
        _useSecondView = !_useSecondView;
        view.InvalidateMeasure();
        view.UpdateLayout();
    }

    /// <summary>Resizes the hosted elements and runs layout in a regular editor.</summary>
    [Benchmark(OperationsPerInvoke = EditorUpdates)]
    public void OrdinaryEditor()
    {
        for (var update = 0; update < EditorUpdates; update++)
        {
            _useWideElements = !_useWideElements;
            var width = _useWideElements ? WideWidth : NarrowWidth;
            foreach (var element in _editorElements)
            {
                element.Width = width;
            }

            _editor.UpdateLayout();
        }
    }

    /// <summary>Repeats the selected benchmark operation in a process that EventPipe can launch directly.</summary>
    /// <param name="pages">Whether to run the shared page workload.</param>
    /// <param name="elementCount">The number of hosted elements.</param>
    /// <param name="repetitions">The number of benchmark invocations.</param>
    internal static void Profile(bool pages, int elementCount, int repetitions)
    {
        var benchmark = new RichTextBoxHostedElementBenchmarks { Elements = elementCount };
        if (pages)
        {
            benchmark.SetUpPages();
            try
            {
                for (var index = 0; index < repetitions; index++)
                {
                    benchmark.SharedPageViews();
                }
            }
            finally
            {
                benchmark.CleanUpPages();
            }

            return;
        }

        benchmark.SetUpEditor();
        try
        {
            for (var index = 0; index < repetitions; index++)
            {
                benchmark.OrdinaryEditor();
            }
        }
        finally
        {
            benchmark.RestoreMeasurer();
        }
    }

    /// <summary>Finds the view hosting a visual.</summary>
    /// <param name="element">The hosted visual.</param>
    /// <returns>The visual parent of the element.</returns>
    private static UIElement GetView(UIElement element) =>
        VisualTreeHelper.GetParent(element) as UIElement
        ?? throw new InvalidOperationException("The document did not attach its hosted visual.");

    /// <summary>Builds a document with one hosted visual per paragraph.</summary>
    /// <param name="elements">The hosted visuals.</param>
    /// <returns>The document.</returns>
    private FlowDocument CreateDocument(out Border[] elements)
    {
        elements = new Border[Elements];
        var document = new FlowDocument { PagePadding = default, ColumnWidth = Viewport.Width };
        for (var index = 0; index < elements.Length; index++)
        {
            var element = new Border { Width = NarrowWidth, Height = ElementHeight };
            elements[index] = element;
            var paragraph = new Paragraph(new Run("Hosted element ")) { Margin = default };
            paragraph.Inlines.Add(new InlineUIContainer(element));
            document.Blocks.Add(paragraph);
        }

        return document;
    }

    /// <summary>Uses deterministic character measurement in both workloads.</summary>
    private void InstallMeasurer()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new RichTextBoxListEditingBenchmarks.CharacterMeasurer();
    }
}
