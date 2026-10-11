// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Exercises dispatcher pumping and physical text edits through ordinary public entry points.</summary>
public class DesktopHotPathBenchmarks
{
    /// <summary>The offset immediately after the first character of a run.</summary>
    private const int SingleCharacter = 1;

    /// <summary>The viewport used to lay out each edit.</summary>
    private static readonly Size Viewport = new(720, 480);

    /// <summary>The dispatcher used for an idle pump.</summary>
    private Dispatcher? _dispatcher;

    /// <summary>The active but not yet due dispatcher timer.</summary>
    private DispatcherTimer? _timer;

    /// <summary>The document hosted by the editor.</summary>
    private FlowDocument? _document;

    /// <summary>The editor measured after each change.</summary>
    private RichTextBox? _editor;

    /// <summary>The selection replaced on each edit.</summary>
    private TextRange? _selection;

    /// <summary>The next character to write.</summary>
    private bool _alternate;

    /// <summary>Gets or sets the number of paragraphs in the document.</summary>
    [Params(12, 96)]
    public int Paragraphs { get; set; }

    /// <summary>Creates an editor document and one enabled, long-interval timer.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        _timer = new(DispatcherPriority.Background, _dispatcher) { Interval = TimeSpan.FromHours(1) };
        _timer.Start();
        _document = new();
        TextServices.Measurer = new SkiaTextMeasurer();
        _editor = new(_document) { IsUndoEnabled = false };
        _selection = _editor.Selection;
        for (var index = 0; index < Paragraphs; index++)
        {
            _document.Blocks.Add(new Paragraph(new Run("A station reports nominal pressure and an online pump.")));
        }
    }

    /// <summary>Pumps an idle dispatcher with a registered timer.</summary>
    [Benchmark]
    public void PumpIdleTimer() => _dispatcher!.Pump();

    /// <summary>Replaces one character through the editor selection.</summary>
    [Benchmark]
    public void ReplaceOneCharacter()
    {
        var first = (Paragraph)_document!.Blocks.FirstBlock!;
        var start = first.Inlines.FirstInline!.ContentStart;
        _selection!.Select(start, start.GetPositionAtOffset(SingleCharacter)!);
        _selection.Text = _alternate ? "A" : "B";
        _alternate = !_alternate;
        _editor!.Measure(Viewport);
    }

    /// <summary>Removes the benchmark timer from the dispatcher.</summary>
    [GlobalCleanup]
    public void Cleanup() => _timer?.Stop();
}
