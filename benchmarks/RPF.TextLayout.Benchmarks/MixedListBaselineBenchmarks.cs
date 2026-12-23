// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures common baselines for list lines containing mixed text sizes.</summary>
public class MixedListBaselineBenchmarks
{
    /// <summary>Width of the editor in device independent pixels.</summary>
    private const int Width = 640;

    /// <summary>Height of the editor in device independent pixels.</summary>
    private const int Height = 480;

    /// <summary>The existing document to reflow.</summary>
    private readonly RichTextBox _editor = new();

    /// <summary>The next layout width.</summary>
    private int _width = Width;

    /// <summary>Gets or sets the number of list paragraphs.</summary>
    [Params(10, 100)]
    public int Items { get; set; }

    /// <summary>Creates numbered paragraphs with an explicit line height.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new RichTextBoxListEditingBenchmarks.CharacterMeasurer();
        const int ExplicitHeight = 24;
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal, LineHeight = ExplicitHeight, LineStackingStrategy = LineStackingStrategy.MaxHeight };
        for (var index = 0; index < Items; index++)
        {
            var item = new ListItem();
            var paragraph = new Paragraph(new Run("A representative list item"));
            paragraph.Inlines.Add(new Run(" larger") { FontSize = ExplicitHeight });
            item.Blocks.Add(paragraph);
            list.ListItems.Add(item);
        }

        _editor.Document.Blocks.Clear();
        _editor.Document.Blocks.Add(list);
        _ = _editor.ApplyTemplate();
        if (_editor.Template is null)
        {
            throw new InvalidOperationException("The editor template must be loaded to measure document layout.");
        }
    }

    /// <summary>Changes the viewport width so cached layout cannot satisfy the request.</summary>
    /// <returns>The new extent.</returns>
    [Benchmark]
    public double ReflowLines()
    {
        _width = _width == Width ? Width + 1 : Width;
        _editor.Measure(new(_width, Height));
        _editor.Arrange(new(0, 0, _width, Height));
        return _editor.ExtentHeight;
    }
}
